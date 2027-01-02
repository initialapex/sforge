<#
.SYNOPSIS
    Writes, shows, and withdraws the review stops of an sforge task for sforge-app.

.DESCRIPTION
    The lead stops for the developer by writing .sforge\review-stop.json; sforge-app shows the stop and writes the
    developer's answer to .sforge\review-stop-answers.json. This script is the only writer of the first file and only
    reads the second. Run it inside the task's worktree. Windows PowerShell 5.1 or later. Every refusal is one line on
    stderr and exit code 1, and leaves the files as they were.

.PARAMETER Action
    mockup      A stop for one mockup version (-Ref). The version is the -v<n> of the file name.
                Refused while a theme value of the mockup does not name its source (MockupCheck.ps1 of the ui-ux skill).
    spec-final  A stop for the whole spec before the spec gate ends.
    spec-mid    A stop for the low-confidence items while the discussion goes on.
    show        Prints the newest mockup stop and the newest spec stop with their answers, as JSON. The state is
                waiting, accepted or feedback (mockup), reviewed or approved (spec).
    clear       Withdraws the stops of -Kind after the developer answered in the conversation. Changes nothing when the
                newest of them already has an answer from the app.

    Every stop needs a -Summary of at most five lines. A spec stop also prints the diagrams of Design, ready to paste into
    the message to the developer, and is refused while a sequence diagram has a ; or a #.

    Writing a stop that has no answer yet replaces it, its summary included. After an answer, a spec stop gets the next
    round, and a mockup needs a new version.

.PARAMETER Ref
    The mockup file, relative to the worktree, for example .sforge/scratch/programs-v2.html.

.PARAMETER Summary
    What the developer reads first, at most five lines. For a mockup: the key points of this version, from the
    proposal. For a spec stop: what the task solves, what changed since the last round, and the least certain point.

.PARAMETER Kind
    For clear: mockup (the stops without an answer) or spec (every spec stop, when the newest one has no answer).

.PARAMETER Extra
    Not for use: catches misspelled parameters and unquoted text, so they are refused with a plain message.
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    # Checked below instead of with Mandatory and ValidateSet, which prompt or print a PowerShell error record.
    [Parameter(Position = 0)]
    [string]$Action,
    [string]$Ref,
    [string]$Summary,
    [string]$Kind,
    [Parameter(ValueFromRemainingArguments)]
    [string[]]$Extra
)

$ErrorActionPreference = 'Stop'
$stopsName = '.sforge/review-stop.json'
$answersName = '.sforge/review-stop-answers.json'
$specKinds = 'spec-final', 'spec-mid'
$answerStates = 'accepted', 'feedback', 'reviewed', 'approved'
$summaryLines = 5

function Find-Worktree {
    $folder = (Get-Location -PSProvider FileSystem).ProviderPath
    while ($folder) {
        if ([IO.File]::Exists([IO.Path]::Combine($folder, '.sforge', 'req.md'))) { return $folder }
        $folder = [IO.Path]::GetDirectoryName($folder)
    }

    throw 'No .sforge/req.md in this folder or above it. Run the script inside the worktree of the task.'
}

# The entries of the array $List in the JSON file $Name; none when the file is missing.
function Read-Entry([string]$Name, [string]$List, [string]$Advice) {
    $path = [IO.Path]::Combine($root, $Name)
    if (-not [IO.File]::Exists($path)) { return }
    try {
        # PowerShell 7 turns a string that looks like a date into a DateTime and loses its offset. A control character
        # in front of it keeps it a string.
        $mark = [string][char]1
        $text = [IO.File]::ReadAllText($path) -replace '"(?=\d{4}-\d\d-\d\dT)', '"\u0001'
        $entries = (ConvertFrom-Json -InputObject $text).$List
        if ($entries -isnot [array]) { throw "it has no list '$List'" }
        foreach ($entry in $entries) {
            foreach ($property in $entry.PSObject.Properties) {
                if ($property.Value -is [string]) { $property.Value = $property.Value.Replace($mark, '') }
            }

            [void](Get-RequestTime $entry)
        }
    }
    catch {
        throw "Cannot read ${Name}: $($_.Exception.GetBaseException().Message.TrimEnd('.')). $Advice"
    }

    return $entries
}

function Read-Stop {
    Read-Entry $stopsName 'stops' 'Nothing was changed. Repair the file, or delete it and write the stop again.'
}

# The answers that the app would accept; it skips one with an unknown state or without a stop id.
function Read-Answer {
    Read-Entry $answersName 'answers' 'Ask the developer for the answer with AskUserQuestion.' |
        Where-Object { $_.stopId -and $answerStates -ccontains $_.state }
}

function Write-Stop([object[]]$Stops) {
    $path = [IO.Path]::Combine($root, $stopsName)
    $temp = "$path.tmp"
    $json = ConvertTo-Json -InputObject ([ordered]@{ stops = $Stops }) -Depth 20
    try {
        # Write beside the file, then replace it, so the app never reads half a file.
        [IO.File]::WriteAllText($temp, $json, (New-Object Text.UTF8Encoding $false))
        if ([IO.File]::Exists($path)) { [IO.File]::Replace($temp, $path, [NullString]::Value) }
        else { [IO.File]::Move($temp, $path) }
    }
    catch {
        throw "Cannot write ${stopsName}: $($_.Exception.GetBaseException().Message.TrimEnd('.')). Run the command again."
    }
    finally {
        if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
    }
}

function Get-RequestTime($Stop) {
    if (-not $Stop.requestedAt) { return [DateTimeOffset]::MinValue }
    return [DateTimeOffset]::Parse($Stop.requestedAt, [Globalization.CultureInfo]::InvariantCulture)
}

function Select-Kind([object[]]$Stops, [string[]]$Kinds) {
    $Stops | Where-Object { $_.id -and $Kinds -ccontains $_.kind }
}

# The stop with the highest key, the later one in the file on a tie, as the app chooses it.
function Select-Newest([object[]]$Stops, [scriptblock]$Key) {
    $newest = $null
    foreach ($stop in $Stops) {
        if ($null -eq $newest -or (& $Key $stop) -ge (& $Key $newest)) { $newest = $stop }
    }

    return $newest
}

# The last answer to the stop (for a spec stop: to its round).
function Find-Answer([object[]]$Answers, $Stop) {
    $Answers |
        Where-Object { $_.stopId -ceq $Stop.id -and ($Stop.kind -ceq 'mockup' -or $_.round -eq $Stop.round) } |
        Select-Object -Last 1
}

# Refuses a stop whose summary is missing or too long for the app's card.
function Assert-Summary {
    if (-not $Summary.Trim()) {
        throw "$Action needs -Summary '<text>': what the developer reads first, at most $summaryLines lines."
    }

    $count = ($Summary.Trim() -split '\r?\n').Count
    if ($count -gt $summaryLines) {
        throw "The summary has $count lines; write at most $summaryLines. The details belong in the spec or the mockup."
    }
}

# Refuses a spec with a sequence diagram that Mermaid cannot draw: a ; is a syntax error, and a # drops the rest of the
# text. Names the lines by number only, because stderr cannot carry every character.
function Assert-Drawable {
    $block = ''
    $number = 0
    $bad = @(foreach ($line in [IO.File]::ReadAllLines([IO.Path]::Combine($root, '.sforge', 'req.md'))) {
        $number++
        if ($line -match '^```') { $block = if (-not $block -and $line -match '^```mermaid\s*$') { 'mermaid' } else { '' } }
        elseif ($block -eq 'mermaid' -and $line -match '^\s*sequenceDiagram\b') { $block = 'sequence' }
        elseif ($block -eq 'sequence' -and $line -match '[;#]') { $number }
    })
    if ($bad) {
        throw ("A sequence diagram has a ; or a # in line $($bad -join ', ') of .sforge/req.md, so Mermaid cannot draw it. " +
            'Use a comma or a second Note, then write the stop again.')
    }
}

# Adds the stop at the end of the file, in place of the same version or round.
function Set-Stop([object[]]$Stops, $New, [string]$Label) {
    $New.requestedAt = [DateTimeOffset]::Now.ToString('o')
    $others = @($Stops | Where-Object { -not ($_.id -ceq $New.id -and $_.round -eq $New.round) })
    Write-Stop ($others + [pscustomobject]$New)
    Write-Output "Wrote the review stop $($New.id) ($Label)."
    Write-Output 'Now tell the developer what to review and end your turn.'
    if ($specKinds -ccontains $New.kind) { Write-SpecMessageHelp }
}

# Every entry of Design that has a diagram, in file order, as Markdown: its title, its why, and its block as it stands.
function Get-DesignDiagram {
    $inDesign = $false
    $block = $null
    foreach ($line in [IO.File]::ReadAllLines([IO.Path]::Combine($root, '.sforge', 'req.md'))) {
        if ($block) {
            $block += $line
            if ($line -match '^```\s*$') {
                (@("**$title**") + $why + '' + $block) -join [Environment]::NewLine
                $block = $null
            }
        }
        elseif ($line -match '^## ') { $inDesign = $line -match '^## Design\s*$' }
        elseif (-not $inDesign) { continue }
        elseif ($line -match '^### (.+?)\s*$') { $title = $Matches[1]; $why = @() }
        elseif ($line -match '^- title:\s*(.+?)\s*$') { $title = $Matches[1] }
        elseif ($line -match '^- why:\s*(.+?)\s*$') { $why = @($Matches[1]) }
        elseif ($line -match '^```mermaid\s*$') { $block = @($line) }
    }
}

# Prints text that can hold Chinese. PowerShell writes redirected output in the console's code page, which a shell such as
# Git Bash then reads as UTF-8. Writing the bytes keeps the text whole and leaves the code page of the console alone.
function Write-Text([string]$Text) {
    if (-not [Console]::IsOutputRedirected -or [Console]::OutputEncoding.CodePage -eq 65001) { return $Text }
    $bytes = (New-Object Text.UTF8Encoding $false).GetBytes($Text + [Environment]::NewLine)
    $stdout = [Console]::OpenStandardOutput()
    $stdout.Write($bytes, 0, $bytes.Length)
    $stdout.Flush()
}

# What the message of a spec stop holds. Printed here, because a session may read only the commands in review-stops.md.
# The diagrams come whole, because a session that is told to copy them from the req file describes them in words instead,
# and it is the last command, because a session that runs another one in between often forgets them.
function Write-SpecMessageHelp {
    Write-Output 'Run no other command in this turn, not even "progress set": your next output is that message.'
    Write-Output 'When sforge-app started this session (mcp__sforge_app__open_task is among your tools): only the summary and the tab.'
    Write-Output 'In any other session the message itself shows the spec, as "Stop and wait" in reference/review-stops.md says.'
    $diagrams = @(Get-DesignDiagram)
    if (-not $diagrams) { return }
    Write-Output "Paste everything below this line unchanged into that message, titles and lines too: the $($diagrams.Count) diagram(s) of Design."
    foreach ($diagram in $diagrams) { Write-Text ([Environment]::NewLine + $diagram) }
}

# -Ref as a path relative to the worktree, with forward slashes.
function Resolve-Mockup {
    if (-not $Ref) { throw 'mockup needs -Ref <file>, for example -Ref .sforge/scratch/programs-v2.html.' }
    if ($Ref -match '[<>"|?*]') { throw "-Ref must name one file, without wildcards or quotes: $Ref. Pass its path in the worktree." }
    $path = [IO.Path]::GetFullPath([IO.Path]::Combine($root, $Ref))
    $prefix = $root.TrimEnd('\') + '\'
    if (-not $path.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "$Ref is outside the worktree $root. Save the mockup in .sforge/scratch/ and pass that path."
    }

    if (-not [IO.File]::Exists($path)) { throw "There is no file $Ref in the worktree $root. Check the path in -Ref." }
    return $path.Substring($prefix.Length).Replace('\', '/')
}

# Refuses a mockup that does not show the project's theme.
function Assert-Theme([string]$File) {
    $check = [IO.Path]::GetFullPath([IO.Path]::Combine($PSScriptRoot, '..', '..', 'ui-ux', 'scripts', 'MockupCheck.ps1'))
    if (-not [IO.File]::Exists($check)) {
        throw "The theme check $check is missing, so the mockup cannot be sent for review. Reinstall the sforge plugin."
    }

    # The check writes its refusal to stderr; collect it, so this script still refuses with one line.
    $console = [Console]::Error
    $refusal = New-Object IO.StringWriter
    [Console]::SetError($refusal)
    try { & $check check -Ref $File -Root $root | Out-Null }
    finally { [Console]::SetError($console) }
    if ($LASTEXITCODE -ne 0) { throw "The mockup was not sent for review. $refusal" }
}

function Add-MockupStop {
    Assert-Summary
    $file = Resolve-Mockup
    if ($file -notmatch '-v(\d{1,9})\.\w+$') {
        throw "The file name of $file has no version. Name it <screen>-v<n>.html, for example programs-v2.html."
    }

    $version = [int]$Matches[1]
    $stops = @(Read-Stop)
    $newest = Select-Newest (Select-Kind $stops 'mockup') { param($stop) [int]$stop.version }
    if ($newest -and $newest.version -gt $version) {
        throw "The app shows only the newest mockup, which is v$($newest.version), not v$version. Save this one as -v$($newest.version + 1)."
    }

    $new = [ordered]@{ id = "mockup-v$version"; kind = 'mockup'; version = $version; ref = $file; summary = $Summary }
    if (Find-Answer @(Read-Answer) $new) {
        throw "mockup-v$version already has an answer (see show). Save the changed mockup as -v$($version + 1)."
    }

    Assert-Theme $file
    Set-Stop $stops $new "version $version"
}

function Add-SpecStop([string]$Id) {
    Assert-Summary
    Assert-Drawable
    $stops = @(Read-Stop)
    $answers = @(Read-Answer)
    $newest = Select-Newest (Select-Kind $stops $Id) { param($stop) [int]$stop.round }
    if ($newest -and -not (Find-Answer $answers $newest)) {
        $round = [int]$newest.round
    }
    else {
        # The answers count too: after clear, an old answer must not match the new stop.
        $rounds = @([int]$newest.round) + @($answers | Where-Object { $_.stopId -ceq $Id } | ForEach-Object { [int]$_.round })
        $round = 1 + ($rounds | Measure-Object -Maximum).Maximum
    }

    Set-Stop $stops ([ordered]@{ id = $Id; kind = $Id; round = [int]$round; summary = $Summary }) "round $round"
}

function Show-Stop {
    $stops = @(Read-Stop)
    $answers = @(Read-Answer)
    $shown = [ordered]@{ mockup = $null; spec = $null }

    $mockup = Select-Newest (Select-Kind $stops 'mockup') { param($stop) [int]$stop.version }
    if ($mockup) {
        $answer = Find-Answer $answers $mockup
        $shown.mockup = [ordered]@{ id = $mockup.id; version = $mockup.version; ref = $mockup.ref; state = 'waiting' }
        if ($answer) { $shown.mockup.state = $answer.state }
        if ($answer.sketch) {
            $sketch = ".sforge/sketches/sketch-$($answer.sketch)"
            $shown.mockup.sketch = [ordered]@{ number = $answer.sketch; png = "$sketch.png"; json = "$sketch.json" }
        }
    }

    $spec = Select-Newest (Select-Kind $stops $specKinds) { param($stop) Get-RequestTime $stop }
    if ($spec) {
        $answer = Find-Answer $answers $spec
        $shown.spec = [ordered]@{ id = $spec.id; kind = $spec.kind; round = $spec.round; state = 'waiting' }
        if ($answer) { $shown.spec.state = $answer.state }
    }

    # ASCII only, so the console's code page cannot change a file name.
    $json = ConvertTo-Json -InputObject $shown -Depth 5
    [regex]::Replace($json, '[^\x00-\x7F]', { param($match) '\u{0:x4}' -f [int][char]$match.Value })
}

function Clear-Stop {
    $stops = @(Read-Stop)
    $answers = @(Read-Answer)
    switch -CaseSensitive ($Kind) {
        'mockup' {
            $newest = Select-Newest (Select-Kind $stops 'mockup') { param($stop) [int]$stop.version }
            $withdrawn = @(Select-Kind $stops 'mockup' | Where-Object { -not (Find-Answer $answers $_) })
        }
        'spec' {
            $newest = Select-Newest (Select-Kind $stops $specKinds) { param($stop) Get-RequestTime $stop }
            $withdrawn = @(Select-Kind $stops $specKinds)
        }
        default { throw 'clear needs -Kind mockup or -Kind spec.' }
    }

    # An answered stop stays: the app shows the developer's answer on it.
    $answer = if ($newest) { Find-Answer $answers $newest }
    if ($answer) { return "Withdrew nothing: the app already has the answer '$($answer.state)' to $($newest.id)." }
    if (-not $withdrawn) { return "There was no $Kind stop to withdraw." }
    Write-Stop @($stops | Where-Object { $withdrawn -notcontains $_ })
    Write-Output "Withdrew $($withdrawn.Count) $Kind stop(s): $($withdrawn.id -join ', ')."
}

try {
    if ($Extra) { throw "Unknown argument: $($Extra -join ' '). Use -Ref, -Summary, or -Kind, and quote a text with spaces." }
    $root = Find-Worktree
    switch -CaseSensitive ($Action) {
        'mockup' { Add-MockupStop }
        { $specKinds -ccontains $_ } { Add-SpecStop $Action }
        'show' { Show-Stop }
        'clear' { Clear-Stop }
        default { throw "Unknown action '$Action'. Use mockup, spec-final, spec-mid, show, or clear." }
    }
}
catch {
    [Console]::Error.WriteLine('ReviewStop.ps1: ' + ($_.Exception.GetBaseException().Message -replace '\s+', ' '))
    exit 1
}

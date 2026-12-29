<#
.SYNOPSIS
    Checks that a mockup takes its look from the project's theme, and renders it to pictures and a text table.

.DESCRIPTION
    Windows PowerShell 5.1 or later. Every refusal goes to stderr with exit code 1. The mockup is never changed.

.PARAMETER Action
    check   Reads the custom properties of the first :root block. Each one, except the spacing steps --s1, --s2, ...,
            needs a comment directly after its declaration that says where the value comes from:
              /* source: src/Themes/Palette.xaml Oven.Brush.Primary */  a file and the text in it that sets the value;
                                                      put a path with spaces in double quotes
              /* source: default - the theme sets no error background */  a default, with the reason
              /* source: developer */                 the developer chose the value
            A value that is left over from the template and is not in the file it names is refused.
    render  Renders every state of the body's data-state-list with Microsoft Edge into <mockup name>-render beside the
            mockup: <state>.png, and elements.txt with a line [<state>] and then one line per visible data-id element.
            Its columns, separated by tabs: data-id, x,y, width x height, text color, background, font, font size, in
            CSS pixels of the page. The folder exists only when the last render succeeded.

.PARAMETER Ref
    The mockup file, relative to the root, for example .sforge/scratch/programs-v1.html. A full path may lie outside
    the root: a project without sforge keeps its mockups outside the repository.

.PARAMETER Root
    The folder that the paths are relative to. By default the nearest folder, from the current one upwards, with
    .sforge/req.md or .git; without one, the current folder.

.PARAMETER Browser
    For render: the path of msedge.exe, when it is not where Edge installs itself.

.PARAMETER Extra
    Not for use: catches misspelled parameters and unquoted text, so they are refused with a plain message.
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Position = 0)]
    [string]$Action,
    [string]$Ref,
    [string]$Root,
    [string]$Browser,
    [Parameter(ValueFromRemainingArguments)]
    [string[]]$Extra
)

$ErrorActionPreference = 'Stop'
$required = '--fg', '--muted', '--line', '--bg', '--bg-alt', '--accent', '--on-accent', '--error', '--error-bg',
    '--font', '--font-size', '--radius', '--control-height'
$forms = '/* source: <file> <key> */, /* source: default - <reason> */, or /* source: developer */'
$parallel = 4
$timeoutSeconds = 60

# Runs at the end of a temporary copy of the mockup: switches to the state, then reports the overflow of the page and
# the visible elements in an attribute of <html>, percent-encoded so that the DOM dump holds only ASCII.
$probe = @'
<script>
(function () {
  var state = '__STATE__', switches = __SWITCHES__;
  var still = document.createElement('style');
  still.textContent = '*, *::before, *::after { transition: none !important; animation: none !important; }';
  document.head.appendChild(still);

  var pen = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
  function color(value) {
    pen.clearRect(0, 0, 1, 1);
    pen.fillStyle = value;
    pen.fillRect(0, 0, 1, 1);
    var p = pen.getImageData(0, 0, 1, 1).data;
    return p[3] < 255 ? value : '#' + [p[0], p[1], p[2]].map(function (c) { return ('0' + c.toString(16)).slice(-2); }).join('');
  }

  function press() {
    var all = Array.from(document.querySelectorAll('[data-mockup] *')).concat(Array.from(document.body.querySelectorAll('*')));
    var button = all.find(function (el) { return !el.children.length && el.textContent.trim() === state; });
    if (!button) { throw new Error('it has no control with the text ' + state + ' that shows this state'); }
    button.click();
  }

  function report() {
    var page = document.documentElement;
    var lines = ['ok', Math.max(0, page.scrollWidth - innerWidth), Math.max(0, page.scrollHeight - innerHeight)];
    document.querySelectorAll('[data-id]').forEach(function (el) {
      var box = el.getBoundingClientRect(), css = getComputedStyle(el);
      if (!box.width || !box.height || css.visibility !== 'visible') { return; }
      lines.push([el.getAttribute('data-id'), Math.round(box.left + scrollX) + ',' + Math.round(box.top + scrollY),
        Math.round(box.width) + 'x' + Math.round(box.height), color(css.color), color(css.backgroundColor),
        css.fontFamily.split(',')[0].replace(/["']/g, '').trim(), css.fontSize].join('\t'));
    });
    return lines.join('\n');
  }

  window.addEventListener('load', function () {
    var text;
    try {
      if (switches) { press(); }
      text = report();
    } catch (e) { text = 'failed\n' + e.message; }
    document.documentElement.setAttribute('data-sforge-render', encodeURIComponent(text));
  });
})();
</script>
'@

function Find-Root {
    $here = (Get-Location -PSProvider FileSystem).ProviderPath
    if ($Root) {
        $folder = [IO.Path]::GetFullPath([IO.Path]::Combine($here, $Root))
        if (-not [IO.Directory]::Exists($folder)) { throw "There is no folder $Root. Check the path in -Root." }
        return $folder
    }

    for ($folder = $here; $folder; $folder = [IO.Path]::GetDirectoryName($folder)) {
        if ([IO.File]::Exists([IO.Path]::Combine($folder, '.sforge', 'req.md'))) { return $folder }
        if (Test-Path -LiteralPath ([IO.Path]::Combine($folder, '.git'))) { return $folder }
    }

    return $here
}

# The full path of a file, inside the root unless -Anywhere; throws the reason when there is none.
function Resolve-File([string]$Name, [switch]$Anywhere) {
    try { $path = [IO.Path]::GetFullPath([IO.Path]::Combine($rootPath, $Name)) }
    catch { throw "'$Name' is not a valid path" }
    if (-not $Anywhere -and -not $path.StartsWith($rootPath.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw "'$Name' is outside $rootPath"
    }

    if (-not [IO.File]::Exists($path)) { throw "there is no file '$Name' in $rootPath" }
    return $path
}

# The custom properties of the first :root block, each with the comment directly after it.
function Read-Token([string]$Path) {
    $html = [IO.File]::ReadAllText($Path) -replace '(?s)<!--.*?-->', ''
    $block = [regex]::Match($html, '(?s):root\s*\{((?>/\*.*?\*/|[^}])*)\}').Groups[1].Value

    # A comment that does not follow a declaration is matched first, so a declaration inside it does not count.
    foreach ($match in [regex]::Matches($block, '(?s)/\*.*?\*/|(--[\w-]+)\s*:([^;]*)(?:;|$)\s*(?:/\*(.*?)\*/)?')) {
        if ($match.Groups[1].Success) {
            [pscustomobject]@{
                Name = $match.Groups[1].Value
                Value = $match.Groups[2].Value.Trim()
                Comment = $match.Groups[3].Value.Trim()
            }
        }
    }
}

# What identifies a value in another file: a font by its first family, a length by its number, a color by its digits.
function Get-Core([string]$Value) {
    $first = $Value.Split(',')[0].Trim(" `t`r`n`"'")
    if ($first -match '^(\d*\.?\d+)[a-z%]*$') { return $Matches[1] }
    return $first.TrimStart('#')
}

function Test-InFile([string]$Core, [string]$Text) {
    if ($Core -match '^[\d.]+$') { return $Text -match "(?<![\w.#])$([regex]::Escape($Core))(?!\d|\.\d)" }
    return $Text.IndexOf($Core, [StringComparison]::OrdinalIgnoreCase) -ge 0
}

# The reason why the token's value has no real source, or nothing.
function Get-Problem($Token, [string]$MockupPath, [hashtable]$Defaults) {
    if (-not $Token.Value) { return 'has no value. Set it from the theme.' }
    if ($Token.Comment -notmatch '(?s)^source:\s*(.+)$') {
        return "has no source. Write one directly after its semicolon: $forms."
    }

    $source = $Matches[1]
    if ($source -ceq 'developer' -or $source -match '^default\s+-\s+\S') { return }
    if ($source -match '^TEMPLATE\b') {
        return "still has the template's value. Read the project's theme, set the value from it, and name the file and key."
    }

    if ($source -match '^default(\s|$)') { return 'needs the reason for the default: /* source: default - <reason> */.' }
    if ($source -notmatch '(?s)^(?:"([^"]+)"|(\S+))\s+(\S.*)$') {
        return "names no key in '$source'. Write one of: $forms."
    }

    $file = "$($Matches[1])$($Matches[2])"
    $key = $Matches[3]
    try { $path = Resolve-File $file }
    catch { return "names a wrong source: $($_.Exception.Message). Write one of: $forms." }
    if ($path -eq $MockupPath) { return 'names the mockup itself as its source. Name the theme file that sets the value.' }

    $text = [IO.File]::ReadAllText($path)
    if (-not $text.Contains($key)) {
        return "names the key '$key', which is not in $file. Copy the key exactly as it is in the file."
    }

    $core = Get-Core $Token.Value
    if ($core -eq $Defaults[$Token.Name] -and -not (Test-InFile $core $text)) {
        return "is '$($Token.Value)', the template's value, which is not in $file. Set the value that the file gives '$key'."
    }
}

function Invoke-Check([string]$Path) {
    $defaults = @{}
    $template = [IO.Path]::GetFullPath([IO.Path]::Combine($PSScriptRoot, '..', 'templates', 'mockup.html'))
    foreach ($token in Read-Token $template) { $defaults[$token.Name] = Get-Core $token.Value }

    $tokens = @(Read-Token $Path | Where-Object { $_.Name -notmatch '^--s\d+$' })
    $problems = @(
        foreach ($name in $required) {
            if ($tokens.Name -cnotcontains $name) { "$name is missing in :root. Add it with its source: $forms." }
        }

        foreach ($token in $tokens) {
            $problem = Get-Problem $token $Path $defaults
            if ($problem) { "$($token.Name) $problem" }
        }
    )
    if ($problems) { throw "$Ref does not show the project's theme yet.`n" + ($problems -join "`n") }
    Write-Output "Every theme value of $Ref names its source ($($tokens.Count) values)."
}

function Find-Browser {
    if ($Browser) {
        if ([IO.File]::Exists($Browser)) { return $Browser }
        throw "there is no browser at $Browser. Check the path in -Browser."
    }

    $candidates = @(
        foreach ($folder in ${env:ProgramFiles(x86)}, $env:ProgramFiles) {
            if ($folder) { [IO.Path]::Combine($folder, 'Microsoft\Edge\Application\msedge.exe') }
        }

        foreach ($hive in 'HKCU:', 'HKLM:') {
            $key = "$hive\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe"
            if (Test-Path -LiteralPath $key) { "$((Get-Item -LiteralPath $key).GetValue(''))".Trim('"') }
        }
    )
    $found = $candidates | Where-Object { $_ -and [IO.File]::Exists($_) } | Select-Object -First 1
    if (-not $found) { throw 'Microsoft Edge was not found. Install it, or pass the path of msedge.exe with -Browser.' }
    return $found
}

function Start-Page($Page, [string]$Exe) {
    # A profile of its own: with a shared one Edge hands the page to the running browser and returns at once.
    $arguments = '--headless=new --disable-gpu --no-first-run --force-device-scale-factor=1 --dump-dom ' +
        "--user-data-dir=`"$($Page.Base)-profile`" --window-size=$($Page.Width),$($Page.Height) " +
        "--screenshot=`"$($Page.Base).png`" `"$(([Uri]"$($Page.Base).html").AbsoluteUri)`""
    $start = New-Object Diagnostics.ProcessStartInfo $Exe, $arguments
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true

    # Read both streams while Edge runs, or it stops at a full pipe. What it writes to stderr is harmless noise.
    $Page.Process = [Diagnostics.Process]::Start($start)
    $Page.Dom = $Page.Process.StandardOutput.ReadToEndAsync()
    $Page.Noise = $Page.Process.StandardError.ReadToEndAsync()
    $Page.Deadline = [DateTime]::UtcNow.AddSeconds($timeoutSeconds)
}

# Renders the pages, a few at the same time, and leaves no process behind.
function Invoke-Page([object[]]$Pages, [string]$Exe) {
    $next = 0
    $running = @()
    try {
        while ($next -lt $Pages.Count -or $running) {
            while ($next -lt $Pages.Count -and $running.Count -lt $parallel) {
                Start-Page $Pages[$next] $Exe
                $running += $Pages[$next++]
            }

            Start-Sleep -Milliseconds 50
            $running = @($running | Where-Object { -not ($_.Process.HasExited -and $_.Dom.IsCompleted) })
            $late = $running | Where-Object { [DateTime]::UtcNow -gt $_.Deadline } | Select-Object -First 1
            if ($late) { throw "Edge did not finish the state '$($late.State)' in $timeoutSeconds seconds. Run the command again." }
        }
    }
    finally {
        foreach ($page in $running) {
            if (-not $page.Process.HasExited) {
                Start-Process taskkill.exe -ArgumentList "/PID $($page.Process.Id) /T /F" -Wait -WindowStyle Hidden
            }
        }
    }
}

# Reads what the probe reported about a rendered page.
function Read-Page($Page) {
    $png = [IO.FileInfo]"$($Page.Base).png"
    if (-not $png.Exists -or $png.Length -eq 0) { throw "Edge wrote no picture of the state '$($Page.State)'. Run the command again." }
    $report = [Uri]::UnescapeDataString([regex]::Match($Page.Dom.Result, 'data-sforge-render="([^"]*)"').Groups[1].Value).Split("`n")
    if ($report[0] -cne 'ok') {
        $reason = if ($report.Count -gt 1) { $report[1] } else { 'its scripts did not finish' }
        throw "the state '$($Page.State)' of the mockup did not load: $reason. Correct the mockup."
    }

    $Page.Width += [int]$report[1]
    $Page.Height += [int]$report[2]
    $Page.Overflows = [int]$report[1] -or [int]$report[2]
    $Page.Elements = @($report | Select-Object -Skip 3)
}

function Remove-Folder([string]$Path) {
    # Edge's helper processes can hold a file of the profile for a moment after it ended.
    for ($try = 1; [IO.Directory]::Exists($Path); $try++) {
        try { [IO.Directory]::Delete($Path, $true) }
        catch {
            if ($try -ge 20) { throw }
            Start-Sleep -Milliseconds 100
        }
    }
}

function Invoke-Render([string]$Path) {
    $output = [IO.Path]::Combine([IO.Path]::GetDirectoryName($Path), [IO.Path]::GetFileNameWithoutExtension($Path) + '-render')
    Remove-Folder $output
    $exe = Find-Browser

    $html = [IO.File]::ReadAllText($Path)
    $list = [regex]::Match($html, '<body\b[^>]*\sdata-state-list\s*=\s*["'']([^"'']*)["'']').Groups[1].Value
    $states = @($list -split '\s+' | Where-Object { $_ } | Select-Object -Unique)
    if (-not $states) { $states = @('normal') }
    $wrong = $states | Where-Object { $_ -notmatch '^[\w-]+$' } | Select-Object -First 1
    if ($wrong) { throw "the state '$wrong' in data-state-list cannot be a file name. Use letters, digits, and hyphens." }

    $work = [IO.Path]::Combine([IO.Path]::GetTempPath(), 'sforge-mockup-' + [Guid]::NewGuid().ToString('N'))
    try {
        [void][IO.Directory]::CreateDirectory($work)
        $end = $html.LastIndexOf('</body>', [StringComparison]::OrdinalIgnoreCase)
        if ($end -lt 0) { $end = $html.Length }
        $pages = @(foreach ($state in $states) {
            $script = $probe.Replace('__STATE__', $state).Replace('__SWITCHES__', "$($states.Count -gt 1)".ToLowerInvariant())
            $page = [pscustomobject]@{
                State = $state; Base = [IO.Path]::Combine($work, $state); Width = 1400; Height = 1000
                Process = $null; Dom = $null; Noise = $null; Deadline = $null; Overflows = $true; Elements = @()
            }
            [IO.File]::WriteAllText("$($page.Base).html", $html.Insert($end, $script))
            $page
        })

        # A page that is larger than the window is rendered again in a window of its size.
        for ($pass = 1; $pass -le 3; $pass++) {
            $open = @($pages | Where-Object Overflows)
            if (-not $open) { break }
            Invoke-Page $open $exe
            foreach ($page in $open) { Read-Page $page }
        }

        [void][IO.Directory]::CreateDirectory($output)
        try {
            foreach ($page in $pages) { [IO.File]::Copy("$($page.Base).png", [IO.Path]::Combine($output, "$($page.State).png")) }
            $lines = foreach ($page in $pages) { "[$($page.State)]"; $page.Elements }
            [IO.File]::WriteAllLines([IO.Path]::Combine($output, 'elements.txt'), [string[]]$lines)
        }
        catch {
            Remove-Folder $output
            throw
        }
    }
    finally {
        try { Remove-Folder $work } catch { Write-Warning "Could not delete the temporary folder $work." }
    }

    Write-Output "Rendered $($states -join ', ') to $output."
    Write-Output "Open each of these $($pages.Count) pictures, and say which ones you opened:"
    foreach ($page in $pages) { Write-Output "  $([IO.Path]::Combine($output, "$($page.State).png"))" }
    Write-Output "When you cannot see pictures, read $([IO.Path]::Combine($output, 'elements.txt')) and say so."
}

try {
    if ($Extra) { throw "Unknown argument: $($Extra -join ' '). Use -Ref, -Root, or -Browser, and quote a path with spaces." }
    if ($Action -cnotin 'check', 'render') { throw "Unknown action '$Action'. Use check or render." }
    if (-not $Ref) { throw "$Action needs -Ref <file>, for example -Ref .sforge/scratch/programs-v1.html." }
    $rootPath = Find-Root
    try { $path = Resolve-File $Ref -Anywhere }
    catch { throw "The mockup was not ${Action}ed: $($_.Exception.Message). Check the path in -Ref." }
    if ($Action -ceq 'check') {
        Invoke-Check $path
    }
    else {
        try { Invoke-Render $path }
        catch { throw "The mockup was not rendered: $($_.Exception.GetBaseException().Message)" }
    }

    exit 0
}
catch {
    [Console]::Error.WriteLine('MockupCheck.ps1: ' + $_.Exception.GetBaseException().Message)
    exit 1
}

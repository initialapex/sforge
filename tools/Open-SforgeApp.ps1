<#
.SYNOPSIS
    Opens a repository in the sforge app (the script behind /sforge:app).

.DESCRIPTION
    Starts %USERPROFILE%\.sforge\app\versions\<version>\sforge-app.exe, the version tools\sforge-app.json pins, with
    --repo <the main checkout of the repository>, also when called from a task worktree. When that version is not
    installed and the plugin came from GitHub, it installs it first (Install-SforgeApp.ps1). When the plugin came from
    the offline package (a "sforge" marketplace that is a local directory), it never downloads: it starts another
    installed version and names the expected one, or, with none installed, tells to run the package's Install.ps1.
    Windows PowerShell 5.1 or later.

.PARAMETER Repo
    A folder inside the repository. Default: the current folder.
#>
[CmdletBinding()]
param(
    [string]$Repo = (Get-Location).Path
)

$ErrorActionPreference = 'Stop'
$versionsRoot = Join-Path $env:USERPROFILE '.sforge\app\versions'
$manifest = Get-Content -Raw -Path (Join-Path $PSScriptRoot 'sforge-app.json') | ConvertFrom-Json
$version = "$($manifest.version)"

# The main checkout is the first entry of the worktree list, from any worktree (and for a submodule too).
$list = & git -C $Repo worktree list --porcelain 2>$null
if ($LASTEXITCODE -ne 0 -or -not $list) { throw "$Repo is not inside a git repository." }
$main = [System.IO.Path]::GetFullPath((($list | Where-Object { $_ -like 'worktree *' } | Select-Object -First 1) -replace '^worktree ', ''))

function Test-OfflinePlugin {
    if (-not (Get-Command claude -ErrorAction SilentlyContinue)) { return $false }
    $json = (& claude plugin marketplace list --json) -join "`n"
    if ($LASTEXITCODE -ne 0 -or -not $json) { return $false }
    $entry = $json | ConvertFrom-Json | Where-Object { $_.name -eq 'sforge' } | Select-Object -First 1
    return [bool]($entry -and $entry.source -eq 'directory')
}

$exe = Join-Path $versionsRoot "$version\sforge-app.exe"
$started = $version
if (-not (Test-Path $exe)) {
    if (Test-OfflinePlugin) {
        $other = @(Get-ChildItem -Directory -Path $versionsRoot -ErrorAction SilentlyContinue |
            Where-Object { Test-Path (Join-Path $_.FullName 'sforge-app.exe') } |
            Sort-Object LastWriteTime -Descending)
        if ($other.Count -eq 0) {
            Write-Output "The sforge app is not installed. This plugin comes from the offline package, so nothing is downloaded: run Install.ps1 of the offline package to install the app $version."
            exit 1
        }

        $exe = Join-Path $other[0].FullName 'sforge-app.exe'
        $started = $other[0].Name
        Write-Output "This plugin expects the sforge app $version; $started is installed. It comes from the offline package, so nothing is downloaded: run Install.ps1 of the matching offline package to update the app."
    }
    else {
        & (Join-Path $PSScriptRoot 'Install-SforgeApp.ps1')
        if (-not (Test-Path $exe)) { throw "The sforge app $version could not be installed." }
    }
}

# Started from a Claude Code session, the app would inherit the session's own variables (CLAUDECODE, the session ids,
# a throwaway CLAUDE_CONFIG_DIR) and hand them to its claude and sforge processes. Start it as the Start menu does:
# keep a CLAUDE* variable only when the user or the machine defines it.
if ($env:CLAUDECODE) {
    $persistent = @([Environment]::GetEnvironmentVariables('User').Keys) + @([Environment]::GetEnvironmentVariables('Machine').Keys)
    foreach ($name in @([Environment]::GetEnvironmentVariables('Process').Keys)) {
        if (($name -like 'CLAUDE*' -or $name -eq 'AI_AGENT') -and $persistent -notcontains $name) {
            [Environment]::SetEnvironmentVariable($name, $null, 'Process')
        }
    }
}

Start-Process -FilePath $exe -ArgumentList @('--repo', "`"$main`"") -WorkingDirectory $main
Write-Output "Started the sforge app $started on $main."

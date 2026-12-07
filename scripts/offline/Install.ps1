<#
.SYNOPSIS
    Installs, updates, or removes the sforge plugin from this offline package (user scope).

.DESCRIPTION
    Copies the sforge folder of this package to a fixed location, registers it as the "sforge" marketplace
    (a local directory), and installs the plugin for the current user. Running it again updates the copy and
    the plugin. It changes no system settings. Windows PowerShell 5.1 or later; needs the claude command.

.PARAMETER Destination
    Where the plugin files live. Do not move the folder afterwards. Default: %LOCALAPPDATA%\sforge\marketplace.

.PARAMETER Force
    Replace an existing "sforge" marketplace from another source (for example GitHub) without asking.

.PARAMETER Uninstall
    Uninstall the plugin, remove the marketplace, and delete the copied folder.
#>
[CmdletBinding()]
param(
    [string]$Destination = (Join-Path $env:LOCALAPPDATA 'sforge\marketplace'),
    [switch]$Force,
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$marketplace = 'sforge'
$pluginId = 'sforge@sforge'
$source = Join-Path $PSScriptRoot 'sforge'

if (-not (Get-Command claude -ErrorAction SilentlyContinue)) {
    throw 'The claude command was not found. Install Claude Code first.'
}

function Invoke-Claude {
    & claude @args
    if ($LASTEXITCODE -ne 0) { throw "claude $($args -join ' ') failed." }
}

function Get-Marketplace {
    $list = (& claude plugin marketplace list --json) -join "`n" | ConvertFrom-Json
    return $list | Where-Object { $_.name -eq $marketplace } | Select-Object -First 1
}

function Test-SamePath([string]$a, [string]$b) {
    if (-not $a -or -not $b) { return $false }
    return [System.IO.Path]::GetFullPath($a).TrimEnd('\') -ieq [System.IO.Path]::GetFullPath($b).TrimEnd('\')
}

$existing = Get-Marketplace
$ours = $existing -and $existing.source -eq 'directory' -and (Test-SamePath $existing.path $Destination)

if ($Uninstall) {
    if ($existing) {
        & claude plugin uninstall $pluginId --scope user 2>$null | Out-Null
        Invoke-Claude plugin marketplace remove $marketplace | Out-Null
    }
    if (Test-Path $Destination) { Remove-Item -Recurse -Force $Destination }
    Write-Output 'sforge is uninstalled.'
    exit 0
}

if (-not (Test-Path (Join-Path $source '.claude-plugin\plugin.json'))) {
    throw "No sforge folder next to this script ($source). Extract the whole zip first."
}

# Another "sforge" marketplace (for example the online one) must go first; removing it uninstalls its plugins.
if ($existing -and -not $ours) {
    Write-Output "A marketplace named '$marketplace' already exists (source: $($existing.source), $($existing.path))."
    Write-Output 'Replacing it removes that marketplace and uninstalls its sforge plugin, then installs this package.'
    if (-not $Force) {
        $answer = Read-Host 'Replace it? (y/N)'
        if ($answer -notmatch '^[yY]') { Write-Output 'Nothing changed.'; exit 1 }
    }
    Invoke-Claude plugin marketplace remove $marketplace | Out-Null
    $existing = $null
}

# Copy the plugin files: clear the folder first so removed files do not linger.
if (Test-Path $Destination) { Remove-Item -Recurse -Force $Destination }
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
Get-ChildItem -Force -Path $source | Copy-Item -Recurse -Force -Destination $Destination

if ($ours) {
    # Reinstall instead of "plugin update": an update with an unchanged plugin version keeps the old cached files.
    Invoke-Claude plugin marketplace update $marketplace | Out-Null
    & claude plugin uninstall $pluginId --scope user 2>$null | Out-Null
    Invoke-Claude plugin install $pluginId --scope user | Out-Null
    $action = 'Updated'
}
else {
    Invoke-Claude plugin marketplace add $Destination | Out-Null
    Invoke-Claude plugin install $pluginId --scope user | Out-Null
    $action = 'Installed'
}

$cli = & (Join-Path $Destination 'tools\sforge.exe') --version
$glabExe = Join-Path $Destination 'tools\glab.exe'
$glab = if (Test-Path $glabExe) { (& $glabExe --version | Select-Object -First 1).Trim() } else { 'glab not included' }
Write-Output "$action sforge (CLI $cli; $glab) from $Destination."
Write-Output 'Start a new Claude Code session, then run /sforge:setup in each repository that should use sforge.'

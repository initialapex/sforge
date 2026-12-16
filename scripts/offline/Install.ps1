<#
.SYNOPSIS
    Installs, updates, or removes the sforge plugin, its companion plugins, and the sforge app from this offline
    package (user scope).

.DESCRIPTION
    Copies the sforge folder of this package to a fixed location, registers it as the "sforge" marketplace
    (a local directory), and installs the plugin and the companion plugins under plugins\ (third-party skills,
    for example sforge-web) for the current user. It then installs the app from app\ into %USERPROFILE%\.sforge\app\versions\<version>\ with
    a Start menu shortcut (tools\Install-SforgeApp.ps1). Running it again updates the copy, the plugins, and the app.
    It changes no system settings. Windows PowerShell 5.1 or later; needs the claude command.

.PARAMETER Destination
    Where the plugin files live. Do not move the folder afterwards. Default: %USERPROFILE%\.sforge\marketplace,
    outside AppData, which the Claude desktop app redirects into its own package for anything run from it. An
    install of an earlier package at the old default, %LOCALAPPDATA%\sforge\marketplace, moves here.

.PARAMETER Force
    Replace an existing "sforge" marketplace from another source (for example GitHub) without asking.

.PARAMETER SkipApp
    Do not install the sforge app.

.PARAMETER Uninstall
    Uninstall the plugins, remove the marketplace, delete the copied folder, and remove the app and its shortcut. The
    app's data (%USERPROFILE%\.sforge\app outside versions\) stays.
#>
[CmdletBinding()]
param(
    [string]$Destination = (Join-Path $env:USERPROFILE '.sforge\marketplace'),
    [switch]$Force,
    [switch]$SkipApp,
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$marketplace = 'sforge'
$pluginId = 'sforge@sforge'
$source = Join-Path $PSScriptRoot 'sforge'
$appInstaller = Join-Path $source 'tools\Install-SforgeApp.ps1'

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

# The companion plugins of a marketplace folder: entries whose source is a folder under plugins\.
function Get-CompanionIds([string]$folder) {
    $file = Join-Path $folder '.claude-plugin\marketplace.json'
    if (-not (Test-Path $file)) { return @() }
    $manifest = [System.IO.File]::ReadAllText($file) | ConvertFrom-Json
    return @($manifest.plugins | Where-Object { $_.source -is [string] -and $_.source -like './plugins/*' } |
        ForEach-Object { "$($_.name)@$marketplace" })
}

function Test-SamePath([string]$a, [string]$b) {
    if (-not $a -or -not $b) { return $false }
    return [System.IO.Path]::GetFullPath($a).TrimEnd('\') -ieq [System.IO.Path]::GetFullPath($b).TrimEnd('\')
}

$existing = Get-Marketplace
$ours = $existing -and $existing.source -eq 'directory' -and (Test-SamePath $existing.path $Destination)

# An install of an earlier package at the old default is ours too: it moves to the destination without asking.
$legacy = Join-Path $env:LOCALAPPDATA 'sforge\marketplace'
$earlier = $existing -and -not $ours -and $existing.source -eq 'directory' -and (Test-SamePath $existing.path $legacy)

if ($Uninstall) {
    if (Test-Path $appInstaller) { & $appInstaller -Uninstall }
    if ($existing) {
        $installed = if ($earlier) { $legacy } else { $Destination }
        foreach ($id in (Get-CompanionIds $installed)) { & claude plugin uninstall $id --scope user 2>$null | Out-Null }
        & claude plugin uninstall $pluginId --scope user 2>$null | Out-Null
        Invoke-Claude plugin marketplace remove $marketplace | Out-Null
    }
    if (Test-Path $Destination) { Remove-Item -Recurse -Force $Destination }
    if ($earlier -and (Test-Path $legacy)) { Remove-Item -Recurse -Force $legacy }
    Write-Output 'sforge is uninstalled.'
    exit 0
}

if (-not (Test-Path (Join-Path $source '.claude-plugin\plugin.json'))) {
    throw "No sforge folder next to this script ($source). Extract the whole zip first."
}

if ($earlier) {
    foreach ($id in (Get-CompanionIds $legacy)) { & claude plugin uninstall $id --scope user 2>$null | Out-Null }
    & claude plugin uninstall $pluginId --scope user 2>$null | Out-Null
    Invoke-Claude plugin marketplace remove $marketplace | Out-Null
    $existing = $null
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

# Companions of the copy installed before, so that one this package no longer has is uninstalled too.
$oldCompanions = if ($ours) { Get-CompanionIds $Destination } else { @() }

# Copy the plugin files: clear the folder first so removed files do not linger.
if (Test-Path $Destination) { Remove-Item -Recurse -Force $Destination }
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
Get-ChildItem -Force -Path $source | Copy-Item -Recurse -Force -Destination $Destination

if ($ours) {
    # Reinstall instead of "plugin update": an update with an unchanged plugin version keeps the old cached files.
    Invoke-Claude plugin marketplace update $marketplace | Out-Null
    foreach ($id in $oldCompanions) { & claude plugin uninstall $id --scope user 2>$null | Out-Null }
    & claude plugin uninstall $pluginId --scope user 2>$null | Out-Null
    Invoke-Claude plugin install $pluginId --scope user | Out-Null
    $action = 'Updated'
}
else {
    Invoke-Claude plugin marketplace add $Destination | Out-Null
    Invoke-Claude plugin install $pluginId --scope user | Out-Null
    $action = 'Installed'
}

$companions = Get-CompanionIds $Destination
foreach ($id in $companions) { Invoke-Claude plugin install $id --scope user | Out-Null }

if ($earlier) {
    if (Test-Path $legacy) { Remove-Item -Recurse -Force $legacy }
    Write-Output "Moved the earlier install from $legacy."
}

# The app: the pinned zip in app\, installed by the plugin's own installer, which checks its SHA256.
$appZip = Get-ChildItem -File -Path (Join-Path $PSScriptRoot 'app') -Filter 'sforge-app-v*-win-x64.zip' -ErrorAction SilentlyContinue |
    Select-Object -First 1
if ($SkipApp) {
    Write-Output 'The sforge app was not installed (-SkipApp).'
}
elseif (-not $appZip) {
    Write-Output 'This package has no app (no app\sforge-app-v*-win-x64.zip); only the plugin was installed.'
}
else {
    & (Join-Path $Destination 'tools\Install-SforgeApp.ps1') -SourcePath $appZip.FullName
}

$cli = & (Join-Path $Destination 'tools\sforge.exe') --version
$glabExe = Join-Path $Destination 'tools\glab.exe'
$glab = if (Test-Path $glabExe) { (& $glabExe --version | Select-Object -First 1).Trim() } else { 'glab not included' }
Write-Output "$action sforge (CLI $cli; $glab) from $Destination."
if ($companions.Count -gt 0) { Write-Output "Companion plugins: $(($companions | ForEach-Object { $_ -replace '@.*$', '' }) -join ', ')." }
Write-Output 'Start a new Claude Code session, then run /sforge:setup in each repository that should use sforge.'

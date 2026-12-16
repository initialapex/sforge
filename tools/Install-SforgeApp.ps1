<#
.SYNOPSIS
    Installs, updates, or removes the sforge app that this plugin version pins (current user only).

.DESCRIPTION
    Reads tools\sforge-app.json (version, download URL, SHA256). Installs the app's release zip into
    %USERPROFILE%\.sforge\app\versions\<version>\ and points the Start menu shortcut "sforge" at it. When that
    version is already installed, only the shortcut is checked. Other versions are deleted when they can be; one
    that is in use stays until a later run. The app's data in %USERPROFILE%\.sforge\app (outside versions\) is never
    touched. Windows PowerShell 5.1 or later.

.PARAMETER SourcePath
    Install this local zip (the offline package's app\ folder) instead of downloading. Its SHA256 must match.

.PARAMETER Uninstall
    Remove every installed version and the shortcut; keep the app's data.
#>
[CmdletBinding()]
param(
    [string]$SourcePath,
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$dataRoot = Join-Path $env:USERPROFILE '.sforge\app'
$versionsRoot = Join-Path $dataRoot 'versions'
$shortcut = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\sforge.lnk'
$stampName = '.sforge-app.sha256'

# Deletes every folder under versions\ except the one to keep; returns the folders that are still there.
function Remove-OtherVersions([string]$keep) {
    $left = @()
    if (-not (Test-Path $versionsRoot)) { return $left }
    foreach ($folder in Get-ChildItem -Directory -Force -Path $versionsRoot) {
        if ($keep -and $folder.Name -eq $keep) { continue }
        try { Remove-Item -Recurse -Force -Path $folder.FullName }
        catch { $left += $folder.FullName }
    }
    return $left
}

if ($Uninstall) {
    if (Test-Path $shortcut) { Remove-Item -Force $shortcut }
    $left = @(Remove-OtherVersions $null)
    if ($left.Count -eq 0 -and (Test-Path $versionsRoot)) { Remove-Item -Recurse -Force $versionsRoot }
    foreach ($folder in $left) { Write-Output "$folder could not be removed (is the app running?); delete it after closing the app." }
    Write-Output "The sforge app is uninstalled. Its data stays in $dataRoot; delete that folder to remove it too."
    exit 0
}

$manifest = Get-Content -Raw -Path (Join-Path $PSScriptRoot 'sforge-app.json') | ConvertFrom-Json
$version = "$($manifest.version)"
$expected = "$($manifest.sha256)".ToUpperInvariant()
if ($version -notmatch '^[0-9A-Za-z][0-9A-Za-z.+-]*$') { throw "tools\sforge-app.json has no usable version ('$version')." }
if (-not $expected) { throw "tools\sforge-app.json has no sha256 for version $version; the app cannot be verified." }

$target = Join-Path $versionsRoot $version
$exe = Join-Path $target 'sforge-app.exe'
$stamp = Join-Path $target $stampName

$installed = (Test-Path $exe) -and (Test-Path $stamp) -and ((Get-Content -Raw $stamp).Trim() -eq $expected)
if ($installed) {
    Write-Output "The sforge app $version is already installed: $exe"
}
else {
    New-Item -ItemType Directory -Force -Path $versionsRoot | Out-Null
    $incoming = Join-Path $versionsRoot ('.incoming-' + [guid]::NewGuid().ToString('N'))
    $download = $null
    try {
        $zip = $SourcePath
        if (-not $zip) {
            $download = Join-Path ([System.IO.Path]::GetTempPath()) ('sforge-app-' + [guid]::NewGuid().ToString('N') + '.zip')
            $url = "$($manifest.url)".Replace('{version}', $version)
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $download
            $zip = $download
        }

        $actual = (Get-FileHash -Algorithm SHA256 -Path $zip).Hash
        if ($actual -ne $expected) {
            throw "The SHA256 of $zip is $actual, but tools\sforge-app.json pins $expected for version $version. Nothing was installed."
        }

        # Unpack beside the target, then move it into place, so a crash never leaves a half-filled version folder.
        Expand-Archive -Path $zip -DestinationPath $incoming
        if (-not (Test-Path (Join-Path $incoming 'sforge-app.exe'))) { throw "$zip has no sforge-app.exe at its top. Nothing was installed." }
        Set-Content -Path (Join-Path $incoming $stampName) -Value $expected -Encoding ASCII
        if (Test-Path $target) { Remove-Item -Recurse -Force $target }
        Move-Item -Path $incoming -Destination $target
    }
    finally {
        if ($download -and (Test-Path $download)) { Remove-Item -Force $download }
        if (Test-Path $incoming) { Remove-Item -Recurse -Force $incoming -ErrorAction SilentlyContinue }
    }

    Write-Output "Installed the sforge app $version to $target."
}

# The shortcut always points at this version; recreating it also repairs a deleted or moved one.
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $shortcut) | Out-Null
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut($shortcut)
$link.TargetPath = $exe
$link.WorkingDirectory = $target
$link.Description = 'sforge'
$link.Save()
Write-Output "Start menu shortcut: $shortcut"

foreach ($folder in (Remove-OtherVersions $version)) {
    Write-Output "$folder could not be removed (the app may be running); the next install removes it."
}

# WebView2 is part of Windows 11; without it the app runs, but its HTML views stay empty.
$webView2 = $null
foreach ($key in @(
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
        'HKLM:\SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
        'HKCU:\Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}')) {
    $pv = (Get-ItemProperty -Path $key -Name pv -ErrorAction SilentlyContinue).pv
    if ($pv -and $pv -ne '0.0.0.0') { $webView2 = $pv; break }
}

if ($webView2) {
    Write-Output "WebView2 runtime $webView2."
}
else {
    Write-Output 'Warning: the WebView2 runtime was not found. The app starts, but its HTML views (chat, mockups) stay empty until the Evergreen WebView2 Runtime is installed.'
}

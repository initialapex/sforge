<#
.SYNOPSIS
    Installs the sforge CLI (tools\sforge.exe) that this plugin version needs.

.DESCRIPTION
    Reads tools\sforge-cli.json (version, download URL, SHA256). When tools\sforge.exe already has that
    version and hash, nothing changes. Otherwise it downloads the release asset (or copies -SourcePath),
    checks the SHA256, and moves it into place. Windows PowerShell 5.1 or later.

.PARAMETER SourcePath
    Install this local sforge.exe instead of downloading (offline use, or a development build).
    The SHA256 check is skipped for a development build when the manifest has no hash yet.

.PARAMETER Force
    Reinstall even when the installed executable matches.
#>
[CmdletBinding()]
param(
    [string]$SourcePath,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$tools = $PSScriptRoot
$exe = Join-Path $tools 'sforge.exe'
$manifest = Get-Content -Raw -Path (Join-Path $tools 'sforge-cli.json') | ConvertFrom-Json
$version = $manifest.version
$expectedHash = "$($manifest.sha256)".ToUpperInvariant()

function Get-InstalledVersion {
    if (-not (Test-Path $exe)) { return $null }
    try { return (& $exe --version 2>$null | Select-Object -First 1).Trim() } catch { return $null }
}

function Test-Hash([string]$path) {
    if ([string]::IsNullOrEmpty($expectedHash)) { return $true }
    return (Get-FileHash -Algorithm SHA256 -Path $path).Hash -eq $expectedHash
}

$installed = Get-InstalledVersion

# Before a version is published (no hash yet), a development build of that version, such as 0.1.0-dev, is accepted.
$versionMatches = $installed -eq $version -or ([string]::IsNullOrEmpty($expectedHash) -and $installed -like "$version-*")
if (-not $Force -and $versionMatches -and (Test-Hash $exe)) {
    Write-Output "sforge CLI $installed is installed: $exe"
    exit 0
}

$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("sforge-" + [guid]::NewGuid().ToString('N') + '.exe')
try {
    if ($SourcePath) {
        Copy-Item -Path $SourcePath -Destination $temp
    }
    else {
        if ([string]::IsNullOrEmpty($expectedHash)) {
            throw "tools\sforge-cli.json has no sha256 for version $version; a download cannot be verified. Use -SourcePath with a local build."
        }

        $url = $manifest.url.Replace('{version}', $version)
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $temp
    }

    if (-not (Test-Hash $temp)) {
        throw "The SHA256 of the sforge CLI does not match tools\sforge-cli.json; nothing was installed."
    }

    Move-Item -Force -Path $temp -Destination $exe
}
finally {
    if (Test-Path $temp) { Remove-Item -Force $temp }
}

$now = Get-InstalledVersion
if ($now -ne $version -and -not $SourcePath) {
    throw "Installed sforge CLI reports version '$now', expected '$version'."
}

Write-Output "Installed sforge CLI $now to $exe"

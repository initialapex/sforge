<#
.SYNOPSIS
    Builds the sforge offline package: the plugin with the sforge CLI inside, for machines without GitHub access.

.DESCRIPTION
    Exports the tracked files of a git ref (git archive, so untracked files such as discussion notes never get in),
    adds tools\sforge.exe, and writes sforge-offline-v<version>[-<commit>].zip with Install.ps1, README.md, and
    VERSIONS.md next to the plugin folder. The packer needs network access to download the CLI; installers do not.
    Windows PowerShell 5.1 or later.

.PARAMETER Ref
    The git ref to package. Default: HEAD.

.PARAMETER CliPath
    Use this local sforge.exe instead of downloading the version in tools\sforge-cli.json. Its SHA256 must match
    the manifest unless -AllowUnverifiedCli is given (development builds).

.PARAMETER AllowUnverifiedCli
    Accept a -CliPath executable whose SHA256 differs from the manifest. The package is then marked unverified.

.PARAMETER OutDir
    Output folder. Default: artifacts\offline in the repository.
#>
[CmdletBinding()]
param(
    [string]$Ref = 'HEAD',
    [string]$CliPath,
    [switch]$AllowUnverifiedCli,
    [string]$OutDir
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
if (-not $OutDir) { $OutDir = Join-Path $repo 'artifacts\offline' }

function Invoke-Git {
    $output = & git -C $repo @args
    if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') failed." }
    return $output
}

$commit = (Invoke-Git rev-parse --short $Ref).Trim()
$pluginJson = (Invoke-Git show "${Ref}:.claude-plugin/plugin.json") -join "`n" | ConvertFrom-Json
$version = $pluginJson.version
$tags = @(Invoke-Git tag --points-at $Ref)
$name = if ($tags -contains "v$version") { "sforge-offline-v$version" } else { "sforge-offline-v$version-$commit" }

$staging = Join-Path ([System.IO.Path]::GetTempPath()) ("sforge-offline-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $staging | Out-Null
try {
    # 1. Tracked files of the ref only.
    $archive = Join-Path $staging 'export.zip'
    Invoke-Git archive --format=zip --prefix=sforge/ -o $archive $Ref | Out-Null
    Expand-Archive -Path $archive -DestinationPath $staging
    Remove-Item $archive
    $plugin = Join-Path $staging 'sforge'

    # 2. The sforge CLI, verified against the manifest.
    $manifest = Get-Content -Raw (Join-Path $plugin 'tools\sforge-cli.json') | ConvertFrom-Json
    $expected = "$($manifest.sha256)".ToUpperInvariant()
    $exe = Join-Path $plugin 'tools\sforge.exe'
    if ($CliPath) {
        Copy-Item -Path $CliPath -Destination $exe
    }
    else {
        if (-not $expected) { throw "tools\sforge-cli.json at $Ref has no sha256; pass -CliPath." }
        $url = $manifest.url.Replace('{version}', $manifest.version)
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $exe
    }

    $actual = (Get-FileHash -Algorithm SHA256 -Path $exe).Hash
    $verified = $expected -and ($actual -eq $expected)
    if (-not $verified -and -not $AllowUnverifiedCli) {
        throw "The CLI's SHA256 ($actual) does not match tools\sforge-cli.json ($expected). Use -AllowUnverifiedCli for a development package."
    }

    $cliVersion = (& $exe --version | Select-Object -First 1).Trim()

    # 3. Installer, readme, and versions next to the plugin folder.
    Copy-Item (Join-Path $PSScriptRoot 'offline\Install.ps1') $staging
    Copy-Item (Join-Path $PSScriptRoot 'offline\README.md') $staging
    $versions = @(
        '# Versions',
        '',
        '| Part | Version | Source |',
        '|------|---------|--------|',
        "| sforge plugin | $version | commit $commit |",
        "| sforge CLI | $cliVersion | SHA256 $actual$(if (-not $verified) { ' (not verified against the manifest)' }) |"
    )
    Set-Content -Path (Join-Path $staging 'VERSIONS.md') -Value $versions -Encoding UTF8

    # 4. The zip and its checksum.
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    $zip = Join-Path $OutDir "$name.zip"
    if (Test-Path $zip) { Remove-Item $zip }
    Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip
    $zipHash = (Get-FileHash -Algorithm SHA256 -Path $zip).Hash
    Set-Content -Path "$zip.sha256" -Value "$zipHash  $name.zip" -Encoding ASCII

    Write-Output "Built $zip"
    Write-Output "Plugin $version ($commit), CLI $cliVersion$(if (-not $verified) { ' [unverified CLI]' })"
}
finally {
    Remove-Item -Recurse -Force $staging -ErrorAction SilentlyContinue
}

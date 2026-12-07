<#
.SYNOPSIS
    Builds the sforge offline package: the plugin with the sforge CLI inside, for machines without GitHub access.

.DESCRIPTION
    Exports the tracked files of a git ref (git archive, so untracked files such as discussion notes never get in),
    adds tools\sforge.exe and tools\glab.exe (the GitLab CLI, for merge requests on a self-hosted GitLab), and
    writes sforge-offline-v<version>[-<commit>].zip with Install.ps1, README.md, and VERSIONS.md next to the plugin
    folder. The packer needs network access to download the CLI and glab; installers do not.
    Windows PowerShell 5.1 or later.

.PARAMETER Ref
    The git ref to package. Default: HEAD.

.PARAMETER CliPath
    Use this local sforge.exe instead of downloading the version in tools\sforge-cli.json. Its SHA256 must match
    the manifest unless -AllowUnverifiedCli is given (development builds).

.PARAMETER AllowUnverifiedCli
    Accept a -CliPath executable whose SHA256 differs from the manifest. The package is then marked unverified.

.PARAMETER GlabPath
    Use this local glab.exe instead of downloading the release zip in tools\glab.json. It must carry a valid
    Authenticode signature by the signer in the manifest (GitLab Inc.) unless -AllowUnverifiedGlab is given.

.PARAMETER AllowUnverifiedGlab
    Accept a -GlabPath executable without that signature. The package is then marked unverified.

.PARAMETER GlabManifest
    Read the glab version, download URL, and SHA256 from this file instead of tools\glab.json of the ref.

.PARAMETER OutDir
    Output folder. Default: artifacts\offline in the repository.
#>
[CmdletBinding()]
param(
    [string]$Ref = 'HEAD',
    [string]$CliPath,
    [switch]$AllowUnverifiedCli,
    [string]$GlabPath,
    [switch]$AllowUnverifiedGlab,
    [string]$GlabManifest,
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

    # 3. glab: the pinned release zip, or a local exe signed by the manifest's signer.
    $glabManifestPath = if ($GlabManifest) { $GlabManifest } else { Join-Path $plugin 'tools\glab.json' }
    $glabInfo = Get-Content -Raw $glabManifestPath | ConvertFrom-Json
    $glab = Join-Path $plugin 'tools\glab.exe'
    if ($GlabPath) {
        Copy-Item -Path $GlabPath -Destination $glab
        $signature = Get-AuthenticodeSignature -FilePath $glab
        $signer = if ($signature.SignerCertificate) { $signature.SignerCertificate.GetNameInfo('SimpleName', $false) } else { '' }
        $organization = if ($signature.SignerCertificate -and $signature.SignerCertificate.Subject -match '(^|, )O=([^,]+)') { $Matches[2] } else { '' }
        $glabVerified = $signature.Status -eq 'Valid' -and ($organization -eq $glabInfo.signer -or $signer -eq $glabInfo.signer)
        $glabCheck = if ($glabVerified) { "signed by $($glabInfo.signer)" } else { 'not verified' }
        if (-not $glabVerified -and -not $AllowUnverifiedGlab) {
            throw "$GlabPath is not signed by $($glabInfo.signer) (signature: $($signature.Status), signer: '$signer'). Use -AllowUnverifiedGlab for a development package."
        }
    }
    else {
        $glabZip = Join-Path $staging 'glab.zip'
        $glabUrl = $glabInfo.url.Replace('{version}', $glabInfo.version)
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $glabUrl -OutFile $glabZip
        $zipActual = (Get-FileHash -Algorithm SHA256 -Path $glabZip).Hash
        $zipExpected = "$($glabInfo.sha256)".ToUpperInvariant()
        if ($zipActual -ne $zipExpected) {
            throw "The glab zip's SHA256 ($zipActual) does not match $glabManifestPath ($zipExpected)."
        }

        $glabFiles = Join-Path $staging 'glab'
        Expand-Archive -Path $glabZip -DestinationPath $glabFiles
        Copy-Item -Path (Join-Path $glabFiles $glabInfo.exe) -Destination $glab
        Remove-Item -Recurse -Force $glabZip, $glabFiles
        $glabVerified = $true
        $glabCheck = "release zip SHA256 $zipActual"
    }

    Copy-Item (Join-Path $PSScriptRoot 'offline\glab-LICENSE.txt') (Join-Path $plugin 'tools\glab-LICENSE.txt')
    $glabVersion = (& $glab --version | Select-Object -First 1).Trim()
    $glabHash = (Get-FileHash -Algorithm SHA256 -Path $glab).Hash

    # 4. Installer, readme, and versions next to the plugin folder.
    Copy-Item (Join-Path $PSScriptRoot 'offline\Install.ps1') $staging
    Copy-Item (Join-Path $PSScriptRoot 'offline\README.md') $staging
    $versions = @(
        '# Versions',
        '',
        '| Part | Version | Source |',
        '|------|---------|--------|',
        "| sforge plugin | $version | commit $commit |",
        "| sforge CLI | $cliVersion | SHA256 $actual$(if (-not $verified) { ' (not verified against the manifest)' }) |",
        "| glab (GitLab CLI, MIT license: sforge\tools\glab-LICENSE.txt) | $glabVersion | SHA256 $glabHash; $glabCheck |"
    )
    Set-Content -Path (Join-Path $staging 'VERSIONS.md') -Value $versions -Encoding UTF8

    # 5. The zip and its checksum.
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    $zip = Join-Path $OutDir "$name.zip"
    if (Test-Path $zip) { Remove-Item $zip }
    Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip
    $zipHash = (Get-FileHash -Algorithm SHA256 -Path $zip).Hash
    Set-Content -Path "$zip.sha256" -Value "$zipHash  $name.zip" -Encoding ASCII

    Write-Output "Built $zip"
    Write-Output "Plugin $version ($commit), CLI $cliVersion$(if (-not $verified) { ' [unverified CLI]' }), $glabVersion$(if (-not $glabVerified) { ' [unverified glab]' })"
}
finally {
    Remove-Item -Recurse -Force $staging -ErrorAction SilentlyContinue
}

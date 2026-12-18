<#
.SYNOPSIS
    Builds the sforge offline package: the plugin with the sforge CLI inside, and the sforge app, for machines without
    GitHub access.

.DESCRIPTION
    Exports the tracked files of a git ref (git archive, so untracked files such as discussion notes never get in),
    adds tools\sforge.exe and tools\glab.exe (the GitLab CLI, for merge requests on a self-hosted GitLab), puts the
    companion plugins of the marketplace (third-party skills pinned by commit) under plugins\<name> with their
    licenses and points the packaged marketplace.json at them, puts the app's release zip pinned by
    tools\sforge-app.json in app\ at the top of the package (outside the plugin folder), and writes
    sforge-offline-v<version>[-<commit>].zip with Install.ps1, README.md, and VERSIONS.md next to the plugin folder.
    The packer needs network access to download the CLI, glab, the app, and the companions; installers do not.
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

.PARAMETER AppPath
    Use this local app zip instead of downloading the version in tools\sforge-app.json. Its SHA256 must match the
    manifest unless -AllowUnverifiedApp is given (development builds).

.PARAMETER AllowUnverifiedApp
    Accept an -AppPath zip whose SHA256 differs from the manifest. The packaged sforge-app.json then pins that zip's
    hash so the installer accepts it, and the package is marked unverified.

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
    [string]$AppPath,
    [switch]$AllowUnverifiedApp,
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

function Add-CompanionPlugins {
    param([string]$Plugin, [string]$DownloadFolder)
    # Every marketplace entry with a git-subdir source is a companion plugin pinned by sha. Download that commit,
    # copy only the entry's skill folders (relative to the source path) to plugins\<name>, give each folder a
    # license file, and point the entry of the packaged marketplace.json at the local folder. Returns the
    # VERSIONS.md rows.
    $licensePattern = '^(LICENSE|LICENCE|COPYING)(\.(txt|md))?$'
    $marketplacePath = Join-Path $Plugin '.claude-plugin\marketplace.json'
    $marketplace = [System.IO.File]::ReadAllText($marketplacePath) | ConvertFrom-Json
    $downloads = @{}
    $rows = @()
    foreach ($entry in $marketplace.plugins) {
        $src = $entry.source
        if ($src -is [string]) { continue }
        if ($src.source -ne 'git-subdir' -or "$($src.url)" -notmatch '^https://github\.com/([^/]+/[^/]+)\.git$' -or
            "$($src.sha)" -notmatch '^[0-9a-f]{40}$') {
            throw "Marketplace entry $($entry.name) cannot be packaged: it needs a git-subdir source with a GitHub URL, pinned by a 40-hex sha."
        }
        $repoName = ([regex]::Match($src.url, '^https://github\.com/([^/]+/[^/]+)\.git$')).Groups[1].Value
        $subdir = ("$($src.path)" -replace '^\./', '').Trim('/') -replace '/', '\'

        $key = "$repoName@$($src.sha)"
        if (-not $downloads.ContainsKey($key)) {
            $index = $downloads.Count
            $zip = Join-Path $DownloadFolder "upstream-$index.zip"
            $dir = Join-Path $DownloadFolder "upstream-$index"
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -UseBasicParsing -Uri "https://codeload.github.com/$repoName/zip/$($src.sha)" -OutFile $zip
            Expand-Archive -Path $zip -DestinationPath $dir
            Remove-Item $zip
            $root = @(Get-ChildItem -Directory -Path $dir)
            if ($root.Count -ne 1) { throw "The archive of $key does not hold exactly one top folder." }
            $downloads[$key] = $root[0].FullName
        }

        $upstream = $downloads[$key]
        $repoLicense = Get-ChildItem -File -Path $upstream | Where-Object { $_.Name -match $licensePattern } | Select-Object -First 1
        $target = Join-Path $Plugin "plugins\$($entry.name)"
        foreach ($skill in $entry.skills) {
            $relative = ($skill -replace '^\./', '') -replace '/', '\'
            $from = if ($subdir) { Join-Path (Join-Path $upstream $subdir) $relative } else { Join-Path $upstream $relative }
            if (-not (Test-Path (Join-Path $from 'SKILL.md'))) { throw "$repoName at $($src.sha) has no $($src.path)/$skill/SKILL.md." }
            $to = Join-Path $target $relative
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $to) | Out-Null
            Copy-Item -Recurse -Path $from -Destination $to
            $own = @(Get-ChildItem -File -Path $to | Where-Object { $_.Name -match $licensePattern })
            if ($own.Count -eq 0) {
                if (-not $repoLicense) { throw "$skill of $repoName has no license file, and the repository root has none." }
                Copy-Item -Path $repoLicense.FullName -Destination (Join-Path $to 'LICENSE')
            }
        }

        $entry.source = "./plugins/$($entry.name)"
        $skillNames = ($entry.skills | ForEach-Object { Split-Path -Leaf $_ }) -join ', '
        $rows += "| $($entry.name) (companion plugin, $($entry.license)): $skillNames | $($src.sha.Substring(0, 7)) | $repoName commit $($src.sha) |"
    }

    # Write without a byte order mark.
    $json = $marketplace | ConvertTo-Json -Depth 20
    [System.IO.File]::WriteAllText($marketplacePath, $json, (New-Object System.Text.UTF8Encoding($false)))
    return $rows
}

# Peel the ref to its commit: an annotated tag has its own object id.
$commit = (Invoke-Git rev-parse --short "$Ref^{commit}").Trim()
$pluginJson = (Invoke-Git show "${Ref}:.claude-plugin/plugin.json") -join "`n" | ConvertFrom-Json
$version = $pluginJson.version
$tags = @(Invoke-Git tag --points-at $Ref)
$name = if ($tags -contains "v$version") { "sforge-offline-v$version" } else { "sforge-offline-v$version-$commit" }

$staging = Join-Path ([System.IO.Path]::GetTempPath()) ("sforge-offline-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $staging | Out-Null
# The companion source archives go outside the staging folder: everything in staging ships in the zip.
$downloadFolder = Join-Path ([System.IO.Path]::GetTempPath()) ("sforge-offline-upstream-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $downloadFolder | Out-Null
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

    # 4. The app: the pinned release zip, or a local zip, in app\ beside the plugin folder.
    $appManifestPath = Join-Path $plugin 'tools\sforge-app.json'
    $appInfo = Get-Content -Raw $appManifestPath | ConvertFrom-Json
    $appExpected = "$($appInfo.sha256)".ToUpperInvariant()
    $appFolder = Join-Path $staging 'app'
    New-Item -ItemType Directory -Path $appFolder | Out-Null
    $appZip = Join-Path $appFolder "sforge-app-v$($appInfo.version)-win-x64.zip"
    if ($AppPath) {
        Copy-Item -Path $AppPath -Destination $appZip
    }
    else {
        if (-not $appExpected) { throw "tools\sforge-app.json at $Ref has no sha256; pass -AppPath." }
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $appInfo.url.Replace('{version}', $appInfo.version) -OutFile $appZip
    }

    $appActual = (Get-FileHash -Algorithm SHA256 -Path $appZip).Hash
    $appVerified = $appExpected -and ($appActual -eq $appExpected)
    if (-not $appVerified) {
        if (-not $AllowUnverifiedApp) {
            throw "The app zip's SHA256 ($appActual) does not match tools\sforge-app.json ($appExpected). Use -AllowUnverifiedApp for a development package."
        }

        # The installer checks the zip against the packaged manifest: pin the development zip there.
        $appInfo.sha256 = $appActual
        [System.IO.File]::WriteAllText($appManifestPath, ($appInfo | ConvertTo-Json), (New-Object System.Text.UTF8Encoding($false)))
    }

    # 5. Companion plugins: the listed skill folders of each pinned upstream commit, with their license.
    $companionRows = Add-CompanionPlugins -Plugin $plugin -DownloadFolder $downloadFolder

    # 6. Installer, readme, and versions next to the plugin folder.
    Copy-Item (Join-Path $PSScriptRoot 'offline\Install.ps1') $staging
    Copy-Item (Join-Path $PSScriptRoot 'offline\README.md') $staging
    $versions = @(
        '# Versions',
        '',
        '| Part | Version | Source |',
        '|------|---------|--------|',
        "| sforge plugin | $version | commit $commit |",
        "| sforge CLI | $cliVersion | SHA256 $actual$(if (-not $verified) { ' (not verified against the manifest)' }) |",
        "| glab (GitLab CLI, MIT license: sforge\tools\glab-LICENSE.txt) | $glabVersion | SHA256 $glabHash; $glabCheck |",
        "| sforge app (app\$(Split-Path -Leaf $appZip)) | $($appInfo.version) | SHA256 $appActual$(if (-not $appVerified) { ' (not verified against the manifest)' }) |"
    ) + $companionRows
    Set-Content -Path (Join-Path $staging 'VERSIONS.md') -Value $versions -Encoding UTF8

    # 7. The zip and its checksum.
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    $zip = Join-Path $OutDir "$name.zip"
    if (Test-Path $zip) { Remove-Item $zip }
    # Explicit entry names with '/' (ZIP APPNOTE 4.4.17): Compress-Archive under Windows PowerShell 5.1 writes '\'.
    # One entry per file, in ordinal order of the name; folders are implied by the file paths.
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $root = (Get-Item -LiteralPath $staging).FullName.TrimEnd('\') + '\'
    $entries = @{}
    foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -Force -File) {
        $entries[$file.FullName.Substring($root.Length).Replace('\', '/')] = $file.FullName
    }
    $entryNames = [string[]]$entries.Keys
    [Array]::Sort($entryNames, [StringComparer]::Ordinal)
    $stream = $null
    $zipArchive = $null
    try {
        $stream = [System.IO.File]::Open($zip, [System.IO.FileMode]::CreateNew)
        $zipArchive = New-Object System.IO.Compression.ZipArchive($stream, [System.IO.Compression.ZipArchiveMode]::Create)
        foreach ($entryName in $entryNames) {
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zipArchive, $entries[$entryName], $entryName,
                [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } catch {
        if ($zipArchive) { $zipArchive.Dispose(); $zipArchive = $null }
        if ($stream) { $stream.Dispose(); $stream = $null }
        Remove-Item -LiteralPath $zip -Force -ErrorAction SilentlyContinue
        throw
    } finally {
        if ($zipArchive) { $zipArchive.Dispose() }
        if ($stream) { $stream.Dispose() }
    }
    $zipHash = (Get-FileHash -Algorithm SHA256 -Path $zip).Hash
    Set-Content -Path "$zip.sha256" -Value "$zipHash  $name.zip" -Encoding ASCII

    Write-Output "Built $zip"
    # The line sforge release package reads to find and hash the package.
    Write-Output "Package: $zip"
    Write-Output "Plugin $version ($commit), CLI $cliVersion$(if (-not $verified) { ' [unverified CLI]' }), $glabVersion$(if (-not $glabVerified) { ' [unverified glab]' }), app $($appInfo.version)$(if (-not $appVerified) { ' [unverified app]' })"
}
finally {
    Remove-Item -Recurse -Force $staging -ErrorAction SilentlyContinue
    Remove-Item -Recurse -Force $downloadFolder -ErrorAction SilentlyContinue
}

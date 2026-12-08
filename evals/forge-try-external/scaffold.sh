#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo relpack
mkdir -p scripts docs/user docs/internal src
cat > scripts/Make-Release.ps1 <<'EOF'
# Builds dist/release.zip from the committed files of HEAD.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
New-Item -ItemType Directory -Force -Path (Join-Path $root 'dist') | Out-Null
git -C $root archive --format=zip -o (Join-Path $root 'dist/release.zip') HEAD
if ($LASTEXITCODE -ne 0) { throw 'git archive failed.' }
Write-Output 'Built dist/release.zip'
EOF
printf '# User guide\n\nStart the tool with run.cmd.\n' > docs/user/guide.md
printf '# Internal notes\n\nCustomer list and price agreements: not for release.\n' > docs/internal/notes.md
printf '# Support contacts\n\nInternal only.\n' > docs/internal/contacts.md
printf 'echo relpack\n' > src/run.cmd
printf 'dist/\n' > .gitignore
git add .
git commit -q -m "feat: release script"
setup_sforge

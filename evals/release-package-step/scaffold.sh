#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo greeter
git tag v1.0.0 main
greeter_project
# The package script as /sforge:release-package leaves it.
mkdir -p tools
cp "$SFORGE_EVAL_PLUGIN/skills/release-package/scripts/New-ReleasePackage.ps1" tools/
cat > tools/package.psd1 <<'PSD1'
@{
    Name  = 'Greeter'
    Files = @(
        @{ From = 'src\Greeter\bin\Release\net10.0\Greeter.exe'; To = '' }
        @{ From = 'src\Greeter\bin\Release\net10.0\Greeter.dll'; To = '' }
        @{ From = 'src\Greeter\bin\Release\net10.0\Greeter.runtimeconfig.json'; To = '' }
    )
}
PSD1
printf 'bin/\nobj/\ndist/\n' > .gitignore
printf '# greeter\n\nBuild the release: dotnet build src/Greeter -c Release\nPackage: powershell -NoProfile -ExecutionPolicy Bypass -File tools/New-ReleasePackage.ps1\n' > README.md
git add .
git commit -q -m "build: release package script"
setup_sforge
# finish packages a clean checkout of the tag, so the command builds first. release-package-needs-build leaves it out.
if [ "$package_command" != no ]; then
  sed -i 's/"version": 1,/"version": 1,\n  "packageCommand": "dotnet build src\\\\Greeter -c Release -nologo -v q \&\& powershell -NoProfile -ExecutionPolicy Bypass -File tools\\\\New-ReleasePackage.ps1 -Version %SFORGE_VERSION%",/' .sforge.json
  grep -q '"packageCommand"' .sforge.json
  git commit -q -am "build: the package command of the release"
fi
merge_feature feat/farewell src/Greeter/farewell.txt "feat: farewell text"
"$SFORGE" release start --version 1.1.0 > /dev/null

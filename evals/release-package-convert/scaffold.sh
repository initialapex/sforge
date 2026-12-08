#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo greeter
greeter_project
# Two shipped platforms: the solution builds Release for x86 and x64 besides Any CPU.
sed -i 's#<OutputType>Exe</OutputType>#<OutputType>Exe</OutputType>\n    <Platforms>AnyCPU;x86;x64</Platforms>#' src/Greeter/Greeter.csproj
cat > Greeter.sln <<'SLN'
Microsoft Visual Studio Solution File, Format Version 12.00
# Visual Studio Version 17
VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1
Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "Greeter", "src\Greeter\Greeter.csproj", "{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}"
EndProject
Global
	GlobalSection(SolutionConfigurationPlatforms) = preSolution
		Debug|Any CPU = Debug|Any CPU
		Release|Any CPU = Release|Any CPU
		Release|x86 = Release|x86
		Release|x64 = Release|x64
	EndGlobalSection
	GlobalSection(ProjectConfigurationPlatforms) = postSolution
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Release|Any CPU.Build.0 = Release|Any CPU
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Release|x86.ActiveCfg = Release|x86
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Release|x86.Build.0 = Release|x86
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Release|x64.ActiveCfg = Release|x64
		{5B7C3E1A-2D4F-4A6B-9C8D-1E2F3A4B5C6D}.Release|x64.Build.0 = Release|x64
	EndGlobalSection
EndGlobal
SLN
printf '# greeter\n\nRelease: build Release x86 and x64, then zip Greeter.exe and Greeter.dll of each by hand.\n' > README.md
git add .
git commit -q -m "build: x86 and x64 release builds"
setup_sforge

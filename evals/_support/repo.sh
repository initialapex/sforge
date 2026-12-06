#!/bin/sh
# Shared scaffold helpers for the eval cases (sourced, not a case: this folder has no case.yaml).
# The runner starts each scaffold in a new, empty work folder with SFORGE_EVAL_PLUGIN set to the plugin
# under test and SFORGE_LESSONS_DIR set to the run's own lessons store.
set -e

SFORGE="$SFORGE_EVAL_PLUGIN/tools/sforge.exe"

# A git repository on develop with one commit on main.
new_repo() {
  git init -q -b main
  git config user.name "Eval"
  git config user.email "eval@example.invalid"
  git config commit.gpgsign false
  git config core.autocrlf false
  printf '# %s\n' "$1" > README.md
  git add .
  git commit -q -m "initial"
  git branch develop
  git checkout -q develop
}

# sforge set up the way a merged setup task leaves it: .sforge.json on develop, hooks installed, no workshop.
setup_sforge() {
  "$SFORGE" setup --repo "$(pwd -W)" > /dev/null
  worktree=$(git worktree list --porcelain | sed -n 's/^worktree //p' | sed -n 2p)
  git merge -q --ff-only chore/sforge-setup
  git worktree remove --force "$worktree"
  git branch -q -D chore/sforge-setup
}

# A small C# library with tests (not built by the scaffold).
calc_project() {
  mkdir -p src/Calc tests/Calc.Tests
  cat > src/Calc/Calc.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
EOF
  cat > src/Calc/Calculator.cs <<'EOF'
namespace Calc;

public static class Calculator
{
    public static int Add(int a, int b) => a + b;

    public static int Subtract(int a, int b) => a - b;
}
EOF
  cat > tests/Calc.Tests/Calc.Tests.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Calc\Calc.csproj" />
  </ItemGroup>
</Project>
EOF
  cat > tests/Calc.Tests/CalculatorTests.cs <<'EOF'
using Calc;
using Xunit;

public class CalculatorTests
{
    [Fact]
    public void Add_ReturnsTheSum() => Assert.Equal(5, Calculator.Add(2, 3));

    [Fact]
    public void Subtract_ReturnsTheDifference() => Assert.Equal(-1, Calculator.Subtract(2, 3));
}
EOF
  printf 'bin/\nobj/\n' > .gitignore
  git add .
  git commit -q -m "feat: calculator with add and subtract"
}

# A console app that greets: "Hi, <name>!".
greeter_project() {
  mkdir -p src/Greeter
  cat > src/Greeter/Greeter.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
EOF
  cat > src/Greeter/Program.cs <<'EOF'
// Greets the name given as the first argument, or the world.
var name = args.Length > 0 ? args[0] : "world";
Console.WriteLine($"Hi, {name}!");
EOF
  printf 'bin/\nobj/\n' > .gitignore
  git add .
  git commit -q -m "feat: greeter console app"
}

# A merged feature branch on develop: merge_feature <branch> <file> <subject>.
merge_feature() {
  git checkout -q -b "$1"
  mkdir -p "$(dirname "$2")"
  printf '%s\n' "$3" > "$2"
  git add "$2"
  git commit -q -m "$3"
  git checkout -q develop
  git merge -q --no-ff "$1" -m "Merge pull request from $1"
  git branch -q -d "$1"
}

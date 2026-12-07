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

# A WPF oven app (net10.0-windows) on MaterialDesignThemes <version> with a test project, not committed:
# oven_app <version>. A 4.x version gets the 4.x Defaults dictionary and brush names.
oven_app() {
  version="$1"
  case "$version" in
    4.*) defaults="MaterialDesignTheme.Defaults.xaml"; paper="MaterialDesignPaper"; body="MaterialDesignBody"; primary="PrimaryHueMidBrush"; primary_fg="PrimaryHueMidForegroundBrush" ;;
    *) defaults="MaterialDesign2.Defaults.xaml"; paper="MaterialDesign.Brush.Background"; body="MaterialDesign.Brush.Foreground"; primary="MaterialDesign.Brush.Primary"; primary_fg="MaterialDesign.Brush.Primary.Foreground" ;;
  esac
  mkdir -p src/Oven/Services src/Oven/ViewModels src/Oven/Views tests/Oven.Tests
  cat > src/Oven/Oven.csproj <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="MaterialDesignThemes" Version="$version" />
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.0" />
  </ItemGroup>
</Project>
EOF
  cat > src/Oven/App.xaml <<EOF
<Application x:Class="Oven.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <materialDesign:BundledTheme BaseTheme="Light" PrimaryColor="DeepOrange" SecondaryColor="Teal" />
                <ResourceDictionary Source="pack://application:,,,/MaterialDesignThemes.Wpf;component/Themes/$defaults" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
EOF
  cat > src/Oven/App.xaml.cs <<'EOF'
using System.Windows;
using Oven.Services;
using Oven.ViewModels;
using Oven.Views;

namespace Oven;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Composition root.
        var settings = new FileSettingsStore("oven-settings.txt");
        var main = new MainViewModel(new SettingsViewModel(settings));
        new MainWindow { DataContext = main }.Show();
    }
}
EOF
  cat > src/Oven/Services/ISettingsStore.cs <<'EOF'
namespace Oven.Services;

// Keeps named text values between runs.
public interface ISettingsStore
{
    string? Load(string key);

    void Save(string key, string value);
}

public sealed class FileSettingsStore(string path) : ISettingsStore
{
    public string? Load(string key) =>
        System.IO.File.Exists(path)
            ? System.IO.File.ReadAllLines(path).Select(l => l.Split('=', 2)).Where(p => p.Length == 2 && p[0] == key).Select(p => p[1]).LastOrDefault()
            : null;

    public void Save(string key, string value)
    {
        var lines = System.IO.File.Exists(path) ? System.IO.File.ReadAllLines(path).Where(l => !l.StartsWith(key + "=")).ToList() : [];
        lines.Add(key + "=" + value);
        System.IO.File.WriteAllLines(path, lines);
    }
}
EOF
  cat > src/Oven/ViewModels/MainViewModel.cs <<'EOF'
using CommunityToolkit.Mvvm.ComponentModel;

namespace Oven.ViewModels;

public partial class MainViewModel(SettingsViewModel settings) : ObservableObject
{
    public SettingsViewModel Settings { get; } = settings;

    [ObservableProperty]
    private int _temperature = 180;
}
EOF
  cat > src/Oven/ViewModels/SettingsViewModel.cs <<'EOF'
using CommunityToolkit.Mvvm.ComponentModel;
using Oven.Services;

namespace Oven.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsStore _store;

    public SettingsViewModel(ISettingsStore store)
    {
        _store = store;
        _soundOn = store.Load("sound") != "off";
    }

    [ObservableProperty]
    private bool _soundOn;

    partial void OnSoundOnChanged(bool value) => _store.Save("sound", value ? "on" : "off");
}
EOF
  cat > src/Oven/Views/MainWindow.xaml <<EOF
<Window x:Class="Oven.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes"
        xmlns:views="clr-namespace:Oven.Views"
        Title="Oven" Height="480" Width="720"
        Background="{DynamicResource $paper}"
        Foreground="{DynamicResource $body}">
    <DockPanel>
        <materialDesign:ColorZone DockPanel.Dock="Top" Mode="PrimaryMid" Padding="16">
            <TextBlock Style="{StaticResource MaterialDesignHeadline6TextBlock}" Text="Oven" />
        </materialDesign:ColorZone>
        <StackPanel Margin="24">
            <TextBlock Style="{StaticResource MaterialDesignHeadline5TextBlock}"
                       Text="{Binding Temperature, StringFormat='{}{0} °C'}"
                       AutomationProperties.AutomationId="TemperatureText" />
            <views:SettingsView DataContext="{Binding Settings}" Margin="0,24,0,0" />
        </StackPanel>
    </DockPanel>
</Window>
EOF
  cat > src/Oven/Views/MainWindow.xaml.cs <<'EOF'
using System.Windows;

namespace Oven.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();
}
EOF
  cat > src/Oven/Views/SettingsView.xaml <<EOF
<UserControl x:Class="Oven.Views.SettingsView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes">
    <materialDesign:Card Padding="16">
        <StackPanel>
            <TextBlock Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Text="Settings" Margin="0,0,0,8" />
            <CheckBox Content="Sound on" IsChecked="{Binding SoundOn}"
                      AutomationProperties.AutomationId="SoundCheckBox" />
        </StackPanel>
    </materialDesign:Card>
</UserControl>
EOF
  cat > src/Oven/Views/SettingsView.xaml.cs <<'EOF'
using System.Windows.Controls;

namespace Oven.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();
}
EOF
  cat > tests/Oven.Tests/Oven.Tests.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Oven\Oven.csproj" />
  </ItemGroup>
</Project>
EOF
  cat > tests/Oven.Tests/SettingsViewModelTests.cs <<'EOF'
using Oven.Services;
using Oven.ViewModels;
using Xunit;

namespace Oven.Tests;

public class SettingsViewModelTests
{
    private sealed class FakeStore : ISettingsStore
    {
        public Dictionary<string, string> Values { get; } = [];

        public string? Load(string key) => Values.TryGetValue(key, out var value) ? value : null;

        public void Save(string key, string value) => Values[key] = value;
    }

    [Fact]
    public void TurningSoundOff_SavesIt()
    {
        var store = new FakeStore();
        var viewModel = new SettingsViewModel(store);

        viewModel.SoundOn = false;

        Assert.Equal("off", store.Values["sound"]);
    }
}
EOF
  cat > Oven.slnx <<'EOF'
<Solution>
  <Project Path="src/Oven/Oven.csproj" />
  <Project Path="tests/Oven.Tests/Oven.Tests.csproj" />
</Solution>
EOF
  printf 'bin/\nobj/\n' > .gitignore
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

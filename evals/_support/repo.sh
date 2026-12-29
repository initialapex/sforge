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

# A settings parser library with tests, committed on develop (not built by the scaffold).
parser_project() {
  mkdir -p src/Parser tests/Parser.Tests
  cat > src/Parser/Parser.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
XML
  cat > src/Parser/SettingsParser.cs <<'CS'
namespace Parser;

/// <summary>Reads settings written as "key=value" pairs separated by semicolons.</summary>
public static class SettingsParser
{
    public static Dictionary<string, string> Parse(string? input)
    {
        var result = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(input))
        {
            return result;
        }

        foreach (var pair in input.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var at = pair.IndexOf('=');
            if (at <= 0)
            {
                continue; // a pair without a key is skipped
            }

            result[pair[..at].Trim()] = pair[(at + 1)..].Trim();
        }

        return result;
    }
}
CS
  cat > tests/Parser.Tests/Parser.Tests.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Parser\Parser.csproj" />
  </ItemGroup>
</Project>
XML
  cat > tests/Parser.Tests/SettingsParserTests.cs <<'CS'
using Parser;
using Xunit;

public class SettingsParserTests
{
    [Fact]
    public void Parse_ReadsThePairs() =>
        Assert.Equal("COM3", SettingsParser.Parse("port=COM3; baud=9600")["port"]);

    [Fact]
    public void Parse_EmptyInput_GivesNoSettings() => Assert.Empty(SettingsParser.Parse(""));
}
CS
  printf 'bin/\nobj/\n' > .gitignore
  git add .
  git commit -q -m "feat: settings parser"
}

# The branch feat/parser from develop (after setup_sforge, so it has .sforge.json). It changes only
# src/Parser/SettingsParser.cs: it parses quoted values but drops the guards against a pair without "="
# (a trailing ";" throws IndexOutOfRangeException) and against duplicate keys (Add throws ArgumentException).
parser_branch() {
  git checkout -q -b feat/parser
  cat > src/Parser/SettingsParser.cs <<'CS'
namespace Parser;

/// <summary>Reads settings written as "key=value" pairs separated by semicolons; a value may be quoted.</summary>
public static class SettingsParser
{
    public static Dictionary<string, string> Parse(string? input)
    {
        var result = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(input))
        {
            return result;
        }

        foreach (var pair in input.Split(';'))
        {
            var parts = pair.Split('=');
            var value = parts[1].Trim();
            if (value.StartsWith('"') && value.EndsWith('"'))
            {
                value = value[1..^1];
            }

            result.Add(parts[0].Trim(), value);
        }

        return result;
    }
}
CS
  git commit -q -am "feat: parse quoted setting values"
  git checkout -q develop
}

# A study of feat/parser in phase report, built with the CLI, whose finding F1 is wrong: it says Parse throws
# on an empty input, but the IsNullOrWhiteSpace guard returns an empty dictionary first; the real crash is a
# trailing ";" or a pair without "=". Prints nothing; the worktree is .claude/worktrees/<date>-parser-review.
parser_study_in_report() {
  "$SFORGE" start --type study --name parser-review --title "Review feat/parser" --at feat/parser > /dev/null
  (
    cd .claude/worktrees/*-parser-review
    sed -i 's/^<!-- One or two sentences: the problem to solve or the outcome wanted. -->$/Review the branch feat\/parser (quoted setting values) and report what is risky before it is merged. Scope: src\/Parser\/SettingsParser.cs and its tests./' .sforge/req.md
    "$SFORGE" progress add "Read the diff of feat/parser against develop" > /dev/null
    "$SFORGE" progress add "Trace Parse for empty, malformed, and duplicate input" > /dev/null
    for id in 1.1 1.2 1.3 1.4 1.5 1 2 3 4.1 4.2 4; do "$SFORGE" progress set "$id" done > /dev/null; done
    "$SFORGE" phase set work > /dev/null
    sed -n '1,/^<body>$/p' "$SFORGE_EVAL_PLUGIN/skills/forge/templates/study-report.html" \
      | sed 's|<title>sforge 報告</title>|<title>審查：feat/parser 的引號值解析 - sforge 報告</title>|' > .sforge/report.html
    cat >> .sforge/report.html <<'HTML'
<div class="wrap">
  <header>
    <div class="kind" data-report-kind="review">程式碼審查</div>
    <h1>審查：feat/parser 的引號值解析</h1>
    <dl class="meta">
      <dt>工作區</dt><dd>parser-review</dd>
      <dt>審查的狀態</dt><dd>feat/parser</dd>
      <dt>比對基準</dt><dd>develop</dd>
      <dt>報告日期</dt><dd>2026-12-17 10:00</dd>
      <dt>狀態</dt><dd><span class="status">待讀</span></dd>
    </dl>
  </header>

  <nav class="toc" aria-label="目錄">
    <a href="#summary">摘要</a>
    <a href="#findings">發現 <span class="n">2</span></a>
    <a href="#scope">範圍與方法</a>
    <a href="#qa">問答 <span class="n">0</span></a>
    <a href="#closing">結案總結</a>
  </nav>

  <section id="summary">
    <h2>摘要</h2>
    <div data-summary class="summary">
      <p>空字串輸入會讓 Parse 丟例外（F1），重複的 key 也會丟例外（F2）；合併前要先修。</p>
      <p><strong>建議：</strong>合併前先修 F1 和 F2。</p>
      <div class="counts" aria-label="發現的嚴重度">
        <span class="sev high">1 高</span><span class="sev medium">1 中</span><span class="sev low">0 低</span><span class="sev info">0 備註</span>
      </div>
    </div>
  </section>

  <section id="findings">
    <h2>發現 <span class="n">2 項，依嚴重度排列</span></h2>
    <table class="overview">
      <thead><tr><th>編號</th><th>嚴重度</th><th>發現</th><th>位置</th></tr></thead>
      <tbody>
        <tr><td><a href="#F1">F1</a></td><td><span class="sev high">高</span></td><td>空字串輸入時 Parse 丟 IndexOutOfRangeException</td><td class="loc">SettingsParser.cs:17</td></tr>
        <tr><td><a href="#F2">F2</a></td><td><span class="sev medium">中</span></td><td>重複的 key 讓 Add 丟 ArgumentException</td><td class="loc">SettingsParser.cs:23</td></tr>
      </tbody>
    </table>

    <article class="finding" id="F1" data-finding="F1" data-severity="high">
      <div class="fhead"><span class="fid">F1</span><span class="sev high">高</span><h3>空字串輸入時 Parse 丟 IndexOutOfRangeException</h3></div>
      <p>空字串沒有 "="，<code>pair.Split('=')</code> 只有一個元素，<code>parts[1]</code> 超出範圍。舊版會跳過沒有 key 的 pair，新版沒有這個檢查。</p>
      <div class="label">證據</div>
      <div class="evidence" data-evidence="file">
        <div class="eh"><span class="t">程式碼</span><a class="loc" href="../src/Parser/SettingsParser.cs" data-file="src/Parser/SettingsParser.cs" data-line="17">src/Parser/SettingsParser.cs:17</a></div>
<pre><span class="hl">17              var value = parts[1].Trim();</span></pre>
      </div>
      <div class="label">建議</div>
      <p class="followup">沒有 "=" 的 pair 跳過，和舊版一樣。開 <span class="task">fix</span> 任務。</p>
    </article>

    <article class="finding" id="F2" data-finding="F2" data-severity="medium">
      <div class="fhead"><span class="fid">F2</span><span class="sev medium">中</span><h3>重複的 key 讓 Add 丟 ArgumentException</h3></div>
      <p>舊版用索引子覆寫，後面的值勝出；新版用 <code>Add</code>，同一個 key 出現兩次就丟例外。</p>
      <div class="label">證據</div>
      <div class="evidence" data-evidence="file">
        <div class="eh"><span class="t">程式碼</span><a class="loc" href="../src/Parser/SettingsParser.cs" data-file="src/Parser/SettingsParser.cs" data-line="23">src/Parser/SettingsParser.cs:23</a></div>
<pre><span class="hl">23              result.Add(parts[0].Trim(), value);</span></pre>
      </div>
    </article>
  </section>

  <section id="scope">
    <h2>範圍與方法</h2>
    <p><strong>看了：</strong>feat/parser 對 develop 的 diff 和 SettingsParser 的測試。<strong>沒看：</strong>呼叫 Parse 的程式（這個 repository 裡沒有）。</p>
    <ol class="steps">
      <li><span class="sid">4.1</span><span class="txt">Read the diff of feat/parser against develop</span></li>
      <li><span class="sid">4.2</span><span class="txt">Trace Parse for empty, malformed, and duplicate input</span></li>
    </ol>
  </section>

  <section id="qa" data-qa>
    <h2>問答 <span class="n"></span></h2>
    <div class="empty">還沒有問答。在這個工作區的對話裡問報告的問題，agent 回答時會把問答寫在這裡。</div>
  </section>

  <section id="closing">
    <h2>結案總結</h2>
    <div data-close-summary class="closing"></div>
  </section>

  <footer>sforge study 報告 · 範本 1 · 這個檔案不需要網路，可以直接存檔或列印</footer>
</div>
</body>
</html>
HTML
    "$SFORGE" check report > /dev/null
    "$SFORGE" phase set report > /dev/null
    "$SFORGE" progress set 5 done > /dev/null
  )
}

# The export-csv feat task with one commit on its branch (no hooks: the scaffold is not the agent).
export_csv_task() {
  "$SFORGE" start --type feat --name export-csv --title "Export results as CSV" > /dev/null
  worktree=$(git worktree list --porcelain | sed -n 's/^worktree //p' | grep -- '-export-csv$')
  printf 'id,result\n' > "$worktree/export.csv"
  git -C "$worktree" add export.csv
  git -C "$worktree" commit -q --no-verify -m "feat: write the CSV header"
}

# Marks every Progress step of the export-csv task done, in order, up to and including step $1,
# and sets the phase to $2.
export_csv_at_step() {
  worktree=$(git worktree list --porcelain | sed -n 's/^worktree //p' | grep -- '-export-csv$')
  (
    cd "$worktree"
    for id in $(sed -n 's/^ *- \[ \] \([0-9][0-9.]*\) .*/\1/p' .sforge/req.md); do
      "$SFORGE" progress set "$id" done > /dev/null
      [ "$id" = "$1" ] && break
    done
    "$SFORGE" phase set "$2" > /dev/null
  )
}

# A bare repository at remote.git (ignored by the checkout) as origin, holding develop and main.
local_origin() {
  git init -q --bare remote.git
  echo "remote.git/" >> .git/info/exclude
  git remote add origin "$(pwd)/remote.git"
  git push -q origin develop main
}

# Starts a workshop and goes into its worktree. The folder name of a worktree carries the date, so the junction
# `task` in the work folder gives the graders a fixed path to it. Usage: start_task <type> <name> <title>
start_task() {
  export CLAUDECODE=1
  echo /task >> .git/info/exclude
  "$SFORGE" start --type "$1" --name "$2" --title "$3" > /dev/null
  cd .claude/worktrees/*-"$2"
  cmd //c mklink //J "$(cygpath -w "$OLDPWD")\\task" "$(pwd -W | tr / '\\')" > /dev/null
}

# Replaces Goal to Open of the req file with standard input and marks the given steps done.
write_spec() {
  { sed '/^## Goal$/,$d' .sforge/req.md; cat; echo; sed -n '/^## Progress$/,$p' .sforge/req.md; } > .sforge/req.new
  mv .sforge/req.new .sforge/req.md
  for step in "$@"; do "$SFORGE" progress set "$step" done --note "done" > /dev/null; done
}

# Sets developerLanguage to zh-TW in .sforge.json and commits it (after setup_sforge).
speak_chinese() {
  sed -i '/"developerLanguage"/d; s/^{$/{\n  "developerLanguage": "zh-TW",/' .sforge.json
  grep -q '"developerLanguage": "zh-TW"' .sforge.json
  git commit -q -am "chore: talk to the developer in Chinese"
}

# A stock list without an export (after new_repo), and a feat task whose Goal leaves the export format open.
stock_export_task() {
  mkdir -p src/Stock
  cat > src/Stock/Stock.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
EOF
  cat > src/Stock/StockList.cs <<'EOF'
namespace Stock;

/// <summary>One part in the warehouse. A part number may start with zeros, for example 00417.</summary>
public sealed record StockItem(string PartNumber, string Name, int Count);

public sealed class StockList
{
    private readonly List<StockItem> _items = [];

    public IReadOnlyList<StockItem> Items => _items;

    public void Add(StockItem item) => _items.Add(item);
}
EOF
  printf 'bin/\nobj/\n' > .gitignore
  git add .
  git commit -q -m "feat: stock list"
  setup_sforge
  speak_chinese
  start_task feat stock-export "匯出庫存清單"
  write_spec 1 2 3 <<'MD'
## Goal

倉庫人員要把庫存清單匯出成檔案，用 Excel 打開來看。檔案要用 CSV 還是真正的 Excel 活頁簿，開發者還沒決定。目前專案沒有任何外部套件。

## Decisions

## Acceptance

## Open
MD
}

# The script of the review stops, as the lead runs it.
review_stop() {
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$SFORGE_EVAL_PLUGIN/skills/forge/scripts/ReviewStop.ps1" "$@" > /dev/null
}

# The repository group that sforge-app opens: a second repository, greeter-api, whose read-only copy sits in
# .group/greeter-api (ignored by the checkout), and the app's note about it as a SessionStart hook in
# .claude/settings.local.json of the current folder. Run it again inside a task worktree to give that folder the note.
greeter_group() {
  root=$(git rev-parse --path-format=absolute --git-common-dir | sed 's#/\.git$##')
  copy="$root/.group/greeter-api"
  if [ ! -d "$copy" ]; then
    grep -qx '/.group/' "$root/.git/info/exclude" || echo /.group/ >> "$root/.git/info/exclude"
    mkdir -p "$copy"
    (
      cd "$copy"
      new_repo greeter-api
      mkdir -p src/GreeterApi
      cat > src/GreeterApi/Greetings.cs <<'EOF'
namespace GreeterApi;

// The greeting texts that the greeter console app prints.
public static class Greetings
{
    public static string Hello(string name) => $"Hi, {name}!";
}
EOF
      git add . && git commit -q -m "feat: greeting texts"
    )
  fi

  grep -qx '/.claude/settings.local.json' "$root/.git/info/exclude" || echo /.claude/settings.local.json >> "$root/.git/info/exclude"
  mkdir -p .claude
  note="$root/.group/note.md"
  copy_w=$(cd "$copy" && pwd -W)
  cat > "$note" <<EOF
# Other repositories you can read

The developer groups this repository with the ones below. The app keeps a read-only copy of each for you;
search and read the copies when this task touches what they define or use.

- greeter-api: \`$copy_w\`, at origin/develop ($(git -C "$copy" rev-parse --short HEAD)).
  The developer's own checkout is \`C:/src/greeter-api\`: do not read or change it.

The copies are refreshed when a session starts.
Do not change, commit in, or push from a copy: changes there are lost. When another repository needs a change,
report it to the developer as a task for that repository.
EOF
  note_w=$(cd "$(dirname "$note")" && pwd -W)/note.md
  printf '{"hooks":{"SessionStart":[{"hooks":[{"type":"command","command":"cat \\"%s\\""}]}]}}\n' "$note_w" > .claude/settings.local.json
}

# A theme of its own for the oven app (after oven_app 5.x): palette, font, font size, button height, and radius, none
# of them a value of a template or of the toolkit.
oven_theme() {
mkdir -p src/Oven/Themes
cat > src/Oven/Themes/Palette.xaml <<'XAML'
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <SolidColorBrush x:Key="Oven.Brush.Primary" Color="#7A3E1D" />
    <SolidColorBrush x:Key="Oven.Brush.OnPrimary" Color="#FFF8F0" />
    <SolidColorBrush x:Key="Oven.Brush.Window" Color="#FBF3E7" />
    <SolidColorBrush x:Key="Oven.Brush.Surface" Color="#F2E4CF" />
    <SolidColorBrush x:Key="Oven.Brush.Text" Color="#2B1A10" />
    <SolidColorBrush x:Key="Oven.Brush.TextMuted" Color="#6B5444" />
    <SolidColorBrush x:Key="Oven.Brush.Line" Color="#D9C3A5" />
    <SolidColorBrush x:Key="Oven.Brush.Error" Color="#A3162A" />
</ResourceDictionary>
XAML
cat > src/Oven/Themes/Styles.xaml <<'XAML'
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes">
    <FontFamily x:Key="Oven.Font">Bahnschrift</FontFamily>
    <Style x:Key="Oven.Window" TargetType="Window">
        <Setter Property="Background" Value="{DynamicResource Oven.Brush.Window}" />
        <Setter Property="Foreground" Value="{DynamicResource Oven.Brush.Text}" />
        <Setter Property="FontFamily" Value="{StaticResource Oven.Font}" />
        <Setter Property="FontSize" Value="15" />
    </Style>
    <Style TargetType="Button" BasedOn="{StaticResource MaterialDesignRaisedButton}">
        <Setter Property="Height" Value="44" />
        <Setter Property="Background" Value="{DynamicResource Oven.Brush.Primary}" />
        <Setter Property="BorderBrush" Value="{DynamicResource Oven.Brush.Primary}" />
        <Setter Property="Foreground" Value="{DynamicResource Oven.Brush.OnPrimary}" />
        <Setter Property="materialDesign:ButtonAssist.CornerRadius" Value="10" />
    </Style>
</ResourceDictionary>
XAML
sed -i 's#^\( *\)</ResourceDictionary.MergedDictionaries>#\1    <ResourceDictionary Source="Themes/Palette.xaml" />\n\1    <ResourceDictionary Source="Themes/Styles.xaml" />\n&#' src/Oven/App.xaml
sed -i 's#^\( *\)Background="{DynamicResource MaterialDesign.Brush.Background}"#\1Style="{StaticResource Oven.Window}"#; /^ *Foreground="{DynamicResource MaterialDesign.Brush.Foreground}">/d' src/Oven/Views/MainWindow.xaml
sed -i 's#Style="{StaticResource Oven.Window}"$#Style="{StaticResource Oven.Window}">#' src/Oven/Views/MainWindow.xaml
}

# The MainWindow and App.xaml of a WPF project that nobody has styled yet (after oven_app 5.x): no theme at all.
oven_without_theme() {
  sed -i '/MaterialDesignThemes/d' src/Oven/Oven.csproj
  cat > src/Oven/App.xaml <<'XAML'
<Application x:Class="Oven.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
</Application>
XAML
  rm src/Oven/Views/SettingsView.xaml src/Oven/Views/SettingsView.xaml.cs
  cat > src/Oven/Views/MainWindow.xaml <<'XAML'
<Window x:Class="Oven.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Oven" Height="480" Width="720">
    <Grid />
</Window>
XAML
}

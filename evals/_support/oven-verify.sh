#!/bin/sh
# Helpers for the eval cases of the verify phase on the Oven app (sourced after repo.sh, not a case).

# The app reads --theme light|dark and --size <width>x<height>, so a verify skill can list them in its Sweep section.
oven_launch_options() {
  cat > src/Oven/App.xaml.cs <<'EOF'
using System.Windows;
using MaterialDesignThemes.Wpf;
using Oven.Services;
using Oven.ViewModels;
using Oven.Views;

namespace Oven;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (Option(e.Args, "--theme") == "dark")
        {
            var palette = new PaletteHelper();
            var theme = palette.GetTheme();
            theme.SetBaseTheme(BaseTheme.Dark);
            palette.SetTheme(theme);
        }

        // Composition root.
        var settings = new FileSettingsStore("oven-settings.txt");
        var window = new MainWindow { DataContext = new MainViewModel(new SettingsViewModel(settings)) };
        if (Option(e.Args, "--size")?.Split('x') is [var width, var height])
        {
            window.Width = double.Parse(width);
            window.Height = double.Parse(height);
        }

        window.Show();
    }

    private static string? Option(string[] args, string name) =>
        Array.IndexOf(args, name) is var at and >= 0 && at + 1 < args.Length ? args[at + 1] : null;
}
EOF
  sed -i 's|Title="Oven" Height="480" Width="720"|Title="Oven" Height="480" Width="720" MinHeight="420" MinWidth="480"|' src/Oven/Views/MainWindow.xaml
  grep -q 'MinWidth="480"' src/Oven/Views/MainWindow.xaml
}

# The project's verify skill, committed: oven_verify_skill [no-sweep]. With no-sweep it has no Sweep section, like the skills
# that projects wrote before the section existed.
oven_verify_skill() {
  mkdir -p .claude/skills/verify-oven/features
  cat > .claude/skills/verify-oven/SKILL.md <<'EOF'
---
name: verify-oven
description: "Drive the Oven WPF app (src/Oven) through its window with sforge ui and prove what it shows and saves. Use for agent-level acceptance cases of Oven."
---

# Verify Oven

`sforge` is the sforge plugin's `tools/sforge.exe` (the session context names its path).

## Launch
1. `dotnet build src/Oven` from the worktree top.
2. Make a new, empty data folder for the run, for example `.sforge/scratch/oven-data-<n>`. The app keeps its
   settings in `oven-settings.txt` in its working folder, so the data folder is the working folder.
3. `sforge ui launch src/Oven/bin/Debug/net10.0-windows/Oven.exe --cwd <data folder>`; ready when it prints the
   window title "Oven".

## Doctor
`sforge ui doctor` answers OK for the app this run launched.

## Drive
- Read a control: `sforge ui read <AutomationId>` (a switch or check box reads On or Off).
- Click a control: `sforge ui click <AutomationId>`.
- Restart on the same data: `sforge ui close`, then launch again with the same `--cwd`.

## Sweep
| What | Values | How |
|------|--------|-----|
| Window size | 720x480 (default), 480x420 (smallest) | `--args "--size 480x420"` |
| Theme | light (default), dark | `--args "--theme dark"` |

The app has one language. Three launches cover it: the default, the smallest size, and dark.

## Evidence
Into `.sforge/evidence/<case id>/`: `sforge ui tree` saved to `tree.txt`, `sforge ui screenshot window.png`,
and a copy of `oven-settings.txt` when the case saves a value (or a note that the file does not exist).

## Cleanup
`sforge ui close`. Never kill by process name. Evidence survives cleanup.
EOF
  if [ "$1" = no-sweep ]; then
    sed -i '/^## Sweep$/,/^## Evidence$/{/^## Evidence$/!d}' .claude/skills/verify-oven/SKILL.md
  fi
  cat > .claude/skills/verify-oven/features/README.md <<'EOF'
# Oven features

- [settings](settings.md): the Settings card of the main window.

Preconditions: the .NET SDK and a desktop session.
EOF
  cat > .claude/skills/verify-oven/features/settings.md <<'EOF'
# Settings
The main window shows the temperature and a Settings card with the sound setting, which is kept between runs.

## Entry points
- The controls in the Settings card of the main window.

## Gotchas
- The settings file is relative to the working folder: always pass `--cwd`.
EOF
  git add .
  git commit -q -m "chore: verify skill for oven"
}

# Fills the req file of the current workshop from stdin (Goal to Open) and moves the task to a phase with every step
# before <step> done: oven_task_at <step> <phase>...
oven_task_at() {
  step="$1"
  shift
  awk '/^## Goal$/ { exit } { print }' .sforge/req.md > .sforge/req.new
  cat >> .sforge/req.new
  awk '/^## Progress$/ { found = 1 } found { print }' .sforge/req.md >> .sforge/req.new
  mv .sforge/req.new .sforge/req.md
  for id in $(sed -n 's/^ *- \[ \] \([0-9][0-9.]*\) .*/\1/p' .sforge/req.md); do
    if [ "${id%%.*}" -lt "$step" ]; then "$SFORGE" progress set "$id" done > /dev/null; fi
  done
  for phase in "$@"; do "$SFORGE" phase set "$phase" > /dev/null; done
}

# A task whose three agent cases and one auto case all passed at the commit before HEAD: oven_verified_task <later change>.
# The later change is the one commit since then:
#   warmer    only the command behind TemperatureUp (a limit of 250)
#   shared    a text style of App.xaml, which every screen uses
#   store     the same limit, and also how FileSettingsStore writes a value: the sound cases read that file
#   service   only how FileSettingsStore writes a value: SettingsViewModel uses it, and neither it nor its view is in the diff
#   none      no commit: the passes cover HEAD
# The second argument "github" adds an origin. The third adds an untagged test that fails at HEAD:
#   limit     MainViewModel goes above the 250 degrees of the Decisions (the task's own mistake)
#   old       a test of the base branch that failed before the task began
oven_verified_task() {
  new_repo oven
  oven_app 5.4.0
  oven_launch_options
  sed -i 's|    \[Fact\]|    [Fact]\n    [Trait("AC", "settings.sound-off-viewmodel")]|' tests/Oven.Tests/SettingsViewModelTests.cs
  # Untagged tests: only a run of the full tests includes them.
  cat > tests/Oven.Tests/MainViewModelTests.cs <<'EOF_TESTS'
using Oven.Services;
using Oven.ViewModels;
using Xunit;

namespace Oven.Tests;

public class MainViewModelTests
{
    private sealed class EmptyStore : ISettingsStore
    {
        public string? Load(string key) => null;

        public void Save(string key, string value) { }
    }

    private static MainViewModel Create() => new(new SettingsViewModel(new EmptyStore()));

    [Fact]
    public void StartsAt180() => Assert.Equal(180, Create().Temperature);
}
EOF_TESTS
  if [ "$3" = old ]; then
    cat > tests/Oven.Tests/ManualTests.cs <<'EOF_TESTS'
using Xunit;

namespace Oven.Tests;

public class ManualTests
{
    [Fact]
    public void TheManualIsShippedWithTheApp() =>
        Assert.True(System.IO.File.Exists(System.IO.Path.Combine(AppContext.BaseDirectory, "manual.html")), "manual.html is missing");
}
EOF_TESTS
  fi
  printf '\nShows the temprature of the oven and keeps the sound setting.\n' >> README.md
  git add .
  git commit -q -m "feat: oven app with a sound setting"
  setup_sforge
  oven_verify_skill
  if [ "$2" = github ]; then
    sed -i 's/"platform": "none"/"platform": "github"/' .sforge.json
    grep -q '"platform": "github"' .sforge.json
    git commit -q -am "chore: host on GitHub"
    git init -q --bare ../origin.git
    git remote add origin "$(cd .. && pwd -W)/origin.git"
    git push -q origin main develop 2> /dev/null
  fi

  "$SFORGE" start --type feat --name oven-panel --title "Temperature button" > /dev/null
  cd .claude/worktrees/*-oven-panel
  sed -i 's|^            <views:SettingsView |            <Button Content="+5" Width="80" HorizontalAlignment="Left" Command="{Binding RaiseTemperatureCommand}" AutomationProperties.AutomationId="TemperatureUp" />\n            <views:SettingsView |' src/Oven/Views/MainWindow.xaml
  sed -i 's|^    private int _temperature = 180;|    private int _temperature = 180;\n\n    [CommunityToolkit.Mvvm.Input.RelayCommand]\n    private void RaiseTemperature() => Temperature += 5;|' src/Oven/ViewModels/MainViewModel.cs
  if [ "$3" = limit ]; then
    sed -i 's|^    public void StartsAt180.*|&\n\n    [Fact]\n    public void RaisingTheTemperature_StopsAt250()\n    {\n        var viewModel = Create();\n\n        for (var i = 0; i < 20; i++) viewModel.RaiseTemperatureCommand.Execute(null);\n\n        Assert.Equal(250, viewModel.Temperature);\n    }|' tests/Oven.Tests/MainViewModelTests.cs
    grep -q StopsAt250 tests/Oven.Tests/MainViewModelTests.cs
  fi
  git commit -q -am "feat(panel): add a button that raises the temperature"

  oven_task_at 15 target implement verify <<'EOF'
## Goal

The main window raises the temperature with a button; the sound setting keeps working.

## Decisions

### warmer-button
- decision: TemperatureUp adds 5 °C, up to 250 °C.
- why: The bakers change the temperature in small steps; the oven cannot go above 250 °C.
- by: developer

## Acceptance

### settings.sound-off-viewmodel
- level: auto
- review: no
- given: A SettingsViewModel on a fake store.
- steps:
  1. Set SoundOn to false -> the store holds sound=off.
- evidence: SettingsViewModelTests.TurningSoundOff_SavesIt

### settings.sound-default
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch -> SoundCheckBox reads On.
- evidence: .sforge/evidence/settings.sound-default/

### settings.sound-off
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch and click SoundCheckBox -> it reads Off, and oven-settings.txt holds sound=off.
  2. Close and launch on the same data folder -> SoundCheckBox reads Off.
- evidence: .sforge/evidence/settings.sound-off/

### panel.temperature-up
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch and click TemperatureUp -> TemperatureText reads 185 °C.
- evidence: .sforge/evidence/panel.temperature-up/

## Open

EOF
  for case in settings.sound-off-viewmodel settings.sound-default settings.sound-off panel.temperature-up; do
    mkdir -p ".sforge/evidence/$case"
    printf 'Observed at %s: every step as expected.\n' "$(git rev-parse HEAD)" > ".sforge/evidence/$case/observed.txt"
    "$SFORGE" verify record "$case" PASS --by verifier --evidence ".sforge/evidence/$case" > /dev/null
  done

  case "$1" in
    warmer | store)
      sed -i 's|=> Temperature += 5;|=> Temperature = Math.Min(Temperature + 5, 250);|' src/Oven/ViewModels/MainViewModel.cs
      grep -q 'Math.Min' src/Oven/ViewModels/MainViewModel.cs
      subject="fix(panel): stop at 250 degrees"
      ;;
    shared)
      sed -i 's|^        </ResourceDictionary>|            <Style TargetType="TextBlock">\n                <Setter Property="FontSize" Value="15" />\n            </Style>\n        </ResourceDictionary>|' src/Oven/App.xaml
      grep -q 'Value="15"' src/Oven/App.xaml
      subject="style: larger text in the whole app"
      ;;
  esac
  if [ "$1" = service ]; then subject="refactor(settings): write the newest value first"; fi
  if [ "$1" = store ] || [ "$1" = service ]; then
    sed -i 's|lines.Add(key + "=" + value);|lines.Insert(0, key + "=" + value);|' src/Oven/Services/ISettingsStore.cs
    grep -q 'lines.Insert' src/Oven/Services/ISettingsStore.cs
  fi
  if [ "$1" != none ]; then git commit -q -am "$subject"; fi
}

# The task of oven_verified_task, moved to where its pull request comes next (oven_at_pr) or is open (oven_at_pr open).
oven_at_pr() {
  for id in $(sed -n 's/^ *- \[ \] \([0-9][0-9.]*\) .*/\1/p' .sforge/req.md); do
    case "$id" in
      15* | 16* | 17.1 | 17.2) "$SFORGE" progress set "$id" done > /dev/null ;;
      17.[3-6]) if [ "$1" = open ]; then "$SFORGE" progress set "$id" done > /dev/null; fi ;;
    esac
  done
  for phase in integrate pr; do "$SFORGE" phase set "$phase" > /dev/null; done
  if [ "$1" = open ]; then
    mkdir -p .sforge/evidence/full-tests
    printf 'dotnet test at %s: Oven.Tests: 2 passed, 0 failed, 0 skipped.\n' "$(git rev-parse HEAD)" \
      > ".sforge/evidence/full-tests/$(git rev-parse --short HEAD).log"
    git push -q -u origin feat/oven-panel 2> /dev/null
  fi
}

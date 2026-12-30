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

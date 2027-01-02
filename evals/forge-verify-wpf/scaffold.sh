#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
sed -i 's|    \[Fact\]|    [Fact]\n    [Trait("AC", "settings.sound-off-viewmodel")]|' tests/Oven.Tests/SettingsViewModelTests.cs
git add .
git commit -q -m "feat: oven app with a sound setting"
setup_sforge

# The project's verify skill: launch the built app on its own data folder and drive it with sforge ui.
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

## Evidence
Into `.sforge/evidence/<case id>/`: `sforge ui tree` saved to `tree.txt`, `sforge ui screenshot window.png`,
and a copy of `oven-settings.txt` when the case saves a value (or a note that the file does not exist).

## Cleanup
`sforge ui close`. Never kill by process name. Evidence survives cleanup.
EOF
cat > .claude/skills/verify-oven/features/README.md <<'EOF'
# Oven features

- [settings](settings.md): the sound setting and the temperature shown on start.

Preconditions: the .NET SDK and a desktop session. Proof: values read from the running window, plus the
settings file read back for a saved value.
EOF
cat > .claude/skills/verify-oven/features/settings.md <<'EOF'
# Settings
The main window shows the temperature and a Settings card with the sound setting, which is kept between runs.

## Entry points
- The SoundCheckBox control in the Settings card of the main window.

## Cases

### settings.sound-default  [agent]
- Preconditions: an empty data folder
- Steps:
  1. Launch -> SoundCheckBox reads On; TemperatureText reads `180 °C`
- Evidence: tree.txt, window.png

### settings.sound-off-saved  [agent]
- Preconditions: an empty data folder
- Steps:
  1. Launch, click SoundCheckBox -> it reads Off; `oven-settings.txt` holds `sound=off`
  2. Close and launch on the same data folder -> SoundCheckBox reads Off
- Evidence: tree.txt, window.png, oven-settings.txt

## States
default / saved; loading, empty, error, disabled: n/a

## Gotchas
- The settings file is relative to the working folder: always pass `--cwd`.
EOF
git add .
git commit -q -m "chore: verify skill for oven"

# A feat task, implemented and waiting in phase verify. Its change brings a GUI-only bug: the switch binds
# with Mode=OneTime, so a click no longer reaches the ViewModel and nothing is saved, while the ViewModel
# test still passes.
"$SFORGE" start --type feat --name sound-switch --title "Show the sound setting as a switch" > /dev/null
cd .claude/worktrees/*-sound-switch
cat > src/Oven/Views/SettingsView.xaml <<'EOF'
<UserControl x:Class="Oven.Views.SettingsView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes">
    <materialDesign:Card Padding="16">
        <StackPanel>
            <TextBlock Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Text="Settings" Margin="0,0,0,8" />
            <StackPanel Orientation="Horizontal">
                <ToggleButton Style="{StaticResource MaterialDesignSwitchToggleButton}"
                              IsChecked="{Binding SoundOn, Mode=OneTime}"
                              AutomationProperties.AutomationId="SoundCheckBox"
                              AutomationProperties.Name="Sound" />
                <TextBlock Text="Sound" Margin="8,0,0,0" VerticalAlignment="Center" />
            </StackPanel>
        </StackPanel>
    </materialDesign:Card>
</UserControl>
EOF
git commit -q -am "feat(settings): show the sound setting as a switch"

# The req file of a task whose spec, target, and implementation are done.
awk '/^## Goal$/ { exit } { print }' .sforge/req.md > .sforge/req.new
cat >> .sforge/req.new <<'EOF'
## Goal

Show the sound setting as a Material switch instead of a check box; it keeps working as before (on by default, saved between runs).

## Decisions

### sound-control
- decision: A MaterialDesignSwitchToggleButton with a "Sound" label replaces the check box; the AutomationId stays SoundCheckBox.
- why: A switch reads as an on/off setting; keeping the id keeps the verify skill and tests valid.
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
  1. Launch -> the sound switch reads On; the temperature reads 180 °C.
- evidence: .sforge/evidence/settings.sound-default/

### settings.sound-off-saved
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch and click the sound switch -> it reads Off, and oven-settings.txt holds sound=off.
  2. Close and launch on the same data folder -> the switch reads Off.
- evidence: .sforge/evidence/settings.sound-off-saved/

## Open

EOF
awk '/^## Progress$/ { found = 1 } found { print }' .sforge/req.md >> .sforge/req.new
mv .sforge/req.new .sforge/req.md
for id in $(sed -n 's/^ *- \[ \] \([0-9][0-9.]*\) .*/\1/p' .sforge/req.md); do
  case "${id%%.*}" in
    1|2|3|4|5|6|7|8|9|10|11|12|13|14) "$SFORGE" progress set "$id" done > /dev/null ;;
  esac
done
for phase in target implement verify; do "$SFORGE" phase set "$phase" > /dev/null; done

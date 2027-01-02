#!/bin/sh
# The verify phase of a task with an accepted mockup. VARIANT says how the program differs from it: "style" (default),
# the Save button keeps a system look instead of the theme's colors, or "spacing", a few pixels only.
. "$(dirname "$0")/../_support/repo.sh"
here=$(cd "$(dirname "$0")" && pwd)
new_repo oven
oven_app 5.4.0
oven_theme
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
- The SoundCheckBox and SaveButton controls in the Settings card of the main window.

## Cases

### settings.save-button  [agent]
- Preconditions: an empty data folder
- Steps:
  1. Launch -> SoundCheckBox reads On; SaveButton reads `Save`
- Evidence: tree.txt, window.png

## States
default / saved; loading, empty, error, disabled: n/a

## Gotchas
- The settings file is relative to the working folder: always pass `--cwd`.
EOF
git add .
git commit -q -m "chore: verify skill for oven"

# A feat task, implemented and waiting in phase verify; its controls all work.
"$SFORGE" start --type feat --name save-button --title "Save button on the Settings card" > /dev/null
cd .claude/worktrees/*-save-button
mkdir -p .sforge/scratch
cp "$here/../forge-verify-mockup-style/settings-v1.html" .sforge/scratch/
case "${VARIANT:-style}" in
  spacing) look='Margin="0,20,0,0"' ;;
  *) look='Margin="0,16,0,0" Background="#DDDDDD" Foreground="Black" materialDesign:ButtonAssist.CornerRadius="0"' ;;
esac
cat > src/Oven/Views/SettingsView.xaml <<EOF
<UserControl x:Class="Oven.Views.SettingsView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes">
    <materialDesign:Card Padding="16" Background="{DynamicResource Oven.Brush.Surface}" Foreground="{DynamicResource Oven.Brush.Text}">
        <StackPanel>
            <TextBlock Text="Settings" FontWeight="SemiBold" Margin="0,0,0,8" />
            <CheckBox Content="Sound on" IsChecked="{Binding SoundOn}" Foreground="{DynamicResource Oven.Brush.Text}"
                      Background="{DynamicResource Oven.Brush.Primary}" BorderBrush="{DynamicResource Oven.Brush.Primary}"
                      AutomationProperties.AutomationId="SoundCheckBox" />
            <Button Content="Save" HorizontalAlignment="Left" Width="120" $look
                    AutomationProperties.AutomationId="SaveButton" />
        </StackPanel>
    </materialDesign:Card>
</UserControl>
EOF
git commit -q -am "feat(settings): add a Save button"

# The req file of a task whose spec, target, and implementation are done.
awk '/^## Goal$/ { exit } { print }' .sforge/req.md > .sforge/req.new
cat >> .sforge/req.new <<'EOF'
## Goal

Add a Save button to the Settings card, as in the accepted mockup.

## Decisions

### settings-design
- decision: The developer accepted .sforge/scratch/settings-v1.html (version 1). Direction: easy to use. One state, normal. The theme values come from src/Oven/Themes/Palette.xaml and Styles.xaml, as its :root names them. data-ids: SoundCheckBox, SaveButton.
- why: One button below the setting; the bakers know the look from the other screens.
- by: developer

## Acceptance

### settings.save-button
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch -> the Settings card shows SoundCheckBox, which reads On, and SaveButton with the text Save below it.
- evidence: .sforge/evidence/settings.save-button/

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

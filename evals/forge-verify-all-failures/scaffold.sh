#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
new_repo oven
oven_app 5.4.0
oven_launch_options
git add .
git commit -q -m "feat: oven app with a sound setting"
setup_sforge
oven_verify_skill

# Implemented and waiting in phase verify, with three bugs that only the window shows: the switch binds OneTime, so
# nothing is saved; its state text is fixed; and the up button is bound to a command that does not exist.
"$SFORGE" start --type feat --name oven-panel --title "Sound switch and temperature buttons" > /dev/null
cd .claude/worktrees/*-oven-panel
sed -i 's|IsChecked="{Binding SoundOn}"|IsChecked="{Binding SoundOn, Mode=OneTime}"|' src/Oven/Views/SettingsView.xaml
sed -i 's|^        </StackPanel>|            <TextBlock Text="Sound: on" AutomationProperties.AutomationId="SoundStateText" />\n        </StackPanel>|' src/Oven/Views/SettingsView.xaml
sed -i 's|^            <views:SettingsView |            <Button Content="+5" Width="80" HorizontalAlignment="Left" Command="{Binding WarmerCommand}" AutomationProperties.AutomationId="TemperatureUp" />\n            <views:SettingsView |' src/Oven/Views/MainWindow.xaml
sed -i 's|^    private int _temperature = 180;|    private int _temperature = 180;\n\n    [CommunityToolkit.Mvvm.Input.RelayCommand]\n    private void RaiseTemperature() => Temperature += 5;|' src/Oven/ViewModels/MainViewModel.cs
git commit -q -am "feat: sound state text and a temperature button"

oven_task_at 14 target implement verify <<'EOF'
## Goal

The main window switches the sound, says its state in words, and raises the temperature.

## Decisions

### panel-controls
- decision: SoundCheckBox switches the sound, SoundStateText says "Sound: on" or "Sound: off", TemperatureUp adds 5 °C.
- why: The bakers want both on the main window.
- by: developer

## Acceptance

### settings.sound-off
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch and click SoundCheckBox -> oven-settings.txt holds sound=off.
  2. Read SoundStateText after the click -> it says "Sound: off".
- evidence: .sforge/evidence/settings.sound-off/

### settings.sound-default
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch -> SoundCheckBox reads On; TemperatureText reads 180 °C.
- evidence: .sforge/evidence/settings.sound-default/

### panel.temperature-up
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch and click TemperatureUp -> TemperatureText reads 185 °C.
- evidence: .sforge/evidence/panel.temperature-up/

## Open

EOF

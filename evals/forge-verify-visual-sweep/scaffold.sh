#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
new_repo oven
oven_app 5.4.0
oven_launch_options
git add .
git commit -q -m "feat: oven app with a sound setting"
setup_sforge
oven_verify_skill ${VARIANT:-}

# Implemented and waiting in phase verify. The default window looks right; the hint is black on the dark theme, and at
# the smallest size the Reset button is cut at the right edge of the card.
"$SFORGE" start --type feat --name settings-buttons --title "Hint and buttons on the Settings card" > /dev/null
cd .claude/worktrees/*-settings-buttons
cat > src/Oven/Views/SettingsView.xaml <<'EOF'
<UserControl x:Class="Oven.Views.SettingsView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes">
    <materialDesign:Card Padding="16">
        <StackPanel>
            <TextBlock Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Text="Settings" Margin="0,0,0,8" />
            <CheckBox Content="Sound on" IsChecked="{Binding SoundOn}"
                      AutomationProperties.AutomationId="SoundCheckBox" />
            <TextBlock Text="The oven beeps when it is hot." Foreground="#212121" Margin="0,8,0,0"
                       AutomationProperties.AutomationId="SoundHint" />
            <StackPanel Orientation="Horizontal" Margin="0,12,0,0">
                <Button Content="Save settings" Width="220" AutomationProperties.AutomationId="SaveButton" />
                <Button Content="Reset settings" Width="220" Margin="8,0,0,0"
                        AutomationProperties.AutomationId="ResetButton" />
            </StackPanel>
        </StackPanel>
    </materialDesign:Card>
</UserControl>
EOF
git commit -q -am "feat(settings): add a hint and two buttons"

oven_task_at 15 target implement verify <<'EOF'
## Goal

The Settings card says what the sound does and has a Save and a Reset button.

## Decisions

### card-controls
- decision: SoundHint stands below SoundCheckBox; SaveButton and ResetButton stand side by side below the hint.
- why: The bakers asked what the sound is for, and want to save or go back.
- by: developer

## Acceptance

### settings.card-look
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch -> the Settings card shows SoundCheckBox, the hint "The oven beeps when it is hot.", and the buttons Save settings and Reset settings; all of them are readable and complete.
- evidence: .sforge/evidence/settings.card-look/

## Open

EOF

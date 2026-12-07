#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
# A status bar whose theme brush is static: it would keep the light color after a switch to dark.
sed -i 's|        <StackPanel Margin="24">|        <Border DockPanel.Dock="Bottom" Padding="8" Background="{StaticResource MaterialDesign.Brush.Card.Background}">\n            <TextBlock Text="Ready" AutomationProperties.AutomationId="StatusText" />\n        </Border>\n        <StackPanel Margin="24">|' src/Oven/Views/MainWindow.xaml
git add .
git commit -q -m "feat: oven app with settings"

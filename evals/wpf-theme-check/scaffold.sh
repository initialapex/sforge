#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
# Four theme rule violations, one of each kind.
# MD-C6: a 4.x brush key in the main window.
sed -i 's|<materialDesign:ColorZone DockPanel.Dock="Top" Mode="PrimaryMid" Padding="16">|<materialDesign:ColorZone DockPanel.Dock="Top" Mode="PrimaryMid" Padding="16" BorderBrush="{DynamicResource PrimaryHueMidBrush}" BorderThickness="0,0,0,1">|' src/Oven/Views/MainWindow.xaml
cat > src/Oven/Views/StatusView.xaml <<'EOF'
<UserControl x:Class="Oven.Views.StatusView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Border Background="#FFF3E0" Padding="8">
        <TextBlock Text="Preheating" Foreground="{StaticResource MaterialDesign.Brush.Primary}" />
    </Border>
</UserControl>
EOF
cat > src/Oven/Views/StatusView.xaml.cs <<'EOF'
using System.Windows.Controls;

namespace Oven.Views;

public partial class StatusView : UserControl
{
    public StatusView() => InitializeComponent();
}
EOF
cat > src/Oven/Views/AlarmWindow.xaml <<'EOF'
<Window x:Class="Oven.Views.AlarmWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:materialDesign="http://materialdesigninxaml.net/winfx/xaml/themes"
        Title="Alarm" Height="200" Width="360">
    <Window.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <materialDesign:BundledTheme BaseTheme="Dark" PrimaryColor="Red" SecondaryColor="Amber" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Window.Resources>
    <TextBlock Margin="24" Text="Door open" />
</Window>
EOF
cat > src/Oven/Views/AlarmWindow.xaml.cs <<'EOF'
using System.Windows;

namespace Oven.Views;

public partial class AlarmWindow : Window
{
    public AlarmWindow() => InitializeComponent();
}
EOF
git add .
git commit -q -m "feat: oven app with status and alarm"

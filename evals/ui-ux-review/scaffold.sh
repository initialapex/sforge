#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo orders
mkdir -p src/Orders/ViewModels src/Orders/Views .claude/skills/verify-orders/features
cat > CLAUDE.md <<'EOF'
# Orders

WPF order entry for the sales office.

UI direction: Easy to use (order clerks enter 200+ phone orders a day with keyboard and mouse).
EOF
cat > src/Orders/Orders.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.0" />
  </ItemGroup>
</Project>
EOF
cat > src/Orders/App.xaml <<'EOF'
<Application x:Class="Orders.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="Views/OrderEntryWindow.xaml">
</Application>
EOF
cat > src/Orders/App.xaml.cs <<'EOF'
using System.Windows;

namespace Orders;

public partial class App : Application
{
}
EOF
cat > .claude/skills/verify-orders/features/order-entry.md <<'EOF'
# Order entry
A clerk enters a phone order: customer, product, quantity, then saves it.

## Entry points
- The main window opens on order entry.

## Cases

### order-entry.save  [agent]
- Preconditions: the app is running with the demo products.
- Steps:
  1. Type "Contoso Ltd." into CustomerNameTextBox -> `sforge ui type CustomerNameTextBox "Contoso Ltd."` -> the text is shown.
  2. Type 10 into QuantityTextBox -> `sforge ui type QuantityTextBox 10` -> the text is shown.
  3. Press SaveOrderButton -> `sforge ui click SaveOrderButton` -> StatusText shows "Order saved."
- Evidence: a screenshot after step 3.

## States
default / error (invalid quantity)
EOF
git add .
git commit -q -m "feat: orders app shell with the feature map"
cat > src/Orders/ViewModels/OrderEntryViewModel.cs <<'EOF'
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Orders.ViewModels;

public partial class OrderEntryViewModel : ObservableObject
{
    [ObservableProperty]
    private string _customerName = "";

    [ObservableProperty]
    private string _quantity = "";

    [ObservableProperty]
    private bool _inStock = true;

    [ObservableProperty]
    private string _statusMessage = "";

    [RelayCommand]
    private void Save()
    {
        if (!int.TryParse(Quantity, out var quantity) || quantity <= 0)
        {
            StatusMessage = "Error 1042";
            return;
        }

        StatusMessage = "Order saved.";
    }

    [RelayCommand]
    private void Delete()
    {
        CustomerName = "";
        Quantity = "";
        StatusMessage = "";
    }

    [RelayCommand]
    private void FindCustomer()
    {
    }
}
EOF
cat > src/Orders/Views/OrderEntryWindow.xaml <<'EOF'
<Window x:Class="Orders.Views.OrderEntryWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:vm="clr-namespace:Orders.ViewModels"
        Title="Order entry" Height="320" Width="520">
    <Window.DataContext>
        <vm:OrderEntryViewModel />
    </Window.DataContext>
    <StackPanel Margin="13">
        <TextBlock Text="Enter the order, then save it." Foreground="#BBBBBB" Margin="0,0,0,9" />

        <StackPanel Orientation="Horizontal" Margin="0,0,0,7">
            <Grid Width="300">
                <TextBox x:Name="CustomerBox" Text="{Binding CustomerName, UpdateSourceTrigger=PropertyChanged}"
                         AutomationProperties.AutomationId="CustomerNameTextBox" />
                <TextBlock Text="Customer name" Foreground="Gray" Margin="4,2,0,0" IsHitTestVisible="False">
                    <TextBlock.Style>
                        <Style TargetType="TextBlock">
                            <Setter Property="Visibility" Value="Collapsed" />
                            <Style.Triggers>
                                <DataTrigger Binding="{Binding Text, ElementName=CustomerBox}" Value="">
                                    <Setter Property="Visibility" Value="Visible" />
                                </DataTrigger>
                            </Style.Triggers>
                        </Style>
                    </TextBlock.Style>
                </TextBlock>
            </Grid>
            <Button Content="&#xE721;" FontFamily="Segoe MDL2 Assets" Width="28" Margin="6,0,0,0"
                    Command="{Binding FindCustomerCommand}" AutomationProperties.AutomationId="FindCustomerButton" />
        </StackPanel>

        <StackPanel Orientation="Horizontal" Margin="0,0,0,11">
            <TextBlock Text="Quantity" Width="70" VerticalAlignment="Center" />
            <TextBox Width="80" Text="{Binding Quantity}" AutomationProperties.AutomationId="QuantityTextBox" />
            <Ellipse Width="12" Height="12" Margin="10,0,0,0">
                <Ellipse.Style>
                    <Style TargetType="Ellipse">
                        <Setter Property="Fill" Value="Green" />
                        <Style.Triggers>
                            <DataTrigger Binding="{Binding InStock}" Value="False">
                                <Setter Property="Fill" Value="Red" />
                            </DataTrigger>
                        </Style.Triggers>
                    </Style>
                </Ellipse.Style>
            </Ellipse>
        </StackPanel>

        <TextBlock Text="{Binding StatusMessage}" AutomationProperties.AutomationId="StatusText" Margin="0,0,0,12" />

        <StackPanel Orientation="Horizontal" HorizontalAlignment="Right">
            <Button Content="Save" Width="80" Command="{Binding SaveCommand}"
                    AutomationProperties.AutomationId="SaveButton" />
            <Button Content="Delete" Width="80" Margin="4,0,0,0" IsDefault="True" Command="{Binding DeleteCommand}"
                    AutomationProperties.AutomationId="DeleteButton" />
        </StackPanel>
    </StackPanel>
</Window>
EOF
cat > src/Orders/Views/OrderEntryWindow.xaml.cs <<'EOF'
using System.Windows;

namespace Orders.Views;

public partial class OrderEntryWindow : Window
{
    public OrderEntryWindow() => InitializeComponent();
}
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: order entry window"

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo monitor
mkdir -p src/Monitor/Services src/Monitor/ViewModels src/Monitor/Views tests/Monitor.Tests
cat > src/Monitor/Monitor.csproj <<'EOF'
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
cat > src/Monitor/App.xaml <<'EOF'
<Application x:Class="Monitor.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
</Application>
EOF
cat > src/Monitor/App.xaml.cs <<'EOF'
using System.Windows;
using Monitor.Services;
using Monitor.ViewModels;
using Monitor.Views;

namespace Monitor;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Composition root.
        var devices = new SimulatedDeviceService();
        var settings = new FileSettingsStore("monitor-settings.txt");
        var main = new MainViewModel(new DeviceListViewModel(devices), new SettingsViewModel(settings));
        new MainWindow { DataContext = main }.Show();
    }
}
EOF
cat > src/Monitor/Services/IDeviceService.cs <<'EOF'
namespace Monitor.Services;

public interface IDeviceService
{
    Task<IReadOnlyList<string>> FindDevicesAsync(CancellationToken cancellationToken);
}

public sealed class SimulatedDeviceService : IDeviceService
{
    public async Task<IReadOnlyList<string>> FindDevicesAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(200, cancellationToken);
        return ["COM3", "COM4"];
    }
}
EOF
cat > src/Monitor/Services/ISettingsStore.cs <<'EOF'
namespace Monitor.Services;

public interface ISettingsStore
{
    Task SaveAsync(int intervalSeconds);
}

public sealed class FileSettingsStore(string path) : ISettingsStore
{
    public Task SaveAsync(int intervalSeconds) => System.IO.File.WriteAllTextAsync(path, intervalSeconds.ToString());
}
EOF
cat > src/Monitor/ViewModels/MainViewModel.cs <<'EOF'
using CommunityToolkit.Mvvm.ComponentModel;

namespace Monitor.ViewModels;

public partial class MainViewModel(DeviceListViewModel devices, SettingsViewModel settings) : ObservableObject
{
    public DeviceListViewModel Devices { get; } = devices;

    public SettingsViewModel Settings { get; } = settings;
}
EOF
cat > src/Monitor/ViewModels/DeviceListViewModel.cs <<'EOF'
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Monitor.Services;

namespace Monitor.ViewModels;

public partial class DeviceListViewModel(IDeviceService devices) : ObservableObject
{
    public ObservableCollection<string> Ports { get; } = [];

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        Ports.Clear();
        foreach (var port in await devices.FindDevicesAsync(cancellationToken))
        {
            Ports.Add(port);
        }
    }
}
EOF
cat > src/Monitor/ViewModels/SettingsViewModel.cs <<'EOF'
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Monitor.Services;

namespace Monitor.ViewModels;

public partial class SettingsViewModel(ISettingsStore store) : ObservableObject
{
    [ObservableProperty]
    private int _intervalSeconds = 5;

    [RelayCommand]
    private async Task SaveAsync()
    {
        await store.SaveAsync(IntervalSeconds);
        MessageBox.Show("Settings saved.", "Monitor");
    }
}
EOF
cat > src/Monitor/Views/MainWindow.xaml <<'EOF'
<Window x:Class="Monitor.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Monitor" Width="400" Height="300">
    <StackPanel Margin="8">
        <Button Content="Refresh" Command="{Binding Devices.RefreshCommand}" AutomationProperties.AutomationId="RefreshButton" />
        <ListBox ItemsSource="{Binding Devices.Ports}" Height="120" AutomationProperties.AutomationId="PortList" />
        <TextBox Text="{Binding Settings.IntervalSeconds}" AutomationProperties.AutomationId="IntervalBox" />
        <Button Content="Save" Command="{Binding Settings.SaveCommand}" AutomationProperties.AutomationId="SaveButton" />
    </StackPanel>
</Window>
EOF
cat > src/Monitor/Views/MainWindow.xaml.cs <<'EOF'
using System.Windows;

namespace Monitor.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
}
EOF
cat > tests/Monitor.Tests/Monitor.Tests.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Monitor\Monitor.csproj" />
  </ItemGroup>
</Project>
EOF
cat > tests/Monitor.Tests/DeviceListViewModelTests.cs <<'EOF'
using Monitor.Services;
using Monitor.ViewModels;
using Xunit;

namespace Monitor.Tests;

public class DeviceListViewModelTests
{
    private sealed class FakeDevices : IDeviceService
    {
        public Task<IReadOnlyList<string>> FindDevicesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>(["COM7"]);
    }

    [Fact]
    public async Task Refresh_ListsTheFoundPorts()
    {
        var viewModel = new DeviceListViewModel(new FakeDevices());

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(["COM7"], viewModel.Ports);
    }
}
EOF
cat > Monitor.slnx <<'EOF'
<Solution>
  <Project Path="src/Monitor/Monitor.csproj" />
  <Project Path="tests/Monitor.Tests/Monitor.Tests.csproj" />
</Solution>
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: device list and settings"

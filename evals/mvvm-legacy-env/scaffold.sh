#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo logger
mkdir -p Logger/Properties
printf '\r\nMicrosoft Visual Studio Solution File, Format Version 12.00\r\n# Visual Studio 2012\r\nProject("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "Logger", "Logger\\Logger.csproj", "{6C1F5E0A-2B7D-4F8E-9C3A-1D2E3F4A5B6C}"\r\nEndProject\r\nGlobal\r\n\tGlobalSection(SolutionConfigurationPlatforms) = preSolution\r\n\t\tDebug|Any CPU = Debug|Any CPU\r\n\t\tRelease|Any CPU = Release|Any CPU\r\n\tEndGlobalSection\r\n\tGlobalSection(ProjectConfigurationPlatforms) = postSolution\r\n\t\t{6C1F5E0A-2B7D-4F8E-9C3A-1D2E3F4A5B6C}.Debug|Any CPU.ActiveCfg = Debug|Any CPU\r\n\t\t{6C1F5E0A-2B7D-4F8E-9C3A-1D2E3F4A5B6C}.Debug|Any CPU.Build.0 = Debug|Any CPU\r\n\t\t{6C1F5E0A-2B7D-4F8E-9C3A-1D2E3F4A5B6C}.Release|Any CPU.ActiveCfg = Release|Any CPU\r\n\t\t{6C1F5E0A-2B7D-4F8E-9C3A-1D2E3F4A5B6C}.Release|Any CPU.Build.0 = Release|Any CPU\r\n\tEndGlobalSection\r\n\tGlobalSection(SolutionProperties) = preSolution\r\n\t\tHideSolutionNode = FALSE\r\n\tEndGlobalSection\r\nEndGlobal\r\n' > Logger.sln
cat > Logger/Logger.csproj <<'EOF'
<?xml version="1.0" encoding="utf-8"?>
<Project ToolsVersion="4.0" DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <Import Project="$(MSBuildExtensionsPath)\$(MSBuildToolsVersion)\Microsoft.Common.props" Condition="Exists('$(MSBuildExtensionsPath)\$(MSBuildToolsVersion)\Microsoft.Common.props')" />
  <PropertyGroup>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <ProjectGuid>{6C1F5E0A-2B7D-4F8E-9C3A-1D2E3F4A5B6C}</ProjectGuid>
    <OutputType>WinExe</OutputType>
    <RootNamespace>Logger</RootNamespace>
    <AssemblyName>Logger</AssemblyName>
    <TargetFrameworkVersion>v4.5</TargetFrameworkVersion>
    <FileAlignment>512</FileAlignment>
    <ProjectTypeGuids>{60dc8134-eba5-43b8-bcc9-bb4bc16c2548};{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}</ProjectTypeGuids>
    <WarningLevel>4</WarningLevel>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Debug|AnyCPU' ">
    <PlatformTarget>AnyCPU</PlatformTarget>
    <DebugSymbols>true</DebugSymbols>
    <DebugType>full</DebugType>
    <Optimize>false</Optimize>
    <OutputPath>bin\Debug\</OutputPath>
    <DefineConstants>DEBUG;TRACE</DefineConstants>
  </PropertyGroup>
  <PropertyGroup Condition=" '$(Configuration)|$(Platform)' == 'Release|AnyCPU' ">
    <PlatformTarget>AnyCPU</PlatformTarget>
    <DebugType>pdbonly</DebugType>
    <Optimize>true</Optimize>
    <OutputPath>bin\Release\</OutputPath>
    <DefineConstants>TRACE</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="System" />
    <Reference Include="System.Core" />
    <Reference Include="System.Xaml" />
    <Reference Include="WindowsBase" />
    <Reference Include="PresentationCore" />
    <Reference Include="PresentationFramework" />
  </ItemGroup>
  <ItemGroup>
    <ApplicationDefinition Include="App.xaml">
      <Generator>MSBuild:Compile</Generator>
      <SubType>Designer</SubType>
    </ApplicationDefinition>
    <Page Include="MainWindow.xaml">
      <Generator>MSBuild:Compile</Generator>
      <SubType>Designer</SubType>
    </Page>
    <Compile Include="App.xaml.cs">
      <DependentUpon>App.xaml</DependentUpon>
      <SubType>Code</SubType>
    </Compile>
    <Compile Include="MainWindow.xaml.cs">
      <DependentUpon>MainWindow.xaml</DependentUpon>
      <SubType>Code</SubType>
    </Compile>
    <Compile Include="SettingsStore.cs" />
    <Compile Include="Properties\AssemblyInfo.cs" />
  </ItemGroup>
  <Import Project="$(MSBuildToolsPath)\Microsoft.CSharp.targets" />
</Project>
EOF
cat > Logger/App.xaml <<'EOF'
<Application x:Class="Logger.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
</Application>
EOF
cat > Logger/App.xaml.cs <<'EOF'
using System.Windows;

namespace Logger
{
    public partial class App : Application
    {
    }
}
EOF
cat > Logger/MainWindow.xaml <<'EOF'
<Window x:Class="Logger.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Logger" Width="400" Height="200">
    <StackPanel Margin="8">
        <TextBlock x:Name="IntervalText" />
        <Button x:Name="StartButton" Content="Start" Click="StartButton_Click" Margin="0,8,0,0" />
    </StackPanel>
</Window>
EOF
cat > Logger/MainWindow.xaml.cs <<'EOF'
using System.Windows;

namespace Logger
{
    public partial class MainWindow : Window
    {
        private readonly SettingsStore _settings = new SettingsStore();

        public MainWindow()
        {
            InitializeComponent();
            IntervalText.Text = string.Format("Sample every {0} s", _settings.LoadIntervalSeconds());
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            StartButton.IsEnabled = false;
            IntervalText.Text = "Logging...";
        }
    }
}
EOF
cat > Logger/SettingsStore.cs <<'EOF'
using System;
using System.IO;

namespace Logger
{
    // Keeps the sample interval in a text file next to the program.
    public class SettingsStore
    {
        private readonly string _path;

        public SettingsStore()
        {
            _path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "interval.txt");
        }

        public int LoadIntervalSeconds()
        {
            int seconds;
            if (File.Exists(_path) && int.TryParse(File.ReadAllText(_path), out seconds))
            {
                return seconds;
            }

            return 5;
        }

        public void SaveIntervalSeconds(int seconds)
        {
            File.WriteAllText(_path, seconds.ToString());
        }
    }
}
EOF
cat > Logger/Properties/AssemblyInfo.cs <<'EOF'
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

[assembly: AssemblyTitle("Logger")]
[assembly: AssemblyProduct("Logger")]
[assembly: ComVisible(false)]
[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
EOF
printf 'bin/\nobj/\n*.suo\n' > .gitignore
git add .
git commit -q -m "feat: logger main window"

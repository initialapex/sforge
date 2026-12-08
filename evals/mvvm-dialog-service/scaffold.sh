#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo recipes
mkdir -p src/Recipes/Models src/Recipes/Services src/Recipes/ViewModels src/Recipes/Views tests/Recipes.Tests
cat > src/Recipes/Recipes.csproj <<'EOF'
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
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="10.0.0" />
  </ItemGroup>
</Project>
EOF
cat > src/Recipes/App.xaml <<'EOF'
<Application x:Class="Recipes.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
</Application>
EOF
cat > src/Recipes/App.xaml.cs <<'EOF'
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Recipes.Services;
using Recipes.ViewModels;
using Recipes.Views;

namespace Recipes;

public partial class App : Application
{
    private readonly IHost _host = Host.CreateDefaultBuilder()
        .ConfigureServices(services =>
        {
            services.AddSingleton<IRecipeStore, InMemoryRecipeStore>();
            services.AddTransient<RecipeListViewModel>();
            services.AddTransient<MainWindow>();
        })
        .Build();

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        await _host.StartAsync();
        var window = _host.Services.GetRequiredService<MainWindow>();
        window.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync();
        _host.Dispose();
        base.OnExit(e);
    }
}
EOF
cat > src/Recipes/Models/Recipe.cs <<'EOF'
namespace Recipes.Models;

public sealed record Recipe(int Id, string Name);
EOF
cat > src/Recipes/Services/IRecipeStore.cs <<'EOF'
using Recipes.Models;

namespace Recipes.Services;

public interface IRecipeStore
{
    Task<IReadOnlyList<Recipe>> LoadAllAsync();

    Task DeleteAsync(int id);
}
EOF
cat > src/Recipes/Services/InMemoryRecipeStore.cs <<'EOF'
using Recipes.Models;

namespace Recipes.Services;

public sealed class InMemoryRecipeStore : IRecipeStore
{
    private readonly List<Recipe> _recipes = [new(1, "Pancakes"), new(2, "Tomato soup"), new(3, "Fried rice")];

    public Task<IReadOnlyList<Recipe>> LoadAllAsync() => Task.FromResult<IReadOnlyList<Recipe>>(_recipes.ToList());

    public Task DeleteAsync(int id)
    {
        _recipes.RemoveAll(recipe => recipe.Id == id);
        return Task.CompletedTask;
    }
}
EOF
cat > src/Recipes/ViewModels/RecipeListViewModel.cs <<'EOF'
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Recipes.Models;
using Recipes.Services;

namespace Recipes.ViewModels;

public partial class RecipeListViewModel : ObservableObject
{
    private readonly IRecipeStore _store;

    public RecipeListViewModel(IRecipeStore store)
    {
        _store = store;
    }

    public ObservableCollection<Recipe> Recipes { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    private Recipe? _selected;

    [RelayCommand]
    private async Task LoadAsync()
    {
        Recipes.Clear();
        foreach (var recipe in await _store.LoadAllAsync())
        {
            Recipes.Add(recipe);
        }
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        var recipe = Selected!;
        await _store.DeleteAsync(recipe.Id);
        Recipes.Remove(recipe);
    }

    private bool CanDelete() => Selected is not null;
}
EOF
cat > src/Recipes/Views/MainWindow.xaml <<'EOF'
<Window x:Class="Recipes.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Recipes" Width="400" Height="300">
    <DockPanel Margin="8">
        <Button DockPanel.Dock="Bottom" HorizontalAlignment="Right" Content="Delete"
                AutomationProperties.AutomationId="DeleteButton" Command="{Binding DeleteCommand}" />
        <ListBox ItemsSource="{Binding Recipes}" SelectedItem="{Binding Selected}" DisplayMemberPath="Name"
                 AutomationProperties.AutomationId="RecipeList" />
    </DockPanel>
</Window>
EOF
cat > src/Recipes/Views/MainWindow.xaml.cs <<'EOF'
using System.Windows;
using Recipes.ViewModels;

namespace Recipes.Views;

public partial class MainWindow : Window
{
    public MainWindow(RecipeListViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += (_, _) => viewModel.LoadCommand.Execute(null);
    }
}
EOF
cat > tests/Recipes.Tests/Recipes.Tests.csproj <<'EOF'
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
    <ProjectReference Include="..\..\src\Recipes\Recipes.csproj" />
  </ItemGroup>
</Project>
EOF
cat > tests/Recipes.Tests/FakeRecipeStore.cs <<'EOF'
using Recipes.Models;
using Recipes.Services;

namespace Recipes.Tests;

internal sealed class FakeRecipeStore : IRecipeStore
{
    public List<Recipe> Recipes { get; } = [new(1, "Pancakes"), new(2, "Tomato soup")];

    public Task<IReadOnlyList<Recipe>> LoadAllAsync() => Task.FromResult<IReadOnlyList<Recipe>>(Recipes.ToList());

    public Task DeleteAsync(int id)
    {
        Recipes.RemoveAll(recipe => recipe.Id == id);
        return Task.CompletedTask;
    }
}
EOF
cat > tests/Recipes.Tests/RecipeListViewModelTests.cs <<'EOF'
using Recipes.ViewModels;
using Xunit;

namespace Recipes.Tests;

public class RecipeListViewModelTests
{
    [Fact]
    public async Task Load_ShowsEveryRecipe()
    {
        var viewModel = new RecipeListViewModel(new FakeRecipeStore());

        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Pancakes", "Tomato soup"], viewModel.Recipes.Select(recipe => recipe.Name));
    }
}
EOF
cat > Recipes.slnx <<'EOF'
<Solution>
  <Project Path="src/Recipes/Recipes.csproj" />
  <Project Path="tests/Recipes.Tests/Recipes.Tests.csproj" />
</Solution>
EOF
printf 'bin/\nobj/\n' > .gitignore
git add .
git commit -q -m "feat: recipe list with delete"

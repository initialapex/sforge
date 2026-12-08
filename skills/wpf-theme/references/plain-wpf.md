# Plain WPF styles (no MaterialDesignThemes)

For env C (Visual Studio 2012, .NET Framework 4.5, C# 5) and for env A/B projects that do not reference
MaterialDesignThemes. The goal is the same as with the toolkit: every visual decision in XAML resources, so
a color or font change touches one place and screens stay consistent. It is not a goal to make the
standard controls look Material: do not copy or write control templates to imitate the toolkit.

Adding MaterialDesignThemes to an env A/B project is the developer's decision; propose it only when they
ask for a Material look.

## Rules

| Id | Rule |
|----|------|
| P1 | `App.xaml` merges the colors dictionary first, then the styles dictionary. Windows and controls merge no dictionaries of their own |
| P2 | Views use named brushes (`App.Brush.*`); no color literals in windows, pages, or controls. Colors are written only in the colors dictionary |
| P3 | Styles are `BasedOn` the WPF default style of the control (`BasedOn="{StaticResource {x:Type Button}}"`) and change it with setters; a new `ControlTemplate` only with the developer's agreement and a stated reason |
| P4 | When the application switches themes, brushes are `DynamicResource` and the switch replaces the colors dictionary behind `IThemeService`. Without switching, `StaticResource` is fine |
| P5 | Text uses named text styles (`App.Text.Title`, `App.Text.Body`, `App.Text.Caption`); no `FontSize` or `FontWeight` on single `TextBlock`s. The font is set once, on the window style |
| P6 | Margins and paddings are multiples of 8 (4 for tight spots); repeated values are `Thickness` resources |
| P7 | ViewModels hold no brushes, colors, or `Visibility`; the `mvvm` skill's rules apply unchanged |

## Files

```
Themes/
  Colors.Light.xaml    named brushes; Colors.Dark.xaml with the same keys if the app has a dark theme
  Styles.xaml          fonts, spacing, window, text, and control styles
```

```xml
<!-- App.xaml -->
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <!-- 1. Colors, first: replaced as a whole when the theme switches -->
            <ResourceDictionary Source="Themes/Colors.Light.xaml" />
            <!-- 2. Styles: refer to the colors -->
            <ResourceDictionary Source="Themes/Styles.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

```xml
<!-- Themes/Colors.Light.xaml -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <SolidColorBrush x:Key="App.Brush.Background" Color="#FAFAFA" />
    <SolidColorBrush x:Key="App.Brush.Surface" Color="#FFFFFF" />
    <SolidColorBrush x:Key="App.Brush.Foreground" Color="#212121" />
    <SolidColorBrush x:Key="App.Brush.ForegroundLight" Color="#666666" />
    <SolidColorBrush x:Key="App.Brush.Border" Color="#D6D6D6" />
    <SolidColorBrush x:Key="App.Brush.Accent" Color="#1565C0" />
    <SolidColorBrush x:Key="App.Brush.Accent.Foreground" Color="#FFFFFF" />
    <SolidColorBrush x:Key="App.Brush.Status.Ok" Color="#2E7D32" />
    <SolidColorBrush x:Key="App.Brush.Status.Warning" Color="#B45309" />
    <SolidColorBrush x:Key="App.Brush.Status.Alarm" Color="#C62828" />
</ResourceDictionary>
```

The values are an example; the project's colors are the project's choice. A dark dictionary has the same
keys with dark values, and text colors are checked for contrast on both backgrounds (the `ui-ux` skill).

```xml
<!-- Themes/Styles.xaml -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <!-- Segoe UI for Latin text, Microsoft JhengHei UI for Chinese -->
    <FontFamily x:Key="App.Font">Segoe UI, Microsoft JhengHei UI</FontFamily>
    <Thickness x:Key="App.Margin.Field">0,0,0,16</Thickness>
    <Thickness x:Key="App.Padding.Page">24</Thickness>

    <!-- Windows use this style by key: an implicit Window style does not reach derived window classes -->
    <Style x:Key="App.Window" TargetType="Window">
        <Setter Property="Background" Value="{DynamicResource App.Brush.Background}" />
        <Setter Property="Foreground" Value="{DynamicResource App.Brush.Foreground}" />
        <Setter Property="FontFamily" Value="{StaticResource App.Font}" />
        <Setter Property="FontSize" Value="14" />
    </Style>

    <!-- Text styles are named, never implicit: an implicit TextBlock style also changes the text inside
         every control template -->
    <Style x:Key="App.Text.Title" TargetType="TextBlock">
        <Setter Property="FontSize" Value="20" />
        <Setter Property="FontWeight" Value="SemiBold" />
        <Setter Property="Margin" Value="0,0,0,16" />
    </Style>
    <Style x:Key="App.Text.Body" TargetType="TextBlock">
        <Setter Property="FontSize" Value="14" />
        <Setter Property="TextWrapping" Value="Wrap" />
    </Style>
    <Style x:Key="App.Text.Caption" TargetType="TextBlock">
        <Setter Property="FontSize" Value="12" />
        <Setter Property="Foreground" Value="{DynamicResource App.Brush.ForegroundLight}" />
    </Style>

    <!-- Implicit styles change the defaults of a control type, based on the WPF default style -->
    <Style TargetType="Button" BasedOn="{StaticResource {x:Type Button}}">
        <Setter Property="Padding" Value="12,4" />
        <Setter Property="MinWidth" Value="88" />
        <Setter Property="MinHeight" Value="28" />
    </Style>
    <Style TargetType="TextBox" BasedOn="{StaticResource {x:Type TextBox}}">
        <!-- The default template takes system colors; set them so a dark theme reaches the box too -->
        <Setter Property="Background" Value="{DynamicResource App.Brush.Surface}" />
        <Setter Property="Foreground" Value="{DynamicResource App.Brush.Foreground}" />
        <Setter Property="BorderBrush" Value="{DynamicResource App.Brush.Border}" />
        <Setter Property="CaretBrush" Value="{DynamicResource App.Brush.Foreground}" />
        <Setter Property="Padding" Value="4,2" />
        <Setter Property="MinHeight" Value="28" />
        <Setter Property="VerticalContentAlignment" Value="Center" />
    </Style>

    <!-- The main action of a screen -->
    <Style x:Key="App.Button.Primary" TargetType="Button" BasedOn="{StaticResource {x:Type Button}}">
        <Setter Property="Background" Value="{DynamicResource App.Brush.Accent}" />
        <Setter Property="Foreground" Value="{DynamicResource App.Brush.Accent.Foreground}" />
        <Setter Property="BorderBrush" Value="{DynamicResource App.Brush.Accent}" />
        <Setter Property="Padding" Value="12,4" />
        <Setter Property="MinWidth" Value="88" />
        <Setter Property="MinHeight" Value="28" />
    </Style>
</ResourceDictionary>
```

- An implicit style in `Styles.xaml` that is `BasedOn="{StaticResource {x:Type Button}}"` builds on the WPF
  default style, not on itself: the lookup runs before the new style is added.
- The WPF default button template draws its own hover and pressed colors over `Background`. Living with
  that is the cost of not writing a template; when the developer wants it changed, say that it needs a
  `ControlTemplate` and that the template then has to handle focus, hover, pressed, and disabled itself.

```xml
<!-- A window -->
<Window x:Class="MyApp.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Style="{StaticResource App.Window}"
        Title="My App" Height="600" Width="900">
    <StackPanel Margin="{StaticResource App.Padding.Page}">
        <TextBlock Style="{StaticResource App.Text.Title}" Text="Recipes" />
        <TextBox Text="{Binding Name, UpdateSourceTrigger=PropertyChanged}"
                 Margin="{StaticResource App.Margin.Field}"
                 AutomationProperties.AutomationId="NameTextBox" />
        <TextBlock Style="{StaticResource App.Text.Caption}" Text="Shown in the recipe list" />
        <Button Style="{StaticResource App.Button.Primary}" Content="Save"
                Command="{Binding SaveCommand}" HorizontalAlignment="Right"
                AutomationProperties.AutomationId="SaveButton" />
    </StackPanel>
</Window>
```

## Light / dark switching

Only when the application needs it. The ViewModel side (`IThemeService`, `AppTheme`, the settings
ViewModel) is the same as in [theming.md](theming.md#light--dark-switching); the implementation in the View
layer replaces the colors dictionary. C# 5, so it compiles in env C:

```csharp
// Services/Ui/ThemeService.cs (View layer)
public sealed class ThemeService : IThemeService
{
    private static readonly Uri LightColors = new Uri("pack://application:,,,/Themes/Colors.Light.xaml");
    private static readonly Uri DarkColors = new Uri("pack://application:,,,/Themes/Colors.Dark.xaml");

    private AppTheme _current;

    public AppTheme Current
    {
        get { return _current; }
    }

    public void Apply(AppTheme theme)
    {
        bool dark = theme == AppTheme.Dark || (theme == AppTheme.System && WindowsUsesDarkApps());

        // The colors dictionary is the first merged dictionary of App.xaml (P1).
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary { Source = dark ? DarkColors : LightColors };
        _current = theme;
    }

    private static bool WindowsUsesDarkApps()
    {
        // Windows 10 and later; absent on older Windows, which means light.
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
        {
            object value = key == null ? null : key.GetValue("AppsUseLightTheme");
            return value is int && (int)value == 0;
        }
    }
}
```

- Every brush that must change is used with `DynamicResource` (P4); a `StaticResource` keeps the light
  color.
- The WPF default templates take system colors. A control reaches the dark theme only when its implicit
  style sets `Background`, `Foreground`, and `BorderBrush`, as the `TextBox` style above does (a `Menu`
  bar works the same way); repeat that for each control type the application uses. A control type with
  no such style stays light.
- Some default templates draw with fixed colors and ignore the setters: the `ComboBox` keeps its light
  button, and a light `Foreground` set on it makes the selected text unreadable on that button; scroll
  bars stay light. Tell the developer before promising a dark theme: a complete one needs templates for
  those controls (P3), or MaterialDesignThemes in env A/B.
- The saved choice is applied at startup, before the main window is shown.
- To follow later changes of the Windows setting, subscribe to `SystemEvents.UserPreferenceChanged` as
  `ThemeService` in [theming.md](theming.md#light--dark-switching) does.

## Review

Use the P ids above in the review format of [review-checklist.md](review-checklist.md). In env A/B, the
theme check ([theme-check.md](theme-check.md)) finds P2's color literals as MD-T3.

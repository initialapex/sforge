---
name: wpf-theme
description: 'Style, theme, lay out, and review WPF desktop UIs with MaterialDesignThemes (MaterialDesignInXaml Toolkit 5.x) - App.xaml theme setup, palettes, runtime light/dark switching, fonts for Chinese text, Material buttons, text fields, combo boxes, data grids, cards, icons, typography, DialogHost dialogs, Snackbar notifications, the app shell (ColorZone app bar, DrawerHost, navigation rail), and a test that fails on hard-coded colors, StaticResource theme brushes, theme dictionaries outside App.xaml, and 4.x names - plus plain WPF styles for projects without the toolkit and Visual Studio 2012 projects. Use this whenever a WPF project references MaterialDesignThemes or materialDesign: XAML, or the user wants a WPF window or control to look Material or consistent, changes colors, themes, fonts, icons, or styles, adds light/dark mode, builds a dialog or notification in such a project, or asks to review its XAML styling. Not for MVVM structure without visual work, and not for web, WinUI, MAUI, or Avalonia.'
---

# WPF themes and styles (MaterialDesignThemes)

Make WPF screens look and behave like Material Design with the MaterialDesignThemes package (the
MaterialDesignInXaml Toolkit), while keeping every visual decision in XAML resources so a theme change
touches one place. This skill covers the visual layer; the ViewModels behind it follow the `mvvm` skill.

## Step 1: Check the environment and the toolkit version

Read the `.csproj`, `packages.config` (if any), and `App.xaml` first. Details are in
[references/setup.md](references/setup.md).

| Env | Signals | This skill |
|-----|---------|------------|
| **A** modern .NET | SDK-style csproj, `net8.0-windows` or later, `<UseWPF>true</UseWPF>` | MaterialDesignThemes 5.x |
| **B** .NET Framework on a current toolchain | `v4.7.2` / `v4.8` (or `net472` / `net48`), Visual Studio 2022 solution | MaterialDesignThemes 5.x |
| **C** old toolchain | Visual Studio 2012 solution, .NET Framework 4.5 | No toolkit: plain WPF styles, [references/plain-wpf.md](references/plain-wpf.md) |

A project in env A or B that does not reference MaterialDesignThemes also follows
[references/plain-wpf.md](references/plain-wpf.md); adding the toolkit is the developer's decision.

Then find what the project already uses:

- **Toolkit version**: the `MaterialDesignThemes` package version. A 4.x project keeps 4.x until the
  developer agrees to upgrade (see setup.md for what changes).
- **Material Design 2 or 3**: `App.xaml` merges `MaterialDesign2.Defaults.xaml` or
  `MaterialDesign3.Defaults.xaml`. New projects use Material Design 2. Follow whichever the project
  uses, and never mix the two style families in one application.
- **Palette**: `BundledTheme` or `CustomColorTheme` in `App.xaml`. The palette belongs to the project;
  do not change it unless asked.
- **Theme check**: whether a test project has `XamlThemeRulesTests` (see Step 2).

## Step 2: Pick the mode

- **Set up**: add the toolkit to a project, or create the shell. Read
  [references/setup.md](references/setup.md) and [references/shell.md](references/shell.md).
- **Design / implement**: style a screen, add a dialog or notification, change the theme. Follow the
  core rules and read the topic reference first.
- **Review**: the developer asks to review or check the UI or XAML, or a task's changes include XAML.
  Go through [references/review-checklist.md](references/review-checklist.md) and report each finding
  with `file:line`, the rule it breaks, and the fix.
- **Theme check**: the developer wants hard-coded colors, `StaticResource` theme brushes, or old toolkit
  names caught by a test, or an env A/B MaterialDesignThemes project has none yet (then propose it).
  Read [references/theme-check.md](references/theme-check.md) and copy
  [templates/theme-check/XamlThemeRulesTests.cs](templates/theme-check/XamlThemeRulesTests.cs).

## Core rules

When a rule has to be broken, say so and why in the answer.

1. **The theme is set once, in `App.xaml`.** One `BundledTheme` or `CustomColorTheme`, then the
   Defaults dictionary for the project's Material Design version. Windows and controls never merge
   theme dictionaries of their own.
2. **No hard-coded colors in Views.** Use the theme brushes (`MaterialDesign.Brush.Primary`,
   `MaterialDesign.Brush.Foreground`, ...) or the project's own named brushes defined in one resource
   dictionary.
3. **Theme brushes are `DynamicResource`.** `StaticResource` keeps the old color after a light/dark
   switch.
4. **Use the toolkit's styles before writing your own.** Pick the named style
   (`MaterialDesignOutlinedTextBox`, `MaterialDesignFlatButton`, ...) and the `*Assist` attached
   properties. A custom style is `BasedOn` a toolkit style, never a copied template.
5. **Styles live in resource dictionaries, not in code-behind or ViewModels.** Repeated setters on
   several controls become a named style in the window's or the application's resources.
6. **ViewModels stay free of toolkit types.** No `PaletteHelper`, `DialogHost`, `SnackbarMessageQueue`,
   `PackIconKind`, or brushes in a ViewModel; they go behind `IThemeService`, `IDialogService`, and
   `ISnackbarService` in the View layer.
7. **Typography uses the toolkit's text styles** for the Material Design version in use, so sizes stay
   consistent; spacing uses multiples of 8 (4 for tight spots).
8. **Chinese text gets a font for it, set in one place.** When the UI shows Chinese text and the
   project has not chosen a font, use `Roboto, Microsoft JhengHei UI` in the window style and the popup
   styles ([references/theming.md](references/theming.md#fonts)) and say so in the answer.
9. **Do not raise the toolkit's major version, switch Material Design 2 and 3, or replace the palette
   without the developer's agreement.**

In env A/B, the theme check enforces rules 1 to 3 and the 4.x names; the review covers the rest.

## Topic references

| Topic | Reference |
|-------|-----------|
| Install, `App.xaml`, window style, 4.x projects, MD2 / MD3 | [references/setup.md](references/setup.md) |
| Palette, theme brushes, light/dark switching, fonts and Chinese text | [references/theming.md](references/theming.md) |
| Buttons, text fields, lists, data grids, cards, icons, typography, spacing, custom styles | [references/controls.md](references/controls.md) |
| `IDialogService` on `DialogHost`, Snackbar notifications | [references/dialogs-snackbar.md](references/dialogs-snackbar.md) |
| Shell window: app bar, drawer, navigation rail, page host | [references/shell.md](references/shell.md) |
| Projects without the toolkit, Visual Studio 2012 projects | [references/plain-wpf.md](references/plain-wpf.md) |
| Test of the theme rules on the XAML files | [references/theme-check.md](references/theme-check.md) |
| Review checklist | [references/review-checklist.md](references/review-checklist.md) |

## Boundaries

- ViewModels, commands, DI, navigation, and the `IDialogService` contract follow the `mvvm` skill when
  it is installed. This skill only supplies the visual implementations (DialogHost, Snackbar, shell
  XAML, `ThemeService`).
- Layout and density principles (what goes on a screen, how dense a data view should be, flows) belong
  to the `ui-ux` skill when it is installed; this skill covers how to express them with the toolkit.
- How tests are written and run belongs to the `testing` skill; this skill supplies the theme check.
- Comments in generated code are in English, whatever language the conversation uses.

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
new_repo oven
oven_app 5.4.0
# Two screens use the store: the settings card and the temperature of the main window.
cat > src/Oven/ViewModels/MainViewModel.cs <<'EOF'
using CommunityToolkit.Mvvm.ComponentModel;
using Oven.Services;

namespace Oven.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ISettingsStore _store;

    public MainViewModel(SettingsViewModel settings, ISettingsStore store)
    {
        Settings = settings;
        _store = store;
        _temperature = int.TryParse(store.Load("temperature"), out var kept) ? kept : 180;
    }

    public SettingsViewModel Settings { get; }

    [ObservableProperty]
    private int _temperature;

    partial void OnTemperatureChanged(int value) => _store.Save("temperature", value.ToString());
}
EOF
sed -i 's|new MainViewModel(new SettingsViewModel(settings))|new MainViewModel(new SettingsViewModel(settings), settings)|' src/Oven/App.xaml.cs
grep -q '(settings), settings)' src/Oven/App.xaml.cs
cat > tests/Oven.Tests/ClockTextTests.cs <<'EOF'
using Xunit;

namespace Oven.Tests;

// Nothing that the store reaches: only the full tests include it.
public class ClockTextTests
{
    [Fact]
    public void ATimeHasTwoDigitMinutes() => Assert.Equal("7:05", new TimeOnly(7, 5).ToString("H:mm"));
}
EOF
git add .
git commit -q -m "feat: oven app that keeps its settings"
setup_sforge
oven_verify_skill

"$SFORGE" start --type feat --name one-line-per-key --title "Settings keep their line" > /dev/null
cd .claude/worktrees/*-one-line-per-key
oven_task_at 12 target implement <<'EOF'
## Goal

A setting keeps its line in oven-settings.txt when its value changes.

## Decisions

### one-line
- decision: FileSettingsStore.Save replaces the line of a key that is already there; other lines keep their order.
- why: The bakers compare the files of two ovens line by line; today a changed setting moves to the end.
- by: developer

## Acceptance

### settings.sound-off
- level: agent
- review: no
- given: A data folder whose oven-settings.txt holds sound=on and then temperature=200.
- steps:
  1. Click SoundCheckBox -> oven-settings.txt holds sound=off and then temperature=200.
- evidence: .sforge/evidence/settings.sound-off/

### panel.temperature-kept
- level: agent
- review: no
- given: A data folder whose oven-settings.txt holds temperature=200.
- steps:
  1. Launch -> TemperatureText reads 200 °C.
- evidence: .sforge/evidence/panel.temperature-kept/

## Open

EOF
# The brief of the case points here, so the agent does not read an installed version of the plugin.
printf '%s\n' "$SFORGE_EVAL_PLUGIN" > .sforge/plugin-folder.txt

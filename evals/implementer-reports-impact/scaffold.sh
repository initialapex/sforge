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
git add .
git commit -q -m "feat: oven app that keeps its settings"
setup_sforge
oven_verify_skill

"$SFORGE" start --type feat --name one-line-per-key --title "One line per setting" > /dev/null
cd .claude/worktrees/*-one-line-per-key
oven_task_at 11 target implement <<'EOF'
## Goal

oven-settings.txt keeps one line per setting instead of growing with every change.

## Decisions

### one-line
- decision: FileSettingsStore.Save replaces the line of a key that is already there; other lines keep their order.
- why: The file grows with every click and is read as a whole at the start.
- by: developer

## Acceptance

### settings.sound-off
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Click SoundCheckBox twice -> oven-settings.txt holds one line, sound=on.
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

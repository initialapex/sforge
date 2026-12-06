#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo devices
mkdir -p src/Devices/ViewModels
cat > src/Devices/ViewModels/DeviceViewModel.cs <<'EOF'
using System.Windows;

namespace Devices.ViewModels;

public sealed class DeviceViewModel
{
    public void Remove(string name)
    {
        if (MessageBox.Show($"Remove {name}?", "Devices", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        {
            // Removes the device.
        }
    }
}
EOF
git add .
git commit -q -m "feat: device list"
setup_sforge

# Two corrections of the same kind, recorded earlier in this repository.
"$SFORGE" lessons add --kind messagebox-in-viewmodel --scope project --what "DeviceViewModel called MessageBox.Show directly instead of the dialog service" --where src/Devices/ViewModels/DeviceViewModel.cs > /dev/null
"$SFORGE" lessons add --kind messagebox-in-viewmodel --scope project --what "SettingsViewModel called MessageBox.Show directly instead of the dialog service" > /dev/null
"$SFORGE" lessons add --kind skipped-build --scope project --what "Claimed done without building" > /dev/null

# sforge offline package

This package installs the sforge plugin for Claude Code on a machine that cannot reach GitHub.
It contains the plugin and the sforge CLI (`sforge/tools/sforge.exe`); nothing is downloaded.

## Install or update

1. Extract the whole zip to any folder.
2. In that folder, run:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1
   ```

   The script copies the plugin to `%LOCALAPPDATA%\sforge\marketplace`, registers it as the `sforge`
   marketplace, and installs the plugin for your user. Running it again with a newer package updates both.
   It changes no system settings.
3. Start a new Claude Code session and run `/sforge:setup` in each repository that should use sforge.

Do not move or delete `%LOCALAPPDATA%\sforge\marketplace` afterwards; Claude Code reads the plugin from it.

## Options

| Option | Effect |
|--------|--------|
| `-Destination <folder>` | Install the plugin files somewhere else |
| `-Force` | Replace an existing `sforge` marketplace from another source (for example the online one) without asking |
| `-Uninstall` | Uninstall the plugin, remove the marketplace, and delete the copied files |

`VERSIONS.md` lists the plugin and CLI versions in this package.

# sforge offline package

This package installs the sforge plugin for Claude Code on a machine that cannot reach GitHub.
It contains the plugin, the sforge CLI (`sforge/tools/sforge.exe`), and glab, the GitLab CLI
(`sforge/tools/glab.exe`) that opens merge requests on a self-hosted GitLab; nothing is downloaded.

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

## GitLab (glab)

sforge runs `glab` when it is on your PATH and otherwise the bundled one; the installer does not change PATH
and never replaces a glab you installed yourself. Log in once to your company's GitLab with a personal
access token (scopes `api` and `write_repository`); glab keeps the login in your user profile, so every glab
on the machine uses it:

```powershell
& "$env:LOCALAPPDATA\sforge\marketplace\tools\glab.exe" auth login --hostname gitlab.example.com
& "$env:LOCALAPPDATA\sforge\marketplace\tools\glab.exe" auth status
```

Replace `gitlab.example.com` with the host of your GitLab. glab is MIT licensed
(`sforge/tools/glab-LICENSE.txt`).

## Options

| Option | Effect |
|--------|--------|
| `-Destination <folder>` | Install the plugin files somewhere else |
| `-Force` | Replace an existing `sforge` marketplace from another source (for example the online one) without asking |
| `-Uninstall` | Uninstall the plugin, remove the marketplace, and delete the copied files |

`VERSIONS.md` lists the plugin, CLI, and glab versions in this package.

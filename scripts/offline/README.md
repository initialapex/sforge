# sforge offline package

This package installs the sforge plugin for Claude Code on a machine that cannot reach GitHub.
It contains the plugin, the sforge CLI (`sforge/tools/sforge.exe`), and glab, the GitLab CLI
(`sforge/tools/glab.exe`) that opens merge requests on a self-hosted GitLab, and three companion plugins of
third-party skills (`sforge/plugins/`); nothing is downloaded.

## Install or update

1. Extract the whole zip to any folder.
2. In that folder, run:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1
   ```

   The script copies the plugin to `%LOCALAPPDATA%\sforge\marketplace`, registers it as the `sforge`
   marketplace, and installs the plugin and the companion plugins for your user. Running it again with a
   newer package updates all of them. It changes no system settings.
3. Start a new Claude Code session and run `/sforge:setup` in each repository that should use sforge.

Do not move or delete `%LOCALAPPDATA%\sforge\marketplace` afterwards; Claude Code reads the plugin from it.

## Companion plugins

The companion plugins hold skills of other repositories, unchanged, at the commit listed in `VERSIONS.md`.
They have the same names as when installed online:

| Plugin | Skills | License |
|--------|--------|---------|
| `sforge-skill-dev` | `sforge-skill-dev:skill-creator` | Apache-2.0 (`LICENSE.txt` in the skill folder) |
| `sforge-web` | `sforge-web:frontend-design`, `sforge-web:webapp-testing` | Apache-2.0 (`LICENSE.txt` in each skill folder) |
| `sforge-ui` | `sforge-ui:extract-taste`, `sforge-ui:baseline-ui`, `sforge-ui:fixing-accessibility` | MIT (`LICENSE` in each skill folder) |

If the same skills are installed from another marketplace as well, uninstall that copy so that each skill is
listed once. `sforge/THIRD_PARTY_NOTICES.md` names the source of each.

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
| `-Uninstall` | Uninstall the plugins, remove the marketplace, and delete the copied files |

`VERSIONS.md` lists the plugin, CLI, glab, and companion versions in this package.

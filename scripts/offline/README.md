# sforge offline package

This package installs the sforge plugin for Claude Code on a machine that cannot reach GitHub.
It contains the plugin, the sforge CLI (`sforge/tools/sforge.exe`), and glab, the GitLab CLI
(`sforge/tools/glab.exe`) that opens merge requests on a self-hosted GitLab, three companion plugins of
third-party skills (`sforge/plugins/`), and the sforge app (`app/`); nothing is downloaded.

## Install or update

1. Extract the whole zip to any folder.
2. In that folder, run:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1
   ```

   The script copies the plugin to `%USERPROFILE%\.sforge\marketplace`, registers it as the `sforge`
   marketplace, and installs the plugin and the companion plugins for your user. It installs the app into
   `%USERPROFILE%\.sforge\app\versions\<version>` and adds a Start menu shortcut named sforge. Running it
   again with a newer package updates all of them; an older app version is removed once it is not running.
   It changes no system settings.
3. Start a new Claude Code session and run `/sforge:setup` in each repository that should use sforge.
4. Open the app from the Start menu, or run `/sforge:app` in a repository to open it there.

The app needs the WebView2 runtime, which Windows 11 includes; the installer warns when it is missing (the app
then starts, but its HTML views stay empty).

Do not move or delete `%USERPROFILE%\.sforge\marketplace` afterwards; Claude Code reads the plugin from it.

An earlier package installed the plugin under `%LOCALAPPDATA%\sforge\marketplace`. Running this package's
`Install.ps1` moves that install to the new folder without asking. The folder is outside AppData because the
Claude desktop app keeps its own copy of anything a session writes under AppData: a copy a terminal never sees.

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
on the machine uses it. Run these in your own PowerShell window, not from a Claude Code session in the desktop
app: glab keeps the login under `%LOCALAPPDATA%\glab-cli`, and a login made from the app lands in the app's own
copy, so glab in a terminal stays logged out. A login made in a terminal is seen by the app too.

```powershell
& "$env:USERPROFILE\.sforge\marketplace\tools\glab.exe" auth login --hostname gitlab.example.com
& "$env:USERPROFILE\.sforge\marketplace\tools\glab.exe" auth status
```

Replace `gitlab.example.com` with the host of your GitLab. glab is MIT licensed
(`sforge/tools/glab-LICENSE.txt`).

## Options

| Option | Effect |
|--------|--------|
| `-Destination <folder>` | Install the plugin files somewhere else |
| `-Force` | Replace an existing `sforge` marketplace from another source (for example the online one) without asking |
| `-SkipApp` | Do not install the app |
| `-Uninstall` | Uninstall the plugins, remove the marketplace, delete the copied files, and remove the app and its shortcut. The app's data (`%USERPROFILE%\.sforge\app` outside `versions`) stays; the script prints its path |

`VERSIONS.md` lists the plugin, CLI, glab, app, and companion versions in this package.

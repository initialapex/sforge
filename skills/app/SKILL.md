---
name: app
description: "Open the current repository in the sforge desktop app (Windows), installing the app version this plugin pins when it is missing, or update or remove the app. Use when the developer asks to open, start, launch, install, update, or uninstall the sforge app, the desktop app, or the GUI, or wants to see the workshops, what waits for them, or a task's spec in the app."
argument-hint: "[--uninstall]"
---

# The sforge app

The plugin folder is two levels above this skill's folder. Its `tools/sforge-app.json` pins the app version and
the SHA256 of its release zip. The app lives in `%USERPROFILE%\.sforge\app\versions\<version>\`, with a Start menu
shortcut named sforge; its data (recordings, the WebView2 cache) is in `%USERPROFILE%\.sforge\app` beside
`versions\`.

## Open (no arguments)

1. Run from the repository (any of its worktrees):
   ```
   powershell -NoProfile -ExecutionPolicy Bypass -File "<plugin>/tools/Open-SforgeApp.ps1"
   ```
   That is the form for the Bash tool; in the PowerShell tool it is `& "<plugin>\tools\Open-SforgeApp.ps1"`. When the
   host refuses one form, try the other once, unless the refusal says that the developer declined or that a rule or a hook
   forbids it. Refused in both: report the exact refusal text and stop.
   It opens the repository's main checkout, also from a task worktree. When the pinned version is missing, it
   installs it first: a plugin installed from GitHub downloads and checks the zip; a plugin from the offline package
   never downloads, and starts another installed version or exits 1 when there is none.
2. Report its output as it is: the version started and the folder, or why nothing was started. When it says the
   plugin comes from the offline package, the developer runs `Install.ps1` of the offline package in their own
   PowerShell; do not look for another way to get the app.
3. The app checks the sforge CLI and Claude Code itself on start; do not check them here.

## Update or reinstall

Run `<plugin>/tools/Install-SforgeApp.ps1` the same way. It keeps a matching install, repairs the shortcut, and
removes old versions that are not in use. An error that names two hashes means the zip is not the pinned one:
report it, and install nothing by hand.

## `--uninstall`

Run `Install-SforgeApp.ps1 -Uninstall`. It removes every installed version and the shortcut and keeps the data
folder; report the path it prints, which the developer deletes by hand to remove the data too. To remove the plugin and the app of an offline install together, the developer runs the package's
`Install.ps1 -Uninstall`.

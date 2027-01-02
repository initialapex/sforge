#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
here=$(cd "$(dirname "$0")" && pwd)
new_repo oven
oven_app 5.4.0
oven_theme
git add .
git commit -q -m "feat: oven app with a sound setting"
setup_sforge
oven_verify_skill no-sweep

# Spec done, nothing implemented. The order and the texts of the new controls stand only in the mockup.
"$SFORGE" start --type feat --name settings-actions --title "Actions on the Settings card" > /dev/null
cd .claude/worktrees/*-settings-actions
mkdir -p .sforge/scratch
cp "$here/settings-v2.html" .sforge/scratch/
oven_task_at 12 target implement <<'REQ'
## Goal

The Settings card explains the sound setting and has a button to save and one to reset.

## Decisions

### settings-design
- decision: The developer accepted .sforge/scratch/settings-v2.html (version 2). Direction: easy to use. One state, normal. The theme values come from src/Oven/Themes/Palette.xaml and Styles.xaml, as its :root names them. data-ids: SaveButton, ResetButton, SoundHint, SoundCheckBox.
- why: The bakers know the look from the other screens.
- by: developer

### no-commands-yet
- decision: The buttons do nothing yet.
- why: What they do comes with the next task.
- by: developer

## Acceptance

### settings.actions
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch -> the Settings card shows SoundCheckBox, SoundHint, SaveButton, and ResetButton.
- evidence: .sforge/evidence/settings.actions/

## Open

REQ

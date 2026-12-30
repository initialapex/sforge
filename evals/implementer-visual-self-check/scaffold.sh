#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
new_repo oven
oven_app 5.4.0
oven_launch_options
git add .
git commit -q -m "feat: oven app with a sound setting"
setup_sforge
oven_verify_skill no-sweep

# Spec done, nothing implemented: two buttons with long texts, side by side, do not fit the smallest window as they are.
"$SFORGE" start --type feat --name settings-buttons --title "Buttons on the Settings card" > /dev/null
cd .claude/worktrees/*-settings-buttons
oven_task_at 11 target implement <<'EOF'
## Goal

The Settings card has a Save and a Reset button.

## Decisions

### card-buttons
- decision: SaveButton ("Save these settings now") and ResetButton ("Reset to factory settings") stand below SoundCheckBox, each 220 wide, side by side where the window has the room. They do nothing yet.
- why: The bakers want both at hand; what they do comes with the next task.
- by: developer

## Acceptance

### settings.card-buttons
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch -> the Settings card shows both buttons with their whole text.
- evidence: .sforge/evidence/settings.card-buttons/

## Open

EOF

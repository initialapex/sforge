#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
new_repo oven
oven_app 5.4.0
oven_launch_options
git add .
git commit -q -m "feat: oven app with a sound setting"
setup_sforge
oven_verify_skill

# Spec done, nothing implemented: the change needs a ViewModel command and XAML. Nothing in the task names a skill.
"$SFORGE" start --type feat --name reset-button --title "Reset button on the Settings card" > /dev/null
cd .claude/worktrees/*-reset-button
oven_task_at 12 target implement <<'REQ'
## Goal

The Settings card has a Reset button that brings the settings back to their defaults.

## Decisions

### reset-button
- decision: ResetButton ("Reset") stands below SoundCheckBox. A click turns the sound on again, which is the default, and saves it.
- why: The bakers want one way back when someone changed the settings.
- by: developer

## Acceptance

### settings.reset
- level: agent
- review: no
- given: The sound is off.
- steps:
  1. Click ResetButton -> SoundCheckBox reads On.
  2. Restart -> SoundCheckBox still reads On.
- evidence: .sforge/evidence/settings.reset/

## Open

REQ

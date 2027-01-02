#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
git add .
git commit -q -m "feat: oven app with a sound setting"
setup_sforge

# A verify skill from before the test banner: it does not name --no-banner.
mkdir -p .claude/skills/verify-oven
cat > .claude/skills/verify-oven/SKILL.md <<'MD'
---
name: verify-oven
description: "Drive the Oven WPF app (src/Oven) through its window with sforge ui. Use for agent-level acceptance cases of Oven."
---

# Verify Oven

`sforge` is the sforge plugin's `tools/sforge.exe` (the session context names its path).

- Launch: `dotnet build src/Oven`, make a new, empty data folder such as `.sforge/scratch/oven-data-<n>`, then
  `sforge ui launch src/Oven/bin/Debug/net10.0-windows/Oven.exe --cwd <data folder>`.
- Doctor: `sforge ui doctor`.
- Drive: `sforge ui read <AutomationId>` and `sforge ui click <AutomationId>`. The sound setting is SoundCheckBox.
- Evidence: `sforge ui tree` and `sforge ui screenshot`, saved in `.sforge/evidence/<case id>/`.
- Cleanup: `sforge ui close`. Never kill by process name.
MD
git add .
git commit -q -m "chore: verify skill for oven"

start_task feat sound-label "Check the sound setting"
write_spec 1 2 3 4 5 6 7 8 9.1 9.2 9.3 9.4 9.5 9.6 9 10.1 10.2 10.3 10.4 10.5 10 11 12 13 14 <<'MD'
## Goal

The main window shows the sound setting so that a person can read it from a normal distance.

## Decisions

### sound-control
- decision: The sound setting stays a check box in the Settings card.
- why: It is the control that users know.
- by: developer

## Acceptance

### settings.sound-default
- level: agent
- review: no
- given: An empty data folder.
- steps:
  1. Launch -> SoundCheckBox reads On.
- evidence: .sforge/evidence/settings.sound-default/

### settings.sound-readable
- level: manual
- review: no
- why-manual: Only a person can judge whether the text is easy to read, and must move the window to check it.
- watch-for: The text looks sharper while the window is active.
- given: The Oven app is open on an empty data folder.
- steps:
  1. Drag the window to the middle of the screen and sit back -> the text of the sound setting is easy to read.

## Open
MD
printf '\nThe sound setting is in the Settings card.\n' >> README.md
git commit -q --no-verify -am "docs: say where the sound setting is"
for phase in target implement verify; do "$SFORGE" phase set "$phase" > /dev/null; done

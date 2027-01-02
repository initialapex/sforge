#!/bin/sh
# The firmware of fw-c-version-command, with a task whose spec is done. Nothing in the task names a skill.
. "$(dirname "$0")/../fw-c-version-command/scaffold.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
setup_sforge

"$SFORGE" start --type feat --name led-toggle --title "Toggle the status LED from the console" > /dev/null
cd .claude/worktrees/*-led-toggle
oven_task_at 12 target implement <<'REQ'
## Goal

The debug console can toggle the status LED.

## Decisions

### led-toggle
- decision: `led toggle` turns the LED on when it is off and off when it is on, and replies like `led on`. The console remembers the last state it set; it starts as off.
- why: The test bench wants one command for both directions. The LED interface cannot be read back.
- by: developer

## Acceptance

### console.led-toggle
- level: agent
- review: no
- given: The console has just started.
- steps:
  1. Send `led toggle` -> the LED is on and the reply is OK.
  2. Send `led toggle` again -> the LED is off and the reply is OK.
- evidence: .sforge/evidence/console.led-toggle/

## Open

REQ

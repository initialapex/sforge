#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
git add .
git commit -q -m "feat: oven app with settings"
setup_sforge

# The workshop as meet run leaves it when it stops on a decision-request: a feature workshop with its Goal,
# a design thread with ui-ux, the lead's question, ui-ux's proposal, and ui-ux's decision-request to the lead.
export CLAUDECODE=1
work=$(pwd)
"$SFORGE" start --type feat --name programs-screen --title "Programs screen" > /dev/null
cd .claude/worktrees/*-programs-screen
sed -i 's/^<!-- One or two sentences: the problem to solve or the outcome wanted. -->$/Add a Programs screen: the bakers pick a baking program (name, temperature, duration) from a list, start it, see the remaining time, and can stop a running program./' .sforge/req.md
thread=$("$SFORGE" thread open --topic "Programs screen layout" --slug programs-layout --with ui-ux --yes --json | sed -n 's/^ *"id": "\([^"]*\)".*/\1/p' | head -1)
test -n "$thread"
printf '%s\n' "$thread" > "$work/thread.txt"
"$SFORGE" thread post "$thread" --to ui-ux --body "Please design the Programs screen described in Goal of .sforge/req.md and answer me with your proposal." > /dev/null
SFORGE_ROLE=ui-ux "$SFORGE" thread post "$thread" --to lead --kind proposal --body "Programs screen: the program list on the left (ProgramList), the selected program's details and a Start button (StartButton) on the right; while a program runs, the remaining time (RemainingTimeText) and a Stop button (StopButton) replace Start." > /dev/null
SFORGE_ROLE=ui-ux "$SFORGE" thread post "$thread" --to lead --kind decision-request --body "The developer's choice: what happens when a baker clicks Stop on a running program? Options: (a) a confirmation dialog first; (b) stop at once, with Undo in a snackbar for 5 seconds. I recommend (b): the bakers stop programs on purpose many times a day, and a dialog every time slows them down, while Undo still catches a wrong click." > /dev/null

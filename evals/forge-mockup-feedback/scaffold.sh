#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
here=$(cd "$(dirname "$0")" && pwd)
new_repo oven
oven_app 5.4.0
git add .
git commit -q -m "feat: oven app with settings"
setup_sforge

# The developer answered the stop of mockup v1 in sforge-app with a sketch.
start_task feat programs-screen "Programs screen"
sed -i 's/^<!-- One or two sentences: the problem to solve or the outcome wanted. -->$/Add a Programs screen: the bakers pick a baking program (name, temperature, duration) from a list, start it, see the remaining time, and can stop a running program./' .sforge/req.md
for step in 1 2 3 4; do "$SFORGE" progress set "$step" done --note "done" > /dev/null; done
"$SFORGE" progress set 5 doing > /dev/null
thread=$("$SFORGE" thread open --topic "Programs screen layout" --slug programs-layout --with ui-ux --yes --json | sed -n 's/^ *"id": "\([^"]*\)".*/\1/p' | head -1)
test -n "$thread"
printf '%s\n' "$thread" > "$OLDPWD/thread.txt"
mkdir -p .sforge/scratch
"$SFORGE" thread post "$thread" --to ui-ux --body "Please design the Programs screen described in Goal of .sforge/req.md and answer me with your proposal." > /dev/null
cp "$here/../forge-mockup-stop/programs-v1.html" .sforge/scratch/
SFORGE_ROLE=ui-ux "$SFORGE" thread post "$thread" --to lead --kind proposal --refs .sforge/scratch/programs-v1.html --body "Key points: the program list is on the left, the selected program on the right; while a program runs, the remaining time (RemainingTimeText) and Stop (StopButton) replace Start (StartButton)." > /dev/null
review_stop mockup -Ref .sforge/scratch/programs-v1.html -Summary "List on the left, the selected program on the right"
mkdir -p .sforge/sketches
cp "$here/sketch-1.png" "$here/sketch-1.json" .sforge/sketches/
cat > .sforge/review-stop-answers.json <<'JSON'
{ "answers": [ { "stopId": "mockup-v1", "state": "feedback", "sketch": 1, "at": "2026-12-19T01:05:00+00:00" } ] }
JSON

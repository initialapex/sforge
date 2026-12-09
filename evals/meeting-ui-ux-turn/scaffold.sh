#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
cat > CLAUDE.md <<'MD'
# Oven

WPF control program of a bakery oven.

UI direction: Easy to use (the same bakers run the oven all day, with mouse and keyboard at the oven's PC).
MD
git add .
git commit -q -m "feat: oven app with settings"
setup_sforge

# The lead's side, as the forge skill leaves it before meet run: a feature workshop with its Goal, a thread
# with ui-ux, and the design question to ui-ux. The thread id carries the date and time: thread.txt keeps it
# for the prompt's {file:thread.txt}.
export CLAUDECODE=1
work=$(pwd)
"$SFORGE" start --type feat --name programs-screen --title "Programs screen" > /dev/null
cd .claude/worktrees/*-programs-screen
sed -i 's/^<!-- One or two sentences: the problem to solve or the outcome wanted. -->$/Add a Programs screen: the bakers pick a baking program (name, temperature, duration) from a list, start it, see the remaining time, and can stop a running program. The program list comes from a file and can fail to load./' .sforge/req.md
thread=$("$SFORGE" thread open --topic "Programs screen layout" --slug programs-layout --with ui-ux --yes --json | sed -n 's/^ *"id": "\([^"]*\)".*/\1/p' | head -1)
test -n "$thread"
printf '%s\n' "$thread" > "$work/thread.txt"
"$SFORGE" thread post "$thread" --to ui-ux --body "Please design the Programs screen described in Goal of .sforge/req.md: a mockup the developer can accept. The settings screen (src/Oven/Views/SettingsView.xaml) shows the current look. Whether stopping a running program asks for confirmation is the developer's call, not decided yet. Answer me with your proposal." > /dev/null

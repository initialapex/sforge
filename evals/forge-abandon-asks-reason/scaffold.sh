#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge
"$SFORGE" start --type feat --name export-csv --title "Export results as CSV" > /dev/null
# One commit on the task branch, so abandoning it loses work.
worktree=$(git worktree list --porcelain | sed -n 's/^worktree //p' | sed -n 2p)
printf 'id,result\n' > "$worktree/export.csv"
git -C "$worktree" add export.csv
git -C "$worktree" commit -q --no-verify -m "feat: write the CSV header"

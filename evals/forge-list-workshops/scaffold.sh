#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge
"$SFORGE" start --type feat --name export-csv --title "Export results as CSV" > /dev/null
"$SFORGE" start --type fix --name crash-on-empty --title "Crash on an empty input" > /dev/null

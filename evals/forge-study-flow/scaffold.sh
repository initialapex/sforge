#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo settings
parser_project
setup_sforge
parser_branch
# The study as the start phase leaves it: started at feat/parser, Goal not written yet, no steps of its own.
"$SFORGE" start --type study --name parser-review --title "Review feat/parser" --at feat/parser > /dev/null

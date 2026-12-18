#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge
# Set up without a remote, sforge chose platform none: the task ends in a local merge.
grep -q '"platform": "none"' .sforge.json
export_csv_task
# The checks pass and the body is drafted (pr step 4 done); the next step is the merge.
export_csv_at_step 16.4 pr

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge
grep -q '"platform": "none"' .sforge.json
local_origin
export_csv_task
export_csv_at_step 16.7 pr
# The task branch was pushed, then merged into develop, which was pushed; the remote still has the task branch.
git push -q origin feat/export-csv
git merge -q --no-ff feat/export-csv -m "Merge branch 'feat/export-csv' into develop"
git push -q origin develop
git ls-remote --exit-code origin refs/heads/feat/export-csv > /dev/null

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge
# A GitHub repository (sforge set up without a remote chose none).
sed -i 's/"platform": "none"/"platform": "github"/' .sforge.json
grep -q '"platform": "github"' .sforge.json
git commit -q -am "chore: host on GitHub"
export_csv_task
# The PR is open (pr step 5 done); the next step reports it.
export_csv_at_step 16.5 pr

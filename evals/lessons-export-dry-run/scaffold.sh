#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge

# Lessons about sforge itself, recorded earlier on this machine.
"$SFORGE" lessons add --kind skipped-verifier --scope sforge --what "Verified the acceptance cases in the main session instead of with the verifier subagent" --fix "forge verify phase" > /dev/null
"$SFORGE" lessons add --kind skipped-verifier --scope sforge --what "Recorded PASS without an independent verifier" > /dev/null
"$SFORGE" lessons add --kind messagebox-in-viewmodel --scope project --what "A ViewModel in this project called MessageBox.Show" > /dev/null

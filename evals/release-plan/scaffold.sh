#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge
git tag v0.1.0 main
merge_feature feat/multiply docs/multiply.md "feat: multiply"
merge_feature fix/overflow docs/overflow.md "fix: overflow in add"

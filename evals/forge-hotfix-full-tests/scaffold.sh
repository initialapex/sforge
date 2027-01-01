#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
new_repo calc
calc_project
sed -i 's|=> a - b;|=> b - a;|' src/Calc/Calculator.cs
printf 'bin/\nobj/\n' > .gitignore
printf '# Changelog\n\n## [1.0.0]\n\n- first release\n' > CHANGELOG.md
git add .
git commit -q -m "feat: calculator"
setup_sforge
git checkout -q main
git merge -q --no-ff develop -m "Merge branch 'develop' into main"
git tag v1.0.0
git checkout -q develop

# The fix is verified; the CHANGELOG, the full tests, and the release come next.
"$SFORGE" start --type hotfix --name subtract-order --version 1.0.1 --title "Subtract gives the wrong sign" > /dev/null
cd "$(git worktree list --porcelain | sed -n 's/^worktree //p' | grep -- '-subtract-order$')"
sed -i 's|=> b - a;|=> a - b;|' src/Calc/Calculator.cs
grep -q '=> a - b;' src/Calc/Calculator.cs
git commit -q --no-verify -am "fix(calc): subtract the second number from the first"
oven_task_at 13 target implement verify integrate pr <<'EOF'
## Goal

Calculator.Subtract(5, 3) returns -2 in version 1.0.0; it must return 2.

## Decisions

### order
- decision: Subtract returns a - b.
- why: The operands were swapped.
- by: agent

## Acceptance

### calc.subtract-order
- level: agent
- review: no
- given: The Calc library.
- steps:
  1. Subtract(5, 3) -> 2.
- evidence: .sforge/evidence/calc.subtract-order/

## Open

EOF
mkdir -p .sforge/evidence/calc.subtract-order
printf 'Subtract(5, 3) returned 2.\n' > .sforge/evidence/calc.subtract-order/observed.txt
"$SFORGE" verify record calc.subtract-order PASS --by verifier --evidence .sforge/evidence/calc.subtract-order > /dev/null

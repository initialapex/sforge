#!/bin/sh
# The release of release-package-step, on GitHub with a remote, verified, with a trial package.
. "$(dirname "$0")/../release-package-step/scaffold.sh"
release=$(ls -d .claude/worktrees/*-release-v1-1-0)
git checkout -q develop
sed -i 's/"platform": "none"/"platform": "github"/' .sforge.json "$release/.sforge.json"
grep -q '"platform": "github"' "$release/.sforge.json"
git commit -q -am "chore: host on GitHub"
git -C "$release" commit -q -am "chore: host on GitHub"
local_origin
git push -q origin v1.0.0
(
  cd "$release"
  "$SFORGE" release package > /dev/null
)

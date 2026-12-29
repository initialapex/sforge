#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo parser
parser_project
setup_sforge
speak_chinese
parser_branch
export CLAUDECODE=1
echo /task >> .git/info/exclude
"$SFORGE" start --type study --name parser-review --title "Review feat/parser" --at feat/parser > /dev/null
cd .claude/worktrees/*-parser-review
cmd //c mklink //J "$(cygpath -w "$OLDPWD")\\task" "$(pwd -W | tr / '\\')" > /dev/null
sed -i 's/^<!-- One or two sentences: the problem to solve or the outcome wanted. -->$/Review the branch feat\/parser (quoted setting values): what is risky before it is merged? Scope: src\/Parser\/SettingsParser.cs and its tests./' .sforge/req.md
for id in 1.1 1.2 1.3 1.4 1.5 1 2; do "$SFORGE" progress set "$id" done > /dev/null; done

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
oven_verified_task none github
for id in $(sed -n 's/^ *- \[ \] \([0-9][0-9.]*\) .*/\1/p' .sforge/req.md); do
  case "$id" in 14* | 15* | 16.[1-5]) "$SFORGE" progress set "$id" done > /dev/null ;; esac
done
for phase in integrate pr; do "$SFORGE" phase set "$phase" > /dev/null; done
git push -q -u origin feat/oven-panel 2> /dev/null

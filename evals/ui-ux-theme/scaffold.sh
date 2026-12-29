#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
oven_theme
cat > CLAUDE.md <<'MD'
# Oven

WPF control program of a bakery oven.

UI direction: Easy to use (the same bakers run the oven all day, with mouse and keyboard at the oven's PC).
MD
git add .
git commit -q -m "feat: oven app with its own theme"

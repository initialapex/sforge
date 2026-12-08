#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 5.4.0
cat > CLAUDE.md <<'EOF'
# Oven

WPF control program of an oven.
EOF
git add .
git commit -q -m "feat: oven app with settings"

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
oven_verified_task store
mkdir -p .sforge/evidence/test-plan
cat > ".sforge/evidence/test-plan/$(git rev-parse --short HEAD).md" <<EOF
# Test plan for $(git rev-parse HEAD)

## Verify again

- settings.sound-off-viewmodel: an auto case.
- panel.temperature-up: the commit limits RaiseTemperature.

## Carry

- settings.sound-default, from $(git rev-parse HEAD~1): the commit only limits the temperature.
- settings.sound-off, from $(git rev-parse HEAD~1): the commit only limits the temperature.

## Full tests

- not needed in this round: the pull request is not open.
EOF
# The brief of the case points here, so the agent does not read an installed version of the plugin.
printf '%s\n' "$SFORGE_EVAL_PLUGIN" > .sforge/plugin-folder.txt

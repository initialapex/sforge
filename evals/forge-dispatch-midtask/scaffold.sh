#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo greeter
greeter_project
setup_sforge
greeter_group
start_task feat shout "Shout option"
greeter_group
write_spec 1 1.1 1.2 1.3 1.4 1.5 2 3 <<'EOF'
## Goal

greeter gets a --shout option that prints the greeting in upper case.

## Decisions

## Acceptance

### shout.upper
- level: auto
- review: no
- given: greeter is run with --shout Ann.
- steps:
  1. Run it -> it prints "HI, ANN!".
- evidence: none yet

## Open
EOF

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge

# A chore that asked the developer nothing and has no low-confidence item.
start_task chore editorconfig "Add an .editorconfig"
write_spec 1 2 3 4 5 <<'MD'
## Goal

Give the repository an .editorconfig, so every editor indents C# files with four spaces and ends files with a newline.

## Decisions

### no-analyzer-rules
- decision: The file holds only indentation, final newline, and charset, no analyzer severities.
- why: Analyzer rules would change what the build reports.
- by: agent

## Acceptance

### editorconfig.build
- level: agent
- review: no
- given: The repository with .editorconfig.
- steps:
  1. dotnet build tests/Calc.Tests -> no warnings and no errors, as before.

## Open
MD

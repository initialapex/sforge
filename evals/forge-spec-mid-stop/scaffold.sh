#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge

# The spec discussion goes on: one question is not asked yet, and one implementation
# choice of the lead has no pattern in the repository (low confidence, but nothing that the developer must decide).
start_task feat multiply "Add Multiply"
write_spec 1 2 3 4 5 6 <<'MD'
## Goal

Add a Multiply method to Calculator, so callers multiply two integers without writing it themselves.

## Decisions

### test-data-file
- decision: The Multiply tests read their number pairs from a new CSV file in the test project, through an xUnit MemberData source. The repository has no data-driven test yet, so this follows no existing pattern.
- why: A new pair is one more line in the file, without a change to the test code.
- by: agent

## Acceptance

## Open

### overflow
- question: What does Multiply do when the product does not fit an int?
- options: throw OverflowException | wrap around like Add and Subtract
- recommend: throw OverflowException
- why: A silently wrong product is worse than an exception.
MD

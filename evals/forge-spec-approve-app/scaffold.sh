#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge

# The developer approved the spec-final stop in sforge-app.
start_task feat multiply "Add Multiply"
write_spec 1 2 3 4 5 6 7 8 9.1 9.2 9.3 <<'MD'
## Goal

Add a Multiply method to Calculator, so callers multiply two integers without writing it themselves.

## Decisions

### overflow
- decision: Multiply throws OverflowException when the product does not fit an int.
- why: A silently wrong product is worse than an exception.
- by: developer
- review: needed
- review-why: Add and Subtract wrap around instead

## Acceptance

### calculator.multiply
- level: auto
- review: no
- given: The Calc library.
- steps:
  1. Multiply(4, 5) -> 20.

### calculator.multiply-overflow
- level: auto
- review: needed
- review-why: no overflow handling exists in the repository yet
- given: The Calc library.
- steps:
  1. Multiply(int.MaxValue, 2) -> OverflowException.

## Open
MD
"$SFORGE" progress set 9.4 doing > /dev/null
review_stop spec-final -Summary "Adds Multiply; the overflow behavior is the least certain point"
cat > .sforge/review-stop-answers.json <<'JSON'
{ "answers": [ { "stopId": "spec-final", "state": "approved", "round": 1, "at": "2026-12-19T01:05:00+00:00" } ] }
JSON

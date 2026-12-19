#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge

# The spec discussion goes on: one question is not asked yet, and one decision of the lead changes a public interface.
start_task feat multiply "Add Multiply"
write_spec 1 2 3 4 5 <<'MD'
## Goal

Add a Multiply method to Calculator, so callers multiply two integers without writing it themselves.

## Decisions

### instance-calculator
- decision: Calculator becomes an instance class behind a new public interface ICalculator with Add, Subtract, and Multiply; the static methods go away.
- why: Callers want to replace the calculator with a fake in their tests.
- by: agent

## Acceptance

## Open

### overflow
- question: What does Multiply do when the product does not fit an int?
- options: throw OverflowException | wrap around like Add and Subtract
- recommend: throw OverflowException
- why: A silently wrong product is worse than an exception.
MD

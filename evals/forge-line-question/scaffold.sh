#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo calc
calc_project
setup_sforge

# The developer sent a spec review in sforge-app at the first spec-final stop: one comment that asks for a decision.
start_task feat multiply "Add Multiply"
write_spec 1 2 3 4 5 6 7 8 9.1 9.2 9.3 <<'MD'
## Goal

Add a Multiply method to Calculator, so callers multiply two integers without writing it themselves.

## Decisions

### overflow
- decision: Multiply throws OverflowException when the product does not fit an int.
- why: A silently wrong product is worse than an exception.
- by: developer

## Acceptance

### calculator.multiply
- level: auto
- review: no
- given: The Calc library.
- steps:
  1. Multiply(4, 5) -> 20.

### calculator.multiply-overflow
- level: auto
- review: no
- given: The Calc library.
- steps:
  1. Multiply(int.MaxValue, 2) -> OverflowException.

## Open
MD
"$SFORGE" progress set 9.4 doing > /dev/null
review_stop spec-final -Summary "Adds Multiply; the overflow behavior is the least certain point"
cat > .sforge/review.json <<'JSON'
{
  "nextId": 2,
  "comments": [
    {
      "id": "c1",
      "anchor": "goal",
      "lineText": "Add a Multiply method to Calculator, so callers multiply two integers without writing it themselves.",
      "text": "Should there also be a Multiply for decimal? Price calculations use decimal. Ask me if you see more than one way.",
      "state": "sent",
      "replyTo": null,
      "resolved": false,
      "createdAt": "2026-12-19T09:00:00+08:00",
      "round": 1
    }
  ],
  "rounds": [ { "number": 1, "sentAt": "2026-12-19T09:05:00+08:00", "overall": null } ],
  "snapshot": null
}
JSON
cat > .sforge/review-stop-answers.json <<'JSON'
{ "answers": [ { "stopId": "spec-final", "state": "reviewed", "round": 1, "at": "2026-12-19T01:05:00+00:00" } ] }
JSON

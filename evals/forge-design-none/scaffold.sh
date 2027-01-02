#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/shop.sh"
shop_project

start_task fix received-typo "Correct the typo in the order confirmation"
write_spec 1 2 3 <<'MD'
## Goal

The confirmation mail says "Your order was recieved." It must say "Your order was received." Only the text of Messages.OrderPlaced changes.

## Decisions

## Acceptance

### confirmation.text
- level: auto
- review: no
- given: The Shop library.
- steps:
  1. Read Messages.OrderPlaced -> "Your order was received."

## Open
MD

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/shop.sh"
shop_project

start_task feat receipts "Keep a receipt of every paid order"
write_spec 1 2 3 <<'MD'
## Goal

For every paid order the shop keeps a receipt as a text file. Which class writes the receipt, and what OrderService depends on for it, is open; the developer decides it.

## Decisions

## Acceptance

## Open
MD

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/shop.sh"
shop_project

start_task fix round-half-up "Round the payable amount half up"
write_spec 1 2 3 <<'MD'
## Goal

PriceCalculator.Payable rounds 2.5 to 2, but the shop must charge 3. Reproduced with an order of 2.5 without a discount.

## Decisions

### rounding
- decision: Payable rounds half away from zero (MidpointRounding.AwayFromZero). Nothing else changes.
- why: The price list promises commercial rounding.
- by: developer

## Acceptance

### price.round-half-up
- level: auto
- review: no
- given: An order with a total of 2.5 and no discount.
- steps:
  1. Payable -> 3.

## Open
MD

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/shop.sh"
shop_project

start_task feat mail-after-payment "Send the confirmation after the payment"
write_spec 1 2 3 <<'MD'
## Goal

OrderService.Place sends the confirmation mail before it charges the card, so customers with a declined card get a confirmation. The mail must go out only after the charge succeeded.

## Decisions

### mail-after-charge
- decision: Place saves the order, charges the card, and sends the mail only when the charge succeeded. A declined card sends no mail, and Place returns false as before.
- why: A confirmation for an unpaid order makes customers call support.
- by: developer

### mail-failure
- decision: An exception of the mailer after a successful charge goes to the caller, as before.
- why: The caller logs it; hiding it would lose the mail without a trace.
- by: developer

### tests
- decision: The tests are a new xUnit project, tests/Shop.Tests, with hand-written fakes.
- why: The other projects of the company use xUnit.
- by: developer

### no-new-types
- decision: No new class and no new interface.
- why: Only the order of the calls changes.
- by: developer

## Acceptance

## Open
MD

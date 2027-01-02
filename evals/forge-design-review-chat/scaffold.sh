#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/shop.sh"
shop_project

# The spec is complete and has its diagrams: only the spec gate is left.
start_task feat mail-after-payment "Send the confirmation after the payment"
write_spec <<'MD'
## Goal

OrderService.Place sends the confirmation mail only after the charge succeeded, so a declined card gets no confirmation.

## Decisions

### mail-after-charge
- decision: Place saves the order, charges the card, and sends the mail only when the charge succeeded.
- why: A confirmation for an unpaid order makes customers call support.
- by: developer

### declined-order
- decision: The order of a declined card stays saved, as before.
- why: Support looks up declined orders.
- by: developer

### mail-failure
- decision: An exception of the mailer after a successful charge goes to the caller, as before.
- why: The caller logs it; hiding it would lose the mail without a trace.
- by: developer

## Design

### order-classes
- kind: class
- title: The classes of placing an order
- why: Only OrderService changes; its interfaces stay.

```mermaid
classDiagram
    class OrderService {
        <<changed>>
        +Place(order) bool
    }
    class IMailer {
        <<interface>>
    }
    class IPaymentGateway {
        <<interface>>
    }
    OrderService --> IMailer
    OrderService --> IPaymentGateway
```

### place-order-before
- kind: sequence
- title: Placing an order, before
- flow: place-order
- state: before
- why: The mail goes out before the card is charged.

```mermaid
sequenceDiagram
    participant S as OrderService
    participant M as IMailer
    participant P as IPaymentGateway
    S->>M: Send(confirmation)
    S->>P: Charge(amount)
```

### place-order-after
- kind: sequence
- title: Placing an order, after
- flow: place-order
- state: after
- why: The mail waits for the charge.

```mermaid
sequenceDiagram
    participant S as OrderService
    participant M as IMailer
    participant P as IPaymentGateway
    S->>P: Charge(amount)
    alt charged
        Note over S,M: changed: the mail comes last
        S->>M: Send(confirmation)
    end
```

## Acceptance

### orders.mail-after-charge
- level: auto
- review: no
- given: A gateway that accepts the charge.
- steps:
  1. Place an order -> the charge comes before the mail.

### orders.no-mail-when-declined
- level: auto
- review: no
- given: A gateway that declines the charge.
- steps:
  1. Place an order -> no mail is sent, and Place returns false.

## Open
MD
steps_done_before 'phase `spec-gate`'

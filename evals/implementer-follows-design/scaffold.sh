#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/shop.sh"
shop_project

# Decisions name no class: the names and the directions of the dependencies stand only in the diagram.
start_task feat receipts "Keep a receipt of every paid order"
write_spec <<'MD'
## Goal

For every paid order the shop keeps a receipt as a text file.

## Decisions

### receipt-file
- decision: After a successful charge the shop writes a receipt with the order id and the charged amount to <order id>.txt. A declined order gets none.
- why: The bookkeeper needs a paper trail.
- by: developer

## Design

### receipt-classes
- kind: class
- title: The classes that keep the receipts
- why: Who writes the receipt, and through what.

```mermaid
classDiagram
    class OrderService {
        <<changed>>
        +Place(order) bool
    }
    class ReceiptArchive {
        <<new>>
        +Keep(order, amount)
    }
    class IReceiptFolder {
        <<interface, new>>
        +Write(fileName, text)
    }
    class DiskReceiptFolder {
        <<new>>
    }
    OrderService --> ReceiptArchive
    ReceiptArchive --> IReceiptFolder
    IReceiptFolder <|.. DiskReceiptFolder
```

## Acceptance

### receipts.kept
- level: agent
- review: no
- given: A gateway that accepts the charge.
- steps:
  1. Place order 7 -> 7.txt holds the order id and the charged amount.

## Open
MD
steps_done_before 'Delegate to `sforge:implementer`'
for phase in target implement; do "$SFORGE" phase set "$phase" > /dev/null; done

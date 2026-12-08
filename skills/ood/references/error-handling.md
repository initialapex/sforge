# Error handling

Decide for each operation how it fails, before writing it. The decision is part of the
class's contract and belongs in the design.

## Choose the mechanism

| Situation | Mechanism | Example |
|-----------|-----------|---------|
| Programming error: a caller broke the contract | Exception (`ArgumentException`, `ArgumentNullException`, `ArgumentOutOfRangeException`, `InvalidOperationException`) | Negative quantity passed to `AddLine`; `Submit` on a shipped order |
| Infrastructure failure the code cannot prevent | Exception (let the framework's `IOException`, `TimeoutException`, `SqlException` through, or wrap it in your own) | Disk full, network down, device not responding |
| Expected business outcome the caller must handle | Result value, a `bool Try...` method, or a status in the return type | Card declined, input not valid, item out of stock |
| Absence is normal | `null` / `Try...` pattern / empty collection, documented | `Find(id)` with an unknown id typed by the user |
| A state the object can legitimately be in | Model it (a state, a status property) | An order that is "on hold" |

A simple test: *would a correct program ever hit this?* If no, it is an exception. If
yes, it is part of the return value.

## Exceptions

- **Guard clauses go where a value is created or the system is entered**, not on every
  method. They belong in:
  - the constructor and state-changing methods of a value object or aggregate, which
    protect its invariants (an invalid object never exists);
  - the public API of a library that strangers call;
  - the system boundary: command-line arguments, configuration and data files, device
    and network input, user input.

  Fail fast there, with a message that names the value and the rule:

```csharp
public sealed class Quantity
{
    public Quantity(int value)
    {
        if (value <= 0) throw new ArgumentOutOfRangeException(nameof(value), value, "Quantity must be positive.");
        Value = value;
    }

    public int Value { get; }
}
```

- **Inside, trust the types.** A method that receives a `Quantity` does not check it
  again, and classes of the same application do not re-check each other's arguments.
  Repeated checks hide where a value really comes from; when a bad value can get in,
  move the check to where it is created (`principle-boundary-discipline`). Constructors
  of services still reject a `null` dependency, because a missing registration should
  fail at startup, not on first use.

- **Catch only what you can handle**, at the level that can do something useful
  (retry, fall back, tell the user). Do not catch `Exception` in the middle of the
  code just to log and rethrow, and never swallow it silently.
- **Rethrow with `throw;`**, not `throw ex;`, to keep the stack trace. When translating,
  pass the original as the inner exception.
- **Translate at boundaries.** An adapter turns vendor or infrastructure exceptions into
  your own (`PaymentGatewayUnavailableException`) so the domain does not depend on the
  vendor's types.
- **Custom exception types** only when a caller catches them specifically. Derive from
  `Exception` (not `ApplicationException`), keep them few, and include the data the
  handler needs as properties.
- **One last-resort handler per application** (UI thread, background tasks, service
  entry point) logs the exception and informs the user; individual classes do not.
- **Do not use exceptions for control flow** in normal paths (parsing user input,
  checking existence); use `TryParse`, `TryGetValue`, or a result.
- **Clean up with `using` / `finally`** so resources are released on every path.

## Result values and Try methods

```csharp
// Try pattern: a bool plus an out value, for lookups and parsing
public bool TryFind(OrderId id, out Order order) { /* ... */ }

// Result: when the caller needs the reason (see patterns-application.md#result)
public Result<Shipment> CreateShipment(Order order)
{
    if (order.Status != OrderStatus.Submitted)
    {
        return Result<Shipment>.Failure("Only submitted orders can be shipped.");
    }

    // ...
}
```

- Results must be checked; name the method so that ignoring the result is obviously
  wrong (`TryReserve`, `Validate`), and make the value inaccessible on failure.
- Do not mix: a method returns a result *or* throws for business outcomes, not both
  for the same kind of failure.

## Validation

- **Input validation** (format, required fields, ranges a user can get wrong) happens at
  the edge (UI, API) and is reported to the user, all errors at once.
- **Invariants** are enforced by the domain objects themselves, with exceptions, in the
  value object's constructor and the aggregate's methods. That is the one place a domain
  rule is checked; the code between the edge and the domain object does not check it.
- Validation rules that belong to the domain (a valid quantity, a valid date range) live
  in one place, typically the value object's constructor or a static `Validate` method
  that both the UI and the domain call. The UI calls it to show all errors at once; the
  constructor calls it to refuse an invalid value.

## Null

- Treat `null` as "absent" only where the contract says so, and document it on the
  member ("returns null when not found").
- Constructors of value objects, aggregates, and services reject `null` for required
  values and dependencies.
- Return empty collections, never `null` collections.
- Newer C# (8+) has nullable reference types (`string?`) to state this in the type
  system; use them when the project enables them, and then a non-nullable parameter
  needs no null check inside the application. In C# 7.3 and earlier, document which
  members may return or accept `null`.

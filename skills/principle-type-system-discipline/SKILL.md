---
name: principle-type-system-discipline
description: "Apply when designing types, reviewing a function signature, or writing code in a statically typed language. Make illegal states unrepresentable, brand semantic primitives, parse external data at boundaries, exhaust variants."
disable-model-invocation: true
---

# Type System Discipline

Make the compiler reject impossible states, mismatched primitives, and unhandled variants.

- **Brand semantic primitives.** If two arguments share a primitive type but mean different things, give each its own type (C#: a `readonly record struct DeviceId(int Value)`; C: a single-field struct). Validate once at creation.
- **External data is untyped until parsed.** JSON, protocol frames, command-line arguments, configuration, and registry values go through a parse function at the boundary that returns the typed model.
- **Derive types from authoritative schemas** instead of hand-rolling a parallel copy.
- **Exhaust variants.** Switch over every case of an enum or union, and let the compiler or an analyzer report a missing one.

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.

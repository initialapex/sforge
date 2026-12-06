---
name: principle-migrate-callers-then-delete-legacy-apis
description: "Apply when introducing a new internal API while old callers still exist. Migrate callers and delete the old API in the same wave instead of preserving compatibility layers."
disable-model-invocation: true
---

# Migrate Callers Then Delete Legacy APIs

- Migrate every caller and delete the old API in the same change.
- Update tests to assert the new contract, and delete tests that only protected the old implementation details.

**When this applies:** no external user depends on the old API, and the project can absorb the coordinated change.

**When it does not (sforge):** a public library interface, a protocol, a file format, or firmware that devices in the field talk to. Keep the old form for a deprecation period, mark it deprecated, and agree the period with the developer (class B).

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.

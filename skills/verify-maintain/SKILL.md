---
name: verify-maintain
description: "Check that a project's verify skill and feature map still describe the program: read the source of every mapped feature, drive every feature for real once, and fix map or harness drift in one change, while reporting real product regressions instead of hiding them. Use when the developer asks to audit, maintain, or refresh the verify skill or feature map, after a large change, or before a release."
---

# Maintain a project's verify skill

A feature map rots the moment the program changes. This pass keeps `.claude/skills/verify-<app>/` honest.
The unit of rigor is the feature: every feature file gets a source check and a live run. Changes go through a
`chore` task in `/sforge:forge` (task name `verify-maintain`).

## Outcomes

End with exactly one, and say which:

- **clean**: every feature was checked from source and driven live; nothing to change.
- **changed**: one PR of proven corrections to the verify skill's own folder.
- **blocked**: the pass could not finish; name the blocker exactly.

## Edit scope

Only the verify skill's folder: its `SKILL.md`, `features/`, and its helper scripts. Never product code.

## Pass

1. **Index.** Read `features/README.md` and the feature files; fix missing, extra, or dead entries.
2. **Source wave.** One read-only subagent per feature file, in parallel. Each explains how the feature works
   from the source, flags likely drift with file and line, and returns one recipe to verify it live.
   Subagents never drive the program and never edit files.
3. **Reconcile.** Merge the recipes; spot-check the drift they cite. Look through recent changes for user-visible
   features the map does not have; name a concrete source path before calling one missing.
   An older verify skill without a `Sweep` section gets one, as `/sforge:verify-setup` describes it.
4. **Live pass.** Required even when the source looks clean. You drive, following the skill's own Launch:
   run Doctor before the first drive and after any failed one; keep the evidence captured so far through every
   cleanup; stop whatever a failed drive left behind. A feature that cannot be reached is
   `verified-unreachable` only with the missing precondition (hardware, account, environment) and the route tried.
5. **Triage.**

   | Finding | Action |
   |---------|--------|
   | The map describes the user path wrongly | Drift: fix the map |
   | The program works but the harness cannot drive it | Harness gap: fix the skill or its helper, then drive it again |
   | The program is broken | Product regression: report it to the developer; keep it out of this change |

6. **Ship or stop.** For **changed**: re-read every changed file and open one PR through the chore task. For
   **clean** or **blocked**: no PR; report the outcome and the coverage.

## Release use

`/sforge:release` runs every existing case of the map before a release to confirm the program still does what
the map says. That run adds no new features; it only checks correctness (T4-8).

---

Adapted from pstack's maintain-verification-skill (https://github.com/cursor/plugins/tree/main/pstack),
MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.

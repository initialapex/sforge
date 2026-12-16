---
name: lessons
description: "Find the mistakes that agents repeat and fix them in structure instead of with more instructions: record a correction the moment the developer corrects you or declines a confirmation, review a repository's recorded corrections and propose a structural fix for each repeated kind (architecture, type, analyzer, test, hook), keep the repository's rule table, export the lessons about sforge itself to a file without project details, and import such a file in the sforge repository. Use when the developer corrects you, undoes or redirects your work, or declines a guard or locked-test confirmation; when a forge task reaches the integrate phase; when the developer asks which mistakes keep happening or how to stop one; and when the developer asks to export or import sforge lessons."
argument-hint: "[review | export <folder> | import <file>]"
---

# Lessons

A mistake that happens twice is a missing structure, not a missing sentence. This skill keeps the evidence
(correction events), finds the kinds that repeat, and turns each into a check that makes the mistake
impossible or loud (`principle-encode-lessons-in-structure`).

The plugin folder is two levels above this skill's folder; the CLI is `<plugin>/tools/sforge.exe`, written
`sforge` below. The events stay on this machine (`%USERPROFILE%\.sforge\lessons`), never in git. This skill
never changes the sforge repository by itself.

## Record a correction, at once

Record when the developer says your work is wrong, undoes or redirects it, or declines a guard or locked-test
confirmation, and when a review comment names a mistake. The CLI already records failed or inconclusive
verifications (`verify-fail`, `verify-inconclusive`) and agreed changes of locked tests
(`locked-test-changed`); do not record those again.

1. Run `sforge lessons list` and reuse a kind that fits. A new kind names the mistake, not the fix, as a
   lowercase slug: `edited-locked-test`, `skipped-verifier`, `messagebox-in-viewmodel`.
2. Pick the scope:
   - `project`: the fix belongs in this repository (its code, analyzers, tests, rule table).
   - `sforge`: sforge's process let it happen (a playbook step, a hook, a CLI check, a skill's text).

   Before you blame a hook, check whose it is. sforge's hook messages start with `sforge:` and name a rule
   as `[rule-id]`, and sforge's Bash hook only asks for confirmation, it never refuses. Any other refusal
   comes from the host (Claude Code's permissions or worktree isolation) or another plugin: `--where` names
   that source, never an sforge hook.
3. Run `sforge lessons add --kind <slug> --scope <project|sforge> --what "<what went wrong, one sentence>"`,
   with `--where "<file, step, or command>"` and `--fix "<where a structural fix would go>"` when known.
4. A `sforge` lesson leaves the company in an export: write it in general terms, with no customer, product,
   or project names, no paths, URLs, or code. The CLI refuses paths, URLs, and repository names; the rest is
   your responsibility.
5. Say in one line that you recorded it, then continue with the developer's correction. Do not stop to fix
   the structure now unless the developer asks.

## Review: find repeated kinds

Run it in the integrate phase of a forge task (`sforge lessons list --task <id>`), or for the whole repository
when the developer asks (`sforge lessons list`).

1. Look at every kind marked `repeated`, and at single events the developer calls serious.
2. For `verify-fail`, `verify-inconclusive`, and `locked-test-changed`, read what and where: name the mistake
   behind them (a gap in the spec, a wrong test, an unstable environment). When it is a kind of mistake,
   record it with that kind.
3. A `project` kind: propose one structural fix at the highest level that works, and say why the higher
   levels do not:
   1. Architecture: the wrong way cannot be reached.
   2. Type: the bad state cannot be written.
   3. Analyzer or lint, with an error message that names what to use instead.
   4. Test.
   5. Hook, for actions and process rules.
   6. Text, last, and only for judgment calls.

   Important rules need one layer that every tool and person passes: the build, CI, the server, or git hooks.
   The proposal is class B: the developer decides.
4. A `sforge` kind: do not change sforge from here. Tell the developer it goes into the next export.
5. After the developer agrees, make the fix as a `/sforge:forge` task (`chore`, or `refactor` when code moves).
   Prove it: the new check fails once on the real mistake (the reverted fix, or a fixture copied from the real
   case), and the PR shows that run.
6. Register the rule in the rule table (below) in the same task.

## The rule table

A section `## Rules` in `AGENTS.md`, or in `CLAUDE.md` when the repository has no `AGENTS.md`. One row per
rule; it is a current-state document:

```markdown
## Rules

| Rule | Enforced by | Evidence |
|------|-------------|----------|
| ViewModels never call MessageBox | RS0030 through `BannedSymbols.txt` (build error) | PR #42: fails on the old `DeviceViewModel` |
| A task's locked tests are not edited | sforge pre-edit hook and commit-msg hook | sforge lock check |
```

- "Enforced by" names the mechanism: an analyzer ID, a test, a hook, an architecture boundary. A rule enforced
  only by text says `text` and stays a candidate.
- A correction against a rule that is already in the table: raise its enforcement one level in the same task.
- Delete a row when the mistake can no longer happen (the architecture removed the way).

## Export the lessons about sforge

Use it on a machine that cannot reach GitHub, so the developer can carry the lessons to the sforge repository.

1. Run `sforge lessons export --to <folder> --dry-run` and read the result yourself: no customer, product, or
   project names and no code, beyond what the CLI catches.
2. Show it to the developer. After their OK, run it again without `--dry-run`, to the folder they name (for
   example a USB drive), and report the file.
3. When the CLI refuses events with project details, show their ids and the store folder from the message.
   The developer edits or removes those lines; never change the store without their go-ahead.

## Import, in the sforge repository

1. Read the exported file. For each kind: the count, the texts, the fix hints.
2. Map each to the place in sforge, highest level first: a CLI check or guard rule (sforge-cli), a hook, a
   playbook step or phase (`skills/forge/`), the text of a skill.
3. Present the proposals in one batch. Each one the developer agrees to becomes a `/sforge:forge` task in the
   right repository; the rest is dropped. Name a kind that an earlier import already fixed.

## Reply

What was recorded, the repeated kinds with their proposed fix and level, what the developer decided, the
rule-table rows added or changed, and an export's file path.

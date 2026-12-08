# Commit messages

A commit message is where the reason for a change lives forever. Someone reads it years later with
`git log -S` or `git blame`, without the conversation that produced it.

## Subject

`type(scope): subject`, at most 72 characters, no period at the end.

| Type | When | Release effect |
|------|------|----------------|
| `feat` | New behavior a user of the code can see | minor version, "Features" |
| `fix` | Wrong behavior made right | patch version, "Fixes" |
| `perf` | Faster or smaller, same behavior | patch version, "Performance" |
| `refactor` | Structure only, same behavior | "Other changes" |
| `docs` | Documents and comments only | "Other changes" |
| `chore` | Build, tooling, dependencies, configuration | "Other changes" |
| `hotfix` | A fix on a hotfix branch | patch version, "Fixes" |

- `scope`: the module, feature, or folder the change is about (`fix(export): ...`); leave it out when the
  change spans the repository.
- Subject in the imperative, describing the behavior after the change: `fix(export): keep the column order
  of the template`, not `fixed bug`, `update ExportService.cs`, or `changes`.
- A breaking change: `feat(api)!: ...` and a `BREAKING CHANGE: <what callers must do>` line in the body.
  `sforge release plan` reads both and proposes a major version.
- Pick the type by what the change does, not by the size of the diff: a one-line fix of a crash is `fix`.

## Body

After a blank line, wrapped at about 72 characters:

- **Why**: the problem, as the user or developer saw it (the symptom, the cause), and why this fix or design
  was chosen over the obvious alternative. Take it from the conversation, the issue, or the req file:
  it is lost once the task ends.
- What changed only when the diff does not show it plainly (a behavior choice, a default, a migration).
- Not a list of changed files; not the steps you took; not test output.

A one-line subject is enough only when the reason is obvious from it (`docs: fix the build command in the
README`).

## Trailers

- In a sforge repository the commit-msg hook adds `Sforge-Task: <id>` itself; never write it by hand.
  `Sforge-Target`, `Sforge-Case`, and `Sforge-Unlock` are written by `sforge target` or by you only when a
  playbook step says so.
- `Co-Authored-By` and similar lines follow the session's or the project's own rules.

## Example

```
fix(export): keep the column order of the template

Exports sorted the columns by name, so reports pasted into the customer's
spreadsheet landed in the wrong cells. The template's order is now kept;
columns the template does not list follow in their original order, because
the customer's macros index from the left.
```

## Checklist

- The type matches what the change does; a breaking change is marked.
- The subject reads as the behavior after the change, in the imperative, within 72 characters.
- The body keeps the reason that was in the conversation.
- No hand-written `Sforge-Task` trailer.

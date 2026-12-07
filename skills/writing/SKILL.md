---
name: writing
description: "Write for developers: commit messages (conventional subject, the reason in the body), PR and MR titles and descriptions, developer documents such as the README and docs/ pages, code comments, and diagrams (Mermaid generated from the code instead of hand-kept). Keeps documents short, states each fact once, and links to or generates what the code, the build, or git already holds instead of copying it. Use this whenever you commit, write or edit a PR or MR description, write or update a README or a docs/ page, add an architecture or sequence diagram, or write comments, even if the user only says \"commit it\", \"document this\", or \"add a diagram\". Not for the user-facing operation manual or UI wording (the ui-ux skill), and not for the CHANGELOG text, which the release generates from PR titles."
---

# Writing for developers

Everything a developer reads about the code falls into three kinds, and each has one home (K-01):

| Kind | Home | Kept |
|------|------|------|
| Current state: what the code does and how to use it | The code, the tests, the feature map, short developer documents | Up to date, in the same change as the code |
| Decisions: why it is this way | Commit messages, PR descriptions (`## Why`) | Forever, in git; searchable |
| Process: discussions, drafts, req files, design sketches | Nowhere | Thrown away when the task ends |

Before writing anything, decide which kind it is. A reason written into a README goes stale; a usage note
written only into a commit is never found.

## Language

Follow the repository: read the recent `git log`, the README, and the comments, and write in the language
they use. In a repository without any:

- Commit messages, PR titles and bodies, and code comments in English. `sforge release plan` reads PR titles
  and conventional subjects for the version and the CHANGELOG.
- Developer documents: ask the developer once which language the team reads, and keep to it.

Comments are in English whatever language the conversation uses.

## Pick the job

| Job | Read |
|-----|------|
| A commit message | [references/commits.md](references/commits.md) |
| A PR or MR title and description | [references/pull-requests.md](references/pull-requests.md) |
| A README, a docs/ page, any developer document | [references/documents.md](references/documents.md) |
| A diagram of structure, dependencies, or a flow | [references/diagrams.md](references/diagrams.md) |
| Code comments | The rules below |

## Rules for every text

1. **Lead with the point.** The first sentence says what changed or what the reader needs; background after.
2. **Short sentences, plain words, active voice.** No filler ("it is worth noting", "in order to"), no
   marketing ("powerful", "seamless"), no hedging that adds nothing.
3. **One fact in one place.** When the code, the build, or git holds a fact (versions, option lists,
   defaults, command-line flags, dependency graphs), link to it or generate the text from it; never type a
   second copy that someone must keep in sync.
4. **Concrete over abstract.** A command, a path, a value, an example; not "configure it as needed".
5. **Tables for comparisons and lookups**, lists for steps, prose for reasons.
6. **Delete what does not help the reader do or decide something.** Shorter is better when nothing the
   reader needs is lost.

## Code comments

- Say **why**, not what: a constraint, a workaround with its cause, a unit, an invariant the code cannot
  express. Code that needs a comment to say what it does should be renamed or split instead.
- A public type or member gets a one-line summary of its role (`/// <summary>` in C#, a header comment in C).
- No commented-out code, no change history, no author names, no "TODO" without a reason; git holds those.

## Boundaries

- The order and sections of a sforge PR come from `/sforge:forge` and `sforge pr body`; this skill says how
  to fill them.
- The user-facing operation manual and UI text belong to the ui-ux skill when it is installed.
- When and why to keep reader load low is `principle-minimize-reader-load`; where decisions live is
  `principle-decisions-live-in-git`. This skill is how to write it.

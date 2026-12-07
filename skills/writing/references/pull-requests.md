# PR and MR titles and descriptions

The PR description is the decision record of the whole task: the reviewer reads it now, and anyone who
finds the merge commit reads it later. In a sforge task `sforge pr body` drafts the Why and Verification
sections from the req file and the recorded results; you fill the rest.

## Title

The same form as a commit subject: `type(scope): subject`, at most 72 characters. The release reads the PR
title of each merge for the version bump and the CHANGELOG line, so:

- the type is what the whole PR does for its users (`feat` if it adds anything they can use);
- the subject is a CHANGELOG line a user understands: `feat(export): one zip per platform`, not
  `feat: implement PackageService and tests`;
- a breaking change gets `!` after the type and a `BREAKING CHANGE:` line in the description.

## Body

In this order, leaving out empty sections:

| Section | What goes in | Not |
|---------|--------------|-----|
| `## Why` | The problem, and each decision the developer made with its reason | The history of the discussion |
| `## What changed` | Behavior, as a user or caller sees it; new commands, options, defaults | A file list; code walkthroughs |
| `## Tradeoffs` | Alternatives a reviewer would ask about, and why they lost (with prototype or measurement results) | Every idea considered |
| `## Blast Radius` | Other features, users, or repositories the change can affect; what to watch after the merge | "None" when you did not check |
| `## Verification` | One line per acceptance case (id, level, result, evidence), the test command and counts, the failing-test commit and the fix commits, who verified | Pasted logs (put long ones in `<details>`) |

- Write for a reviewer who has not seen the conversation: name the case ids, the commands, the numbers.
- Report results as they are: a skipped check, a flaky run, or a case verified only partly is written as
  such, with the reason.
- Screenshots and other evidence: attach them (`gh pr create --attach`, the GitLab uploads API) where the case
  lists its evidence.
- Without a remote, the same body becomes the message of the local `--no-ff` merge commit.

## Review comments

Answer each comment where it was made: what you changed (with the commit), or why you did not. Keep the
description current when the answer changes behavior, so the merged PR still tells the truth.

## Checklist

- The title works as a CHANGELOG line and has the right type.
- Every developer decision appears in Why with its reason.
- What changed describes behavior; Verification matches the recorded results exactly.

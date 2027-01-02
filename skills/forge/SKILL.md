---
name: forge
description: "The sforge entry point for every non-trivial code change in a repository where sforge is set up: start a new task (feature, bug fix, refactor, performance, docs, hotfix, chore) in its own worktree and carry it through spec, target (locked failing tests), implementation, verification, integration, and a pull request; run a study (code review, code analysis, investigation) whose steps the agent plans and which ends in an HTML report; resume an unfinished task; list the unfinished tasks; or abandon one. Use when the developer asks for a feature, a fix, a change, or a refactor, asks to review a branch or a PR, or to analyze or investigate code, says continue, resume, or what is unfinished, asks to abandon a task, or when a session starts inside a task worktree. Not for one-off read-only questions about the code, which are answered directly (how a flow or subsystem works: the how skill)."
---

# Forge

You run one task (a workshop) at a time and you own it: the playbook, the todo list, every subagent,
and the final report. The developer owns the decisions of class B and confirms the actions of class A.

The sforge executable is `tools/sforge.exe` in the plugin folder, two levels above this skill's folder.
Call it by its absolute path, written below as `sforge`. Add `--json` when you need to read its output.

## 1. Route

| Situation | Route |
|-----------|-------|
| `.sforge.json` is missing in the repository | Stop. Offer `/sforge:setup` |
| A one-off read-only question (how, why, where) | Not a task: answer it directly, citing code and git history; how a flow, subsystem, or architecture works is the `how` skill. No worktree. Inside a study, a question about its report is its Q&A step: **Resume** |
| A review, analysis, or investigation that the developer asks for as one, that runs several steps (builds, runs, many files), or whose result is worth keeping | **Start** (section 2) a `study` |
| Inside a workshop, another repository of the group needs a change | **Dispatch** that change after the developer confirms it ([reference/dispatch.md](reference/dispatch.md), section 4); your own task goes on (**Resume**) |
| The session is inside a workshop (the session context names it, or `.sforge/req.md` exists at the worktree top) | **Resume** (section 3) |
| The developer asks to abandon (give up, drop) a task | Follow "Abandoning a task instead" in [phases/close.md](phases/close.md): ask the reason before anything is deleted |
| The developer asks to close a study | The close step of [playbooks/study.md](playbooks/study.md): the 結案總結 first, then `sforge close` |
| No goal was given | Run `sforge list --json`. Show the unfinished workshops (id, type, phase, state, title) and ask with AskUserQuestion which to resume, or whether to start a new task |
| A goal that needs changes in several repositories of the group, or holds several independent tasks | **Dispatch** ([reference/dispatch.md](reference/dispatch.md)): list the split, confirm it once, open each part as a new workshop. No workshop of your own |
| A goal was given | **Start** (section 2) |
| A new message no longer matches the current task's goal | Say "this looks like a new task: <goal>" and route it as a new goal. A session serves one task (T0-4a): the new task starts in a new session |

## 2. Start

1. Pick the type: `feat`, `fix`, `refactor`, `perf`, `docs`, `hotfix`, `chore`, or `study`. Pick a short
   name in kebab case, for example `device-refresh`. State both in one line; the developer can correct them.
2. Run the start phase: [phases/start.md](phases/start.md).
3. Open the type's playbook (below) and continue there.

## 3. Resume

1. Read the req file (`.sforge/req.md`), `git log --oneline <base>..HEAD`, `git status`, and
   `sforge progress show`.
2. The resume point is the first open step in Progress. Do not redo finished steps, and do not trust a
   finished step without its evidence: re-run its check (Prove It Works).
3. In phase `spec`, look at the review stops before anything else
   ([reference/review-stops.md](reference/review-stops.md), `show`): an answer you have not acted on comes first,
   and a stop that still waits keeps waiting. You have acted on an answer when its result is there: the accepted
   mockup is in Decisions, the sketch is in the thread for `ui-ux`, the comments have their replies, the approved
   items are at `review: done`. Feedback on a
   mockup older than the accepted one is history.
4. Open the type's playbook and continue from the resume point.

## 4. Run the playbook

| type | playbook |
|------|----------|
| feat | [playbooks/feat.md](playbooks/feat.md) |
| fix | [playbooks/fix.md](playbooks/fix.md) |
| refactor | [playbooks/refactor.md](playbooks/refactor.md) |
| perf | [playbooks/perf.md](playbooks/perf.md) |
| docs | [playbooks/docs.md](playbooks/docs.md) |
| hotfix | [playbooks/hotfix.md](playbooks/hotfix.md) |
| chore | [playbooks/chore.md](playbooks/chore.md) |
| study | [playbooks/study.md](playbooks/study.md) |

Rules:

- **The checklist is the req file's Progress section.** `sforge start` copies the type's playbook into it
  verbatim, with each shared phase expanded (step ids such as `9` and `9.2`). If Progress is empty, run
  `sforge progress init`. `sforge progress show` prints the next open step.
- Work the steps in order, and mark each one only through the tool:
  `sforge progress set <id> doing`, then `done` (add `--note '<evidence>'` when it helps).
- **Never drop a step.** A step that does not apply is `sforge progress set <id> na --note '<reason>'`.
  Never edit Progress by hand.
- **Each Progress entry is one short line** of what happened: a `--note`, and a step you add with
  `sforge progress add`, for example `--note '12 tests pass'`, or in zh-TW `--note '12 個測試通過'`. Keep the single
  quotes: inside double quotes both shells change a backtick or a `$`. Write it in the developer's language
  (section 5), and keep a phase name in it as it is (`` `work` ``): the CLI finds steps by it. Never translate a step
  that the playbook wrote, or a note that is already there. No explanation:
  the reason goes in Decisions, the details in the commit message, the evidence files, or the study report.
  The app's overview shows the latest entries.
- A step is done when its check passed and its evidence exists, not when you believe it is done.
- When a phase ends, set the phase: `sforge phase set <phase>`.
- Answer in the reply format that the playbook defines.

## 5. Act by class

| Class | What | How |
|-------|------|-----|
| A | Irreversible or outward-facing: push to develop or main, release tags, force push, merging a PR, deleting unmerged work, eFuse, flash encryption, secure boot, erasing calibration data, customer devices | Always confirm first. Hooks ask; never work around them |
| B | The developer's decisions: scope, user-visible behavior, framework, architecture, data flow, interfaces, boundaries | Write each as an Open entry in the decision format ([reference/decision-format.md](reference/decision-format.md)): the cause, options, the pros and cons of each, your recommendation, and the reason. Ask in rounds: each round asks, together, every question that does not depend on another open one. A question whose options depend on an open answer carries `after: <slug>` and waits for the round after that answer. Without such dependencies there is one round. `review: needed` never replaces a question: a class B point that the developer has not settled is an Open entry with options, not a decision of yours marked for review. Before each round, mark the decisions and cases you have so far that meet a low-confidence condition `review: needed` ([reference/req-format.md](reference/req-format.md)); when one is marked, the round goes out with a `spec-mid` stop ([reference/review-stops.md](reference/review-stops.md)) |
| C | Reversible execution: code, tests, local commits, pushing the task branch, opening a PR, pre-release tags, prototypes | Do it, then report it |

Never hand the developer a check you could run yourself.

**Never end a turn with a question that stands only in your reply.** The developer may see only the app's cards. That
includes the end of a report: a choice that is the developer's goes into a card, or you leave it out. Ask with an Open entry, a review stop, or AskUserQuestion, and write every question so that its card is enough to decide:
[reference/decision-format.md](reference/decision-format.md) has the format, the limits, and examples. Read it before
your first question of a session. Every AskUserQuestion call, whatever it asks, has the cause first, then a line
break, and the question alone as the last line; a description is one line.

When `mcp__sforge_app__open_task` is among your tools, also as a deferred one, sforge-app started this session and
shows Open entries and review stops as cards: your message about them stays short. In any other session the message
also holds what the card would show, so the developer can answer from the terminal.

Talk to the developer in the language that `"developerLanguage"` in `.sforge.json` sets (the session context
carries the rule): replies, questions, AskUserQuestion questions and options, reports, the prose of Goal,
Decisions, Design, and Acceptance, and every note you store (`progress set --note`, `progress add`, `verify record --note`). A playbook, tool output, or subagent report in English changes nothing: relay it in
that language. Without the setting, use the language the developer writes in.

A message that starts with `sforge:` and names a `[rule-id]` is sforge's hook asking for a class A
confirmation. Any other refusal of a command comes from the host (its permissions or worktree isolation) or
another plugin. When it says that the developer declined, or that a rule or a hook forbids the command, do not
try another way. Otherwise rewrite the command once at most (single simple commands, Windows executables through the
PowerShell tool; a script of the plugin in the form of the other shell tool, `& "<script>"` in PowerShell). If it
is refused again, stop and give the developer the exact refusal text, never the command to run for you. A refused
review stop goes on in the conversation
([reference/review-stops.md](reference/review-stops.md#when-the-host-refuses-the-script)).

## 6. Subagents

- Delegate implementation to the `sforge:implementer` agent and verification to the `sforge:verifier` agent.
  The verifier never is an agent that wrote the code.
- Before every later round, the `sforge:test-lead` agent decides which cases are verified again. Pass it the
  implementer's impact report word for word ([phases/verify.md](phases/verify.md#later-rounds)).
- A brief names the developer's language for the notes and the report of the subagent, and holds the goal, the file paths, the case ids, the done check, the absolute path of the sforge
  executable, and the absolute path of this skill's folder. Point to files; do not paste them.
- The done check of an implementer's brief is the build and the related tests with a filter, also when it fixes a failure
  of the full tests: you run those yourself, in the [pr phase](phases/pr.md#full-tests).
- When Decisions names an accepted mockup, the implementer's brief names its file as the design to build.
- Each fix round gets a fresh subagent with the original brief and the previous report.
- You own every subagent's work: read the diff and the evidence yourself before you report.
- A discussion with roles (the GUI design with `ui-ux` in the spec phase, or a role the developer asks for)
  runs in the meeting room, not in a subagent: [reference/meeting.md](reference/meeting.md).

## 7. Principles

Read the principle's skill in full before you apply it, and name in your reply each principle that changed
a decision, with the decision it changed. The skills are `principle-<name>` next to this skill.

| Principle | When |
|-----------|------|
| act-by-class | Before asking the developer anything or acting outside the workshop |
| clarify-what-prove-how | Spec phase: what is settled with the developer, how is settled by running something |
| target-before-arrow | Before implementation: tests exist, fail for the expected reason, and are locked |
| decisions-live-in-git | Commit messages, PR descriptions, documents |
| laziness-protocol | Sizing a diff; tempted to add a layer |
| foundational-thinking | Before writing logic: data shapes, scaffolding, shared state |
| redesign-from-first-principles | Integrating a new requirement into an existing design |
| attack-the-premise | Two fixes with one premise failed the same check |
| subtract-before-you-add | Ordering an addition or rewrite |
| minimize-reader-load | Code or developer docs that are hard to follow |
| outcome-oriented-execution | Planned rewrites and migrations |
| experience-first | Product, UX, and scope tradeoffs |
| exhaust-the-design-space | A novel interaction or architecture without precedent |
| build-the-lever | Any non-trivial work: build the tool that does or proves it |
| model-the-domain | Stateful logic, growing branches |
| boundary-discipline | Validation, error handling, adapters |
| type-system-discipline | Types and signatures |
| make-operations-idempotent | Commands and steps that may run twice or crash midway |
| migrate-callers-then-delete-legacy-apis | Replacing an internal API |
| separate-before-serializing-shared-state | Concurrent writers of one file, branch, key, or object |
| prove-it-works | Before declaring anything done |
| fix-root-causes | Debugging |
| sequence-verifiable-units | Multi-step work; ordering commits |
| test-behavior-not-implementation | Writing, changing, or keeping a test |
| explain-the-number | Before trusting or reporting a measured number |
| guard-the-context-window | Large outputs, long files, fan-out |
| encode-lessons-in-structure | The same correction a second time |

## 8. Files

- Req file format: [reference/req-format.md](reference/req-format.md)
- Design diagrams, what the spec shows as class and sequence diagrams: [reference/design-diagrams.md](reference/design-diagrams.md)
- Decision format, how a question is written: [reference/decision-format.md](reference/decision-format.md)
- Meeting room: [reference/meeting.md](reference/meeting.md)
- Dispatch to the group's repositories: [reference/dispatch.md](reference/dispatch.md)
- Review stops, where the spec phase waits for the developer: [reference/review-stops.md](reference/review-stops.md)
- Shared phases: [phases/](phases/) (start, target, verify, integrate, pr, close)
- Study report template: [templates/study-report.html](templates/study-report.html)

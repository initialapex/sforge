# Design diagrams: the spec as class and sequence diagrams

The developer reviews the diagrams first and answers the questions with them in view, and the implementer builds what
they show. They stand in the `## Design` section of the req file. Its fields and an example:
[req-format.md](req-format.md). How to draw in Mermaid: [diagrams.md](../../ood/references/diagrams.md) of the `ood`
skill.

## Which diagrams

Every `feat`, `fix`, `refactor`, `perf`, and `hotfix` has entries in Design.

**Only a text or a setting changes**, also when the text stands in a class: one entry of `kind: none` whose `why` says
so, and no diagram at all.

**Anything else**: take every row that is true.

| The task | Entries in Design |
|----------|-------------------|
| Changes code, also when it is one method of one class | One `class` diagram |
| Alters a flow that exists: the order, the participants, or the conditions of its calls; a new call inside it counts | Two `sequence` diagrams with the same `flow`: one `state: before`, one `state: after` |
| Adds a flow that does not exist yet | One `sequence` diagram with `state: after` |

A flow is the calls between classes. A change inside a method that leaves those calls as they are alters no flow, so it
gets no sequence diagram.

Code without classes (C firmware, scripts): each module or file stands as a class. In firmware, the ISRs, tasks, and
queues of a flow are participants.

## What each diagram shows

**Class diagram**: the scope of the change.

- Every class that the task adds has `<<new>>` above its name, every class that it changes has `<<changed>>`. Together
  with another mark: `<<interface, new>>`.
- The classes next to them stand there without a mark: those that the changed class uses, and those that use it. Find
  them with a search.
- Draw the relationships between them. No colors.

**Sequence diagrams**: the calls of the flow.

- `before` is the code as it is now. Open the method and write down its calls in their order; never draw it from memory
  or from the request. A call inside the arguments of another call counts as a call and is drawn first. `before` has no
  `Note` about the change.
- `after` is the whole flow with the change. Every call that is new, has moved, or got a condition has a `Note` next to
  it that says so.
- Where a call depends on a condition, draw both outcomes as `alt` and `else`. The branch in which nothing is called
  says so: with the value it returns, or with a `Note`.

**In both**: the text of a message, a `Note`, an `alt`, or an arrow label has no `;` and no `#`. At a `;` Mermaid shows a
syntax error instead of the diagram; at a `#` a sequence diagram loses the rest of the text. Use a comma or a second
`Note`. `ReviewStop.ps1` refuses a spec stop with such a sequence diagram.

Names are the names in the code. `title`, `why`, and the notes are in the developer's language; `why` is one line that
says what to look at.

## When

1. **Before the first question to the developer**, write the draft. Where the design depends on an open question, draw
   the option you recommend. Where the cause of a defect is not found yet, draw the classes of the reproduction, mark
   the one you expect to change, and say so in `why`.
2. **After every answer or comment that changes the design**, redraw before the next question or stop. Remove the
   classes, calls, and entries that no longer hold.
3. **Before `spec-final`**, compare Design with Decisions. They name the same classes, dependencies, and order of calls.
4. **When the design changes during the implementation**, you, the lead, update Design. The implementer never does.
5. **Before the PR**, compare every diagram with the code ([pr.md](../phases/pr.md), step 5).

## Show them

The app shows Design in the 規格 tab. In a session that sforge-app did not start, your message shows it, before the
question card and at every spec stop: each diagram as a `mermaid` block, and next to it one line in words that says what
to look at. A terminal shows only the source, so the line must be understandable without the picture. An entry of
`kind: none` is its `why`. At a spec stop `ReviewStop.ps1` prints the blocks: paste them unchanged.

Count before you send: the message has as many `mermaid` blocks as Design has. A pair is two blocks; a sentence about
`before` does not replace its diagram.

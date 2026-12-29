# Dispatch: open tasks in the group's repositories

A session serves one task. When work belongs to several tasks, or to another repository of the developer's
group (the session context lists the group's other repositories), you dispatch it: each task opens as a new
workshop with its own lead. sforge-app does that with its tool `mcp__sforge_app__open_task`.

## When

| Situation | What |
|-----------|------|
| A new goal needs changes in several repositories of the group | Dispatch the whole goal (section 2) |
| A new goal holds several independent tasks | Dispatch the whole goal (section 2) |
| A new goal is one task in the current repository | No dispatch: **Start** as usual |
| Inside a workshop, another repository needs a change | Dispatch that change only (section 4); your own task goes on |

## 1. The tool

The tool exists when `mcp__sforge_app__open_task` is among your tools; it may be listed as deferred. Load it
with ToolSearch (`select:mcp__sforge_app__open_task`) before you call it. Without it (a terminal session), use
the fallback (section 3).

| Input | Value |
|-------|-------|
| `repository` | Another repository: its name exactly as the session's group note lists it. The current repository: omit it |
| `request` | Required. The full request for the new lead: what to do, the suggested type, and what it depends on |

It answers `{ "opened": true, "session": "<id>", "repository": "<full path>" }` when the app opened the
workshop, or `{ "opened": false, "error": "..." }` when it refused. The task starts at once, without another
question. A call may take over a minute; one that fails does not affect the others.

The request text is self-contained: the new lead knows nothing of this conversation. Say what to do and why,
name the files and functions by path (do not paste them), and for a dependent part name the task it depends on:
its repository and what that task adds.

## 2. A new goal

1. Read enough of the code and of the group's copies to know which repository changes what.
2. List the split and ask the developer to confirm it once (class B: scope). Per item:
   - the repository (the name the group note lists; name the current one too),
   - the type (`feat`, `fix`, ...),
   - the full request text for the new lead,
   - what it depends on (another item, or nothing).

   First write the split as a reply: the table of the reply format below and, under it, the full request text of
   every item. Text that you only planned is not there: the developer cannot confirm what they have not seen. Then
   ask for the confirmation with one AskUserQuestion call. Its question holds, line by line: why the request is
   split; for every task its repository, its type, what it does in one sentence, and what it depends on; and as the
   last line, whether to open these tasks. It confirms one split, so it has no pros and cons
   ([decision-format.md](decision-format.md)); the options are to open them
   and not now, and a change to the split is typed under 其他 (Other). Before the confirmation: no `open_task` call, no `sforge start`, no
   worktree, no file change.
3. Every part gets its full request now, the dependent parts too: all of them open at the same time. A
   dependent part's request says which task it depends on; its lead agrees the interface in its spec and
   implements after the other task merges. Do not hold a part back until another merges.
4. After the confirmation, call `open_task` once per item, the current repository's part too (without
   `repository`; it becomes a new workshop). Never run `sforge start` for them and never start a task with a
   subagent.
5. Report each item (reply format below) and end. You open no workshop of your own and keep no follow-up.
   For a refused item, give its error and a prompt to paste (section 3).

## 3. Without the tool

Same split and the same confirmation. Then give, for each part in another repository, a prompt to paste into
a session of that repository:

```
/sforge:forge <the full request text>
```

Never run `sforge start` in another repository and never change its files or the group's read-only copies.
The current repository's part may start in this session as usual (**Start**).

## 4. Inside a workshop

When your task finds that another repository of the group needs a change:

1. Write the full request text, word for word as you would pass it to `open_task`, to
   `.sforge/scratch/request-<repository>.md` of your worktree (git ignores it). Claude Code may show a reply before
   a card only as a one-line summary, so the file is where the developer can always read the text.
   Then reply with the proposal: what that repository needs and why, the type, and the same request text. Then ask
   them to confirm it with one AskUserQuestion call that names the task, as in section 2, and gives the file's path
   in a line of its own before the question. Later messages point to the file, never to a text "above".
2. Only after the confirmation call `open_task` with the text of the file. Without the tool, give the prompt to paste (section 3).
3. Your own task goes on: do not stop, close, or abandon it, and do not change the other repository or its
   copy. If your task depends on the change, write that in Decisions.

This replaces "report it to the developer as a task for that repository" from the group note when the tool
exists.

## Reply format

The split to confirm:

| # | Repository | Type | Request | Depends on |
|---|------------|------|---------|------------|
| 1 | greeter-api | feat | Add `Greetings.Shout(name)` in `src/GreeterApi/Greetings.cs` ... | - |
| 2 | greeter | feat | Add the `--shout` option ... It depends on task 1 in greeter-api ... | 1 |

After dispatching, one line per item: the repository, then `opened` (and the session) or `refused` with
the error and the prompt to paste. End with one line: the tasks go on in their own workshops; this
conversation is done.

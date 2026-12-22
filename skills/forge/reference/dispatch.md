# Dispatch: open tasks in the group's repositories

A session serves one task. When work belongs to several tasks, or to another repository of the developer's
group (the session context lists the group's other repositories), you dispatch it: each task opens as a new
workshop with its own lead. sforge-app does that with its tool `mcp__sforge_app__start_task`.

## When

| Situation | What |
|-----------|------|
| A new goal needs changes in several repositories of the group | Dispatch the whole goal (section 2) |
| A new goal holds several independent tasks | Dispatch the whole goal (section 2) |
| A new goal is one task in the current repository | No dispatch: **Start** as usual |
| Inside a workshop, another repository needs a change | Dispatch that change only (section 4); your own task goes on |

## 1. The tool

The tool exists when `mcp__sforge_app__start_task` is among your tools; it may be listed as deferred. Load it
with ToolSearch (`select:mcp__sforge_app__start_task`) before you call it. Without it (a terminal session), use
the fallback (section 3).

| Input | Value |
|-------|-------|
| `repository` | The repository's name as the group lists it, written exactly as in the split the developer confirmed. The current repository counts too: its name is the one the developer uses for it, else its origin repository's name, else the project's name (the README title). The folder name of a checkout or worktree is not its name |
| `request` | The full request for the new lead: what to do, the suggested type, and what it depends on |

It answers `{ "started": true, "repository": "...", "conversation": "..." }` when the app opened the new
chat, or `{ "started": false, "reason": "..." }` when it refused. The app sends the request as if the developer
typed it into that repository's input box, and does not ask again.

The request text is self-contained: the new lead knows nothing of this conversation. Say what to do and why,
name the files and functions by path (do not paste them), and for a dependent part name the task it depends on:
its repository and what that task adds.

## 2. A new goal

1. Read enough of the code and of the group's copies to know which repository changes what.
2. List the split and ask the developer to confirm it once (class B: scope). Per item:
   - the repository (the name the group lists),
   - the type (`feat`, `fix`, ...),
   - the full request text for the new lead,
   - what it depends on (another item, or nothing).

   Ask in your reply and end the turn. Before the confirmation: no `start_task` call, no `sforge start`, no
   worktree, no file change.
3. Every part gets its full request now, the dependent parts too: all of them open at the same time. A
   dependent part's request says which task it depends on; its lead agrees the interface in its spec and
   implements after the other task merges. Do not hold a part back until another merges.
4. After the confirmation, call `start_task` once per item, the current repository's part too (it becomes
   a new workshop). Never run `sforge start` for them and never start a task with a subagent.
5. Report each item (reply format below) and end. You open no workshop of your own and keep no follow-up.
   For a refused item, give its reason and a prompt to paste (section 3).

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

1. Say what that repository needs and why, and propose the item: the repository, the type, and the request
   text you would pass to `start_task`. Ask the developer to confirm it.
2. Only after the confirmation call `start_task`. Without the tool, give the prompt to paste (section 3).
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

After dispatching, one line per item: the repository, then `started` (and the conversation) or `refused` with
the reason and the prompt to paste. End with one line: the tasks go on in their own workshops; this
conversation is done.

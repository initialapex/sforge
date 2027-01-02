---
name: how
description: "Explain how existing code works, at the level a senior engineer needs to start working in it: explore the code (with parallel read-only agents when the question spans several components), then answer in the chat with an overview, the key concepts, the flow step by step, Mermaid diagrams of the components and the sequence, where things live, and the gotchas. Read-only: no task, no worktree, no file. Use when the developer asks how a subsystem, feature, or flow works, how something is structured, what happens when X, says walk me through, explain this codebase, 解釋, 怎麼運作, or 架構是什麼, or is new to an area of the code. Not for finding problems or reviewing (a study in /sforge:forge), designing a change (the ood skill), or a diagram or page to commit (the writing skill)."
---

# How

Answer "how does X work?" from the code, so that the reader has a working mental model and can start changing
that area. Nothing is written, committed, or started: the answer is the reply. Inside a workshop, read the
worktree you are in.

## 1. Scope

State in one line how you read the question, then go on; the developer redirects you if it is wrong. Then pick
the path:

| The question | Path |
|--------------|------|
| One function, class, or module | Read it, its callers, and its tests yourself. Answer in a few sentences or one short list: no headings, no diagram, only what the reader could not see at a glance |
| A flow or subsystem of several components that a handful of files covers | Read them yourself, then the full answer |
| A subsystem or architecture across many files, projects, or services | Explorers (section 2), then the full answer |

When in doubt take the smaller path; start explorers later if the code turns out to be larger.

## 2. Explore

Follow the code from what triggers the behavior to its effect: entry point, calls, the data that changes hands,
the boundaries. Read the implementation; never conclude from a name. For a reason ("why is it done twice?"),
search the history: `git log -S`, `git blame`, the merge commit's description.

With explorers: split the question into 2 to 4 slices that overlap little (for example the data model, the
runtime flow, the hardware or storage side) and start one read-only `Explore` agent per slice, all in one
message, each with the brief in [references/explorer-brief.md](references/explorer-brief.md).

Their reports are leads, not facts. Before you write, open the code yourself at the entry point, at every
hand-off between two slices, and wherever two reports disagree.

## 3. Explain

For several components, use these sections, in this order, and leave out one that has nothing to say (one
function, class, or module gets the short answer of section 1 instead):

1. **Overview**: what it is, what it does, why it exists. One or two paragraphs; a reader can stop here.
2. **Key concepts**: the few types, tasks, or services the rest needs, one line each.
3. **How it works**: the longest section. What triggers it, what happens step by step, where the data goes,
   where it decides, what happens on failure.
4. **Where things live**: the files someone needs to start working here, not every file.
5. **Gotchas**: what surprises a newcomer, sharp edges, history that explains an odd shape.

- Cite `path:line` for each step, so the reader can check it. Quote code only when the exact lines are the point.
- Name the thing that acts: "`OrderService` calls `IOrderStore.Save`", not "the service delegates to the layer".
- Say what you could not trace ("I did not find who sets X"). Never fill a gap with a guess.
- Write in the developer's language (`developerLanguage` in `.sforge.json`, otherwise the language of the
  question), headings included. Identifiers stay as they are in the code.

## 4. Diagrams

| The answer covers | Diagram |
|-------------------|---------|
| Several components | Always a component diagram (`graph LR`), in the overview |
| A flow that passes through several of them at run time | Also a sequence diagram, in How it works |
| One function, class, or module | None |

- Mermaid, with the real class, project, task, or file names as nodes. Every arrow is a call, reference, or message
  that you read in the code. State what the arrow means in one line under the component diagram.
- A dozen nodes at most and one level per diagram; split a larger one.
- In firmware, the ISRs, tasks, and queues are the participants.
- Conventions: [component diagrams](../writing/references/diagrams.md#format),
  [sequence diagrams](../ood/references/diagrams.md#sequence-diagram).
- A terminal shows the Mermaid source, not the picture, so the text must be complete without the diagram.

## Boundaries

- Problems you notice on the way: at most a line each under Gotchas. Asked to judge the architecture or find
  problems, offer a study in `/sforge:forge`; its review has the checklists and the evidence rules.
- Asked to keep the explanation in the repository, use the `writing` skill: it decides what is worth committing
  and how a committed diagram stays current.

---

Adapted from how (https://github.com/poteto/how), MIT License, Copyright (c) 2026 Lauren Tan.
See THIRD_PARTY_NOTICES.md.

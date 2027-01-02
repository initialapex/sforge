# The req file

Each workshop has one req file at `<worktree>/.sforge/req.md`. It is never committed: it lives only in
the worktree and is deleted with it. The app and `sforge check spec` read it, so keep this format
exactly. Use slugs (lowercase words joined by hyphens) as entry names; never number entries.

````markdown
---
sforge-req: 1
id: 20261206-device-refresh
title: "Device list does not refresh after reconnect"
type: fix
phase: spec
branch: fix/device-refresh
base: develop
created: 2026-12-06T09:00:00+08:00
---

## Goal

One or two sentences in your own words: the problem to solve or the outcome wanted.

## Decisions

### refresh-trigger
- decision: The list refreshes when DeviceService raises Reconnected.
- why: The service already knows the connection state; polling would add delay.
- by: developer
- evidence: (optional) path, prototype result, or link
- source: (optional) 20261206-0915-device-states#20261206011742315-9c41ab
- review: (optional) needed
- review-why: (optional) changes the public interface of DeviceService

## Design

### refresh-classes
- kind: class
- title: Who refreshes the device list
- why: DeviceService raises Reconnected already; only the list changes.

```mermaid
classDiagram
    class DeviceListViewModel {
        <<changed>>
        -OnReconnected()
    }
    class DeviceService {
        +event Reconnected
    }
    DeviceListViewModel --> DeviceService
```

### reconnect-before
- kind: sequence
- title: A device reconnects, before
- flow: reconnect
- state: before
- why: Nobody handles the event, so the list keeps the old state.

```mermaid
sequenceDiagram
    participant Driver
    participant Service as DeviceService
    Driver->>Service: Connected(id)
    Service->>Service: raise Reconnected
```

### reconnect-after
- kind: sequence
- title: A device reconnects, after
- flow: reconnect
- state: after
- why: The list handles the event and loads the devices again.

```mermaid
sequenceDiagram
    participant Driver
    participant Service as DeviceService
    participant List as DeviceListViewModel
    Driver->>Service: Connected(id)
    Note over Service,List: changed: the list handles the event
    Service->>List: Reconnected
    List->>Service: GetDevices()
```

## Acceptance

### device-list.reconnect-refresh
- level: auto
- review: no
- given: One simulated device is connected.
- steps:
  1. Disconnect the device -> the list shows it as Offline.
  2. Reconnect it -> within 2 seconds the list shows it as Online, and the selection is kept.
- evidence: DeviceListTests.Reconnect_RefreshesDeviceList

## Open

### offline-detection
- question: How does the program decide that a device is Offline?
- cause: The list must show Offline, but nothing defines it yet. The refresh depends on it.
- options: no heartbeat for a while | the driver's disconnect event
- tradeoffs:
  1. Pros: works for every device type. Cons: Offline shows with a delay.
  2. Pros: Offline shows at once. Cons: network devices never raise it.
- recommend: 1
- why: The driver raises disconnect only for USB devices; network devices just go silent.
- if-wrong: Only the detection changes; the list and its tests stay.
- source: 20261206-0915-device-states#20261206013308004-2f7e10

### offline-timeout
- question: After how long without data is a device shown as Offline?
- cause: Too short shows false alarms, too long hides a lost device.
- options: 10 s | 30 s | 60 s
- tradeoffs:
  1. Pros: a lost device shows fast. Cons: one late heartbeat shows Offline.
  2. Pros: tolerates two lost heartbeats. Cons: a lost device shows after 30 s.
  3. Pros: hardly any false alarm. Cons: a lost device looks fine for a minute.
- recommend: 2
- why: The device sends a heartbeat every 10 s; 30 s tolerates two lost heartbeats.
- evidence: (optional)
- after: offline-detection

## Progress

(written by sforge from the playbook: one checkbox line per step; change it only with `sforge progress set`)
````

## Fields

| Section | Field | Values |
|---------|-------|--------|
| frontmatter | `phase` | `spec`, `target`, `implement`, `verify`, `integrate`, `pr`; a study: `plan`, `work`, `report`. Change it only with `sforge phase set <phase>` |
| frontmatter | `at` | a study only: the commit it started at (`sforge start --at <ref>`, or the base tip). Its close needs no commits beyond it |
| Decisions | `by` | `developer` (class B, the developer answered) or `agent` (an implementation choice worth keeping) |
| Decisions | `evidence` | optional, except for a decision that rests on how an outside program behaves (Claude Code, git, gh or glab, a compiler or SDK, an installer): then the trial run that showed it, as the command and what it printed or did (spec gate, step 1). Documentation and memory are not evidence for such a decision |
| Design | (section) | the diagrams of [design-diagrams.md](design-diagrams.md), one per entry, each in a `mermaid` block under the fields. The heading stands between Decisions and Acceptance; add it when it is missing |
| Design | `kind` | `class`, `sequence`, or `none` (no diagram, only `why`) |
| Design | `title`, `why` | `title` is optional. `why` is one line that says what to look at; `none` must have it: why the task has no diagram |
| Design | `flow`, `state` | only for a `sequence`: the name of the flow, and `before` or `after`. The two with the same `flow` are a pair, which the app shows side by side; a new flow has only `after` |
| Acceptance | (section) | every type but a study, whose report and its evidence take the place of acceptance cases |
| Acceptance | entry name | the case id `<feature>.<case>`, for example `device-list.reconnect-refresh` (T4-2). The same id tags the tests and appears in the feature map and the PR |
| Acceptance | `level` | `auto` (unit or integration test), `agent` (the agent drives the real program), `manual` (only a person can act or see; list what the agent observes meanwhile) |
| Acceptance, Decisions, Design | `review` | `no`, `needed` (the entry meets a low-confidence condition and waits for the developer), `done` (the developer reviewed it at a review stop). Every case has it; a decision or a diagram only when it meets a condition. It asks the developer to look at something that is settled; a class B point that is not settled is an Open entry instead |
| Acceptance, Decisions, Design | `review-why` | with `review: needed`: the condition it meets, in a few words of the developer's language. The app shows it as the reason to look |
| Acceptance | `why-manual`, `watch-for` | optional, for a `manual` case, one line each: why only a person can judge it, and what is easiest to misjudge. The question to the developer shows both |
| Open | `cause`, `tradeoffs`, `if-wrong`, `recommend` | the content of the question, in the form of [decision-format.md](decision-format.md). An older entry without the first three, or with an option's name in `recommend`, stays valid |
| Open | all | one entry per question; when answered, write the answer as a Decision with `by: developer` (keeping its `source`) and delete the question |
| Open, Decisions | `source` | optional: `<thread id>#<message id>`, the meeting-room message the entry came from, usually a role's `decision-request` ([meeting.md](meeting.md)). The message id is the one `sforge thread read` prints after `id`. `sforge check spec` fails when the form is wrong, the thread is not in `.sforge/threads/`, or the message is not in the thread. `sforge req show --json` returns it, so the app links the decision to its discussion, and close's archive notes which decision came from which thread |
| Open, Decisions | `comment` | optional: `c<n>`, the developer's comment on a spec line that the question came from ([review-stops.md](review-stops.md)). The app shows the question in that comment's thread. Keep it when the answer becomes a Decision |
| Open | `after` | optional: the slug of the Open entry this question waits for, because its options depend on that answer. It is not asked until that entry is answered (rounds, class B in the forge skill) |

## Rules

- Goal is written in your own words, so a misunderstanding shows before any code exists.
- Open must be empty, and no case may stay at `review: needed`, before the target phase (`sforge check spec`).
  No decision or diagram may stay at `review: needed` either; the CLI does not check those, you do.
- In Design, the opening and the closing fence of a diagram start at column 0. One diagram per entry, every entry name
  once, and one `before` and one `after` per `flow`.
- Never put the Design section or a diagram inside an HTML comment: a commented-out `## Design` hides the real section
  without an error, and the `-->>` of a sequence diagram ends the comment early.
- Low-confidence conditions (P-03): vague wording in the requirement (what it leaves open about visible behavior or
  an interface is a question for Open first); no existing pattern in the repository;
  hardware, external devices, or services that the agent cannot run; a crossed module boundary or a changed
  public interface that the developer settled or that follows an existing pattern (a new method with the signature of
  its neighbors; any other one is a question for Open); prototypes without a clear winner; the same problem failed twice.

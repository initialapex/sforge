# Changelog

## v0.12.0 (2027-01-02)

The pins stay at sforge CLI 0.9.0 and sforge app 0.10.0.

### Features

- explain how existing code works, with diagrams, in the new `/sforge:how` (#59)

## v0.11.0 (2027-01-01)

It pins sforge app 0.10.0 (a figure for the new test lead, tables and headings in the card of a stopped agent, and summaries without markdown marks). The sforge CLI stays at 0.9.0.

### Features

- tell the implementer which skills and mockup to read (#57)
- let a test lead scope the rounds and run the full tests once before the PR (#58)

## v0.10.0 (2026-12-31)

It pins sforge CLI 0.9.0 (a release packages its tag and merges main back into develop, and an unaffected case keeps its pass with `sforge verify carry`) and sforge app 0.9.0 (the app version on the title bar, what each agent does now in its bubble, figures for the roles that review a spec, and no quick notes or Issues page any more).

### Features

- verify only the affected cases again and find every problem in one round (#56)

### Fixes

- close the workshop only after the publish answer (#53)
- ask in the conversation when the host refuses a plugin script (#54)
- package the tag and merge main back into develop (#55)

## v0.9.0 (2026-12-30)

It pins sforge CLI 0.8.0 (a red frame on the screen while `sforge ui` drives a program, unless `--no-banner` turns it off) and sforge app 0.7.0 (idle conversations stop and resume on the next message, a button that opens the program for a manual check, and less load from the app and its agents).

### Features

- show the test banner only during automatic runs (#51)

### Fixes

- draw mockups with the project's own theme and compare the program with them (#52)

## v0.8.0 (2026-12-29)

It pins sforge CLI 0.7.0 (no close deletes uncommitted files unasked, and a result can name the commit that was inspected) and sforge app 0.6.0 (the workspace list beside the open workspace, cards that say enough to decide, notifications, pasted pictures and files, and each agent's conversation).

### Features

- write questions, summaries and notes that a card can carry (#50)

## v0.7.1 (2026-12-23)

It pins sforge app 0.5.0 (one list of work for every repository of a group, what waits on top, and no inbox page any more); the sforge CLI stays at 0.6.1.

## v0.7.0 (2026-12-23)

It pins sforge app 0.4.0 (tasks that a chat opens with open_task, a model picker for new agents, copy buttons in a conversation, and PR / MR links); the sforge CLI stays at 0.6.1.

### Features

- dispatch a request to the group's repositories (#48)

### Fixes

- dispatch through sforge-app's open_task tool (#49)

## v0.6.0 (2026-12-21)

It pins sforge CLI 0.6.1 (tracker issues, and a push is judged by the repository it acts on) and sforge app 0.3.0 (sketch tab and review stops, the issues page, several repositories together, and no agent without the guard).

### Features

- round the icon tile to a quarter of its side (#45)
- stop the spec phase for the developer's review (#46)

### Fixes

- name zip entries with forward slashes (#43)
- ask about risky commands when the guard cannot answer (#47)

### Other changes

- start a task from an issue (#44)

## v0.5.0 (2026-12-18)

### Features

- ask the PR card and the local merge with AskUserQuestion (#40)
- talk to the developer in the `"developerLanguage"` of `.sforge.json`; `/sforge:setup` asks for it (#42)
- pin sforge CLI 0.5.0 and sforge-app 0.2.0 (#42)

### Other changes

- keep each Progress entry to one short line (#39)
- keep each step's first sentence under the lint cap (#41)

## v0.4.2 (2026-12-17)

### Fixes

- the offline package no longer carries the whole source archives of the companion skills (`upstream-0`, `upstream-1` at the top of the zip since v0.1.0); the installer never used them

## v0.4.1 (2026-12-17)

It pins the final releases sforge CLI 0.3.0 (the same as 0.3.0-alpha5) and sforge app 0.1.0 (adds to 0.1.0-alpha2: quick notes from the tray, abandoning a workspace from the app, and the permission mode of its sessions).

### Other changes

- test(evals): verify a WPF task by clicking its window with sforge ui (#38)

## v0.4.0 (2026-12-17)

It pins sforge CLI 0.3.0-alpha5 (a close or abandon stopped by a locked worktree folder finishes when run again) and sforge app 0.1.0-alpha2 (start chats from the app's 對話 page, pick the UI language, read-only decision cards).

### Features

- add the study type for reviews and analyses (#37)

## v0.3.1 (2026-12-16)

It pins sforge CLI 0.3.0-alpha3 and sets `"preReleases": false` for this repository: from this release on, the plugin is released only as a final version X.Y.Z (#36). The sforge app stays at 0.1.0-alpha1.

### Other changes

- pin sforge CLI 0.3.0-alpha3 and release the plugin only as final versions (#36)

## v0.3.0 (2026-12-16)

It pins sforge CLI 0.3.0-alpha2 and, new in this release, sforge app 0.1.0-alpha1: the offline package installs the app with a Start menu shortcut, and `/sforge:app` opens a repository in it (#35).

### Features

- record which meeting message an Open entry came from (#29)
- open the submodule PRs before the root PR (#34)
- install the sforge app with the plugin and the offline package (#35)

### Other changes

- tell sforge hook refusals from host refusals (#30)
- give the lead the host refusal stop rule in every playbook (#31)
- add the sforge logo, icons, and brand guide (#32)
- fail the generator when small-size renders break (#33)

## v0.2.0 (2026-12-09)

It pins sforge CLI 0.2.0 (#23, #25, #27).

### Features

- The ui-ux role and the lead's meeting room: the lead opens a design thread, `sforge meet run` wakes ui-ux in the background, ui-ux answers with an HTML mockup in `.sforge/scratch/` and asks the developer's choices as decision-requests, and the lead writes the accepted design into the req file (#24, #28)
- The task archive: `close` keeps the req file, the meeting records, and the mockups in `.sforge/archive/<id>/`; abandoning a task asks for the reason together with the confirmation (#26)

### Fixes

- Name the tagged commit in the offline package (#21)
- Install the marketplace under `%USERPROFILE%\.sforge`, and log glab in outside the desktop app (#22)

## v0.1.0 (2026-12-08)

The first release. It pins sforge CLI 0.1.0-alpha6.

### Features

- The forge workflow: tasks in their own worktree through the feat, fix, refactor, perf, docs, hotfix, and chore playbooks (spec, target, implement, verify, integrate, PR), with locked acceptance tests, verification evidence, and guard hooks for irreversible actions
- `/sforge:setup`: deploys sforge into a repository and installs the CLI (`--cli`); detects GitHub, self-hosted GitLab, or no platform
- Verify tools and skills: `sforge ui` (WPF by AutomationId), `sforge serial`, `/sforge:verify-setup`, `/sforge:verify-maintain`
- `/sforge:release`: Git Flow releases with pre-release tags, the CHANGELOG, and one confirmed finish
- The offline package, which installs the plugin and its CLI without network access, and reinstalls on update
- Version from git tags for MSBuild, ESP-IDF, and firmware (`/sforge:git-version`) (#2)
- The lessons skill and the integrate review (#4)
- Behavior evals of the workflow skills and their runner (#5)
- The release package script, used by setup and release (#8)
- Testing knowledge skill (#9)
- Writing knowledge skill (#10)
- Knowledge skill for WPF MVVM with an architecture test (#11)
- Bundle glab in the offline package (#12)
- Knowledge skill for MaterialDesignThemes styling (#13)
- Knowledge skill for object-oriented design (#14)
- Ask class B questions in rounds by dependency (#15)
- The ui-ux skill with HTML mockups and AutomationIds (#16)
- The firmware C skill with the test command interface (#17)
- Try decisions that rest on an outside program before the spec gate (#19)

### Other changes

- Set up sforge in this repository (#1)
- The verifier records with `--by verifier` (#7)
- Link the third-party skills as companion plugins: sforge-skill-dev, sforge-web, sforge-ui (#18)
- Pin sforge-cli v0.1.0-alpha3 (#3), v0.1.0-alpha4 (#6), and v0.1.0-alpha6 (#20)

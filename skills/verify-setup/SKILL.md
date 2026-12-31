---
name: verify-setup
description: "Create a project's verify skill (.claude/skills/verify-<app>/): how to launch the program or flash the device, check that it is worth driving, drive it the way a user does with sforge ui (WPF) or sforge serial (firmware), capture evidence, and clean up, plus a feature map seeded with the 3-5 main features, each driven once for real. Use when a task has agent-level acceptance cases and the project has no verify skill, or when the developer asks to set up verification, a verify skill, or a feature map for a project."
---

# Set up a project's verify skill

A verify skill lets any agent drive the real program and prove behavior with no setup conversation. You write
it for an agent that reads it cold, mid-task, and has never seen the app. It is committed to the project, so
run this as a `chore` task through `/sforge:forge` (task name `verify-setup`), not as a direct commit.

The sforge executable is `<plugin>/tools/sforge.exe`; the plugin folder is two levels above this skill's folder.

## 1. Interview the repository, not the developer

Answer from the code; ask the developer only what you cannot observe (class B when it is a decision):

- **Surface:** what does a user touch? A WPF window, a CLI, a device over a serial port, a USB device, an API.
- **Launch:** the exact build and start command (WPF: the built `.exe`; firmware: build and flash, for example
  `idf.py -p <port> flash`). Where test data goes so a run never touches the developer's own settings.
- **Drive:** WPF with `sforge ui` (AutomationId only, never coordinates); firmware with `sforge serial`
  (commands and expected replies); existing test harnesses first.
- **Observe:** control tree snapshots, screenshots, serial logs, files written, values read back.
- **Isolate:** can two instances run side by side? If not, say so: refuse to drive an instance this run did not start.

If the program does not build or start as it is, fix that first or report exactly why.

## 2. Write `.claude/skills/verify-<app>/SKILL.md`

Frontmatter: `name: verify-<app>` and a `description` that names the app, its surface, and when to use it.
Sections, each with this repository's real commands (no placeholders):

| Section | Content |
|---------|---------|
| Launch | The command that starts the program from a clean state, and how to tell it is ready. WPF: `sforge ui launch <exe> --args "..."` with an isolated data folder. State both launches: automatic runs keep the red "do not touch" frame; the launch for the developer's manual cases adds `--no-banner`. Firmware: build, flash, then wait for the boot line |
| Doctor | One check that answers "is this instance worth driving": `sforge ui doctor`, or `sforge serial doctor --port <port> --version <build version>` (the firmware must answer `version`) |
| Drive | The commands with this app's real AutomationIds or serial commands |
| Sweep | Only for a program with windows: the combinations in which every screen is checked ([how they are used](../forge/phases/verify.md#sweep-the-screens)). List the window sizes (the default and the minimum that the program sets, each as width x height; say so when it sets no minimum), languages, and themes that the code really supports, and how to switch each: a launch argument, a setting, a control. `sforge ui` cannot resize a window: ship a helper script when the program has no way to set its size. Then list the combinations to check, not the full product when it is large: size and language break the layout, a theme only the colors, so take each language in each size with one theme, and each further theme in one size |
| Evidence | What to capture and where: `.sforge/evidence/<case id>/` in the workshop. A control tree or serial log, a screenshot that shows the app's title, and a value read back another way. Only a final screen is not proof |
| Cleanup | `sforge ui close`, or stop what this run started, as soon as the run is done, also after a manual case. Never kill by process name. Evidence survives cleanup |
| Helpers | Any script the skill ships, with its invocation |

## 3. Seed the feature map

Write `.claude/skills/verify-<app>/features/README.md` (an index, the common preconditions, the driving
conventions, the proof rules) and one file per user-visible feature, for the 3-5 main features:

```markdown
# <Feature>
<One paragraph: what a user sees.>

## Entry points
- <every way a user reaches it: menu, button, shortcut, serial command>

## Cases

### <feature>.<case>  [auto | agent | manual]
- Preconditions: <state the case needs>
- Steps:
  1. <user action> -> `<command>` -> <observable result>
- Evidence: <test name, or what to capture>

## States
default / loading / empty / error / disabled ... (mark the ones that do not apply n/a)

## Gotchas
- <traps that waste or invalidate a run>
```

Rules:

- Case ids are `<feature>.<case>`, the same ids that tests, req files, and PRs use (T4-2).
- Record the current behavior, not wishes. Behavior that looks like a bug is recorded as it is and reported
  to the developer.
- A case enters the map only after you drove it once for real. Never weaken a case to make it pass.
- Every entry point gets its own steps; one convenient entry point does not stand in for the others.

## 4. Prove the skill before handing it over

Follow the new skill end to end once, as the next agent would: launch, doctor, drive one mapped feature,
switch to each combination of `Sweep`, capture evidence, clean up, and confirm the evidence is still there. A skill that was never run is a draft.
Fix what fails and clean up after every failed attempt.

## Reply

The skill path, the features mapped, the one feature proven with its evidence, and what could not be driven
and why. Point to `/sforge:verify-maintain` for keeping the map current.

---

Adapted from pstack's create-verification-skill (https://github.com/cursor/plugins/tree/main/pstack),
MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.

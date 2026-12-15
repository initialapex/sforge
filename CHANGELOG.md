# Changelog

## Unreleased

It needs a sforge CLI with `sforge pr submodules` (initialapex/sforge-cli, feat/submodule-pr-link).

### Features

- The pr phase opens the submodule PRs or MRs first: it pushes each submodule whose pointer the task changed, opens its PR (gh) or MR (glab) against that submodule's target branch, lists the links, and stops until the developer merges them; then it points the root at the merged commits (squash merges included) and opens the root PR. One level of submodules; mixed GitHub/GitLab is not supported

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

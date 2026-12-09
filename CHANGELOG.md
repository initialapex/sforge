# Changelog

## v0.2.0 (2026-12-09)

### Features

- the ui-ux role and the lead's meeting room (#24)
- the archive at close and the reason at abandon (#26)

### Fixes

- name the tagged commit in the offline package (#21)
- install the marketplace under %USERPROFILE%\.sforge and log glab in outside the desktop app (#22)
- ask the developer's choices as a decision-request, not inside the proposal (#28)

### Other changes

- pin sforge-cli v0.2.0-alpha1 (#23)
- pin sforge-cli v0.2.0-alpha2 (#25)
- pin sforge-cli v0.2.0 (#27)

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

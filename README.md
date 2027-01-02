<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/brand/svg/sforge-logo-on-dark.svg">
  <img alt="sforge" src="assets/brand/svg/sforge-logo-on-light.svg" height="56">
</picture>

# sforge

sforge (software forge) is a Claude Code plugin for a spec-first, test-first way of building software
with agents. Each task gets its own git worktree; requirements are settled with the developer, acceptance
tests are written and locked before the implementation, a separate agent verifies the result with
evidence, and hooks stop irreversible actions until the developer confirms them.

> Status: early development. Only the parts listed below work today.

## What works now

| Part | Description |
|------|-------------|
| `/sforge:setup` | Deploys sforge into a repository: `.sforge.json`, `.gitignore` entries, git hooks |
| `/sforge:forge` | Starts, resumes, or lists tasks. Each task runs in its own worktree through a playbook (feat, fix, refactor, perf, docs, hotfix, chore): spec, target, implement, verify, integrate, PR. A study (code review, analysis, investigation) runs the steps the agent plans and ends in an HTML report instead of a PR. A task that moves submodule pointers opens the submodule PRs first and the root PR after they merge |
| `/sforge:app` | Opens the repository in the [sforge app](https://github.com/initialapex/sforge-app) (Windows desktop: what waits for the developer and every workshop), installing the version this plugin pins in `tools\sforge-app.json` under `%USERPROFILE%\.sforge\app\versions\` with a Start menu shortcut |
| `/sforge:release` | Git Flow releases: recommends the version, tags alpha, beta, and rc pre-releases, opens `release/vX.Y.Z` with the version files and CHANGELOG updated, verifies, then merges into main, tags, packages the tag, merges main back into develop, and pushes after one confirmation. Hotfixes finish the same way |
| `/sforge:git-version` | Takes a project's version from its git tags: copies the generator scripts into the project (so builds never need sforge) and wires them into MSBuild C# and C++, ESP-IDF (PROJECT_VER and `version.h`), or a firmware pre-build step that writes `version.h`; `sforge version check` reports copies that are older or changed |
| `/sforge:release-package` | Makes the release zip with one script: copies `New-ReleasePackage.ps1` into the project and writes its `package.psd1` with the developer (which files ship, one zip per platform), for MSBuild and ESP-IDF, and sets the `packageCommand` that builds first; `/sforge:release` runs it on a clean checkout of the tag and reports each zip with its SHA256 |
| `/sforge:how` | Explains how existing code works: an overview, the flow step by step with file and line, Mermaid component and sequence diagrams, where things live, and the gotchas. Read-only, in the chat; parallel agents explore when the question spans many files |
| Principles | 27 principle skills that the playbooks apply and name in their reports |
| Knowledge skills | `testing`: tests tagged with the acceptance case ids, the red check, characterization tests before changing untested code, hand-written fakes, ViewModel and FlaUI UI tests, host-side C tests with the project's own toolchain. `writing`: commit messages and PR descriptions that keep the reasons, short developer documents that link to or generate what the code holds, Mermaid diagrams generated from the code. `mvvm`: WPF MVVM on modern .NET, .NET Framework, and Visual Studio 2012 toolchains, and an architecture test that fails when a ViewModel uses UI types, blocks on a task, or has async void. `wpf-theme`: MaterialDesignThemes setup, theme brushes, light/dark switching, fonts for Chinese text, DialogHost and Snackbar, the app shell, plain WPF styles for projects without the toolkit, and a test that fails on hard-coded colors, static theme brushes, and 4.x names in the XAML. `ood`: class responsibilities, patterns (with when not to use them), domain models, refactoring in small tested steps, error handling, design reviews with checklist ids, and the built-in .NET analyzers for `throw ex;`, catch-all handlers, and unsealed classes. `ui-ux`: easy to use versus easy to learn (recorded once in `CLAUDE.md`), HTML mockups whose `data-id` values become the WPF AutomationIds, screen states, layout, wording, accessibility, UX reviews with checklist ids, and the operation manual kept true with every change. `fw-c`: layered firmware in C with objects built from ops tables, ISR hand-off, static memory, the six platforms (ESP32, STM32, Nordic, NXP, FX2, FX3) and USB devices, reviews with checklist ids, and the test command interface (`version`, `READY`, test-only commands) that `sforge serial` drives. Claude uses them by itself when the work needs them |
| `/sforge:lessons` | Records the corrections the developer makes (on this machine only, never in git), finds the kinds of mistakes that repeat, proposes a structural fix for each (analyzer, test, hook, architecture), keeps the repository's rule table, and exports the lessons about sforge itself as a file without project details |
| Agents | `sforge:implementer` writes code; `sforge:verifier` checks every acceptance case independently, and after a later commit only the affected ones again; `sforge:test-lead` decides which ones those are, and whether a change to an open PR needs the full tests; `sforge:ui-ux` designs screens as HTML mockups in `.sforge/scratch/` |
| Meeting room | For a discussion (the GUI design of a task, or a role the developer asks for) the lead opens a thread in the task, and `sforge meet run` wakes one role session at a time (`ui-ux`, `implementer`, `verifier`) until the lead or the developer is needed; the lead writes what is decided into the spec |
| Design diagrams | The spec of every task that changes code shows its design before the first question: a class diagram that marks what is new or changed, and, when a flow changes, a sequence diagram of it before and after. The implementer builds what they show, and the pull request shows them as they were built |
| Review stops | The spec phase waits for the developer at every mockup version, at low-confidence items that come with questions, and before the spec is final (not for a `chore` or `fix` without questions or low-confidence items). The developer answers in sforge-app (accept, sketch, comment on spec lines, approve) or in the conversation |
| Test lock | The failing acceptance tests are committed with a `Sforge-Target` trailer and locked: hooks ask before an edit changes one, the commit-msg hook rejects a commit that changes one without a `Sforge-Unlock` trailer, and `sforge lock check --head` does the same in CI |
| Verify tools | `sforge ui` drives WPF apps by AutomationId (FlaUI): launch, tree, click, type, select, read, wait, screenshot. `sforge serial` talks to devices: expect a reply, record a log, check the firmware version. `/sforge:verify-setup` and `/sforge:verify-maintain` create and maintain a project's verify skill and feature map |
| AutomationId check | Operable WPF controls need an AutomationId; checked right after each XAML edit and with `sforge check automation-id` |
| Guard hook | Asks the developer before a push to a protected branch, a force push, a release tag, a PR merge, an eFuse burn, a full flash erase, and similar actions. While the CLI is missing or does not answer, for example after a plugin update, it asks by a simple word check instead, which also asks about some harmless commands |
| Session hooks | Add the core rules and the current task to each session; keep each task's state file current |
| Language servers | `csharp-ls` and `clangd` settings (install the servers separately) |


## Requirements

- Windows x64
- git 2.40 or later
- Claude Code

The bundled `tools/sforge.exe` is self-contained; .NET does not need to be installed.

## Install

```
claude plugin marketplace add <path or URL of this repository>
claude plugin install sforge@sforge
```

Then run `/sforge:setup --cli` once to download the sforge CLI, and `/sforge:setup` in each repository that
should use sforge. `/sforge:app` downloads the app the first time it opens it.

### Companion plugins (third-party skills)

The same marketplace lists three companion plugins. Each one links to skills of another repository at a
pinned commit; nothing of them is copied into this repository.

| Plugin | Skills | Source |
| --- | --- | --- |
| `sforge-skill-dev` | `skill-creator` | anthropics/skills, Apache-2.0 |
| `sforge-web` | `frontend-design`, `webapp-testing` | anthropics/skills, Apache-2.0 |
| `sforge-ui` | `extract-taste`, `baseline-ui`, `fixing-accessibility` | ibelick/skills, MIT |

```
claude plugin install sforge-skill-dev@sforge
claude plugin install sforge-web@sforge
claude plugin install sforge-ui@sforge
```

The skills are then called `sforge-web:frontend-design` and so on. If the same skills are installed from
another marketplace as well (for example `example-skills`, `ui-skills`, or `cc-skills`), uninstall that copy
so that each skill is listed once.

To move a companion to a newer upstream commit (done by hand, on a branch):

1. Pick the commit of the upstream repository and read the changes of the listed skill folders, their
   licenses included.
2. Set the new `sha` in every entry of that repository in `.claude-plugin/marketplace.json`.
3. Set the same commit in that repository's section of `THIRD_PARTY_NOTICES.md`, and its license if it changed.
4. Run `dotnet test tests\Sforge.Scripts.Tests`, install the plugin from the branch folder, and build the
   offline package once to see that the skills still arrive.

### Offline (no GitHub access)

Use the offline package `sforge-offline-v<version>.zip`, which contains the plugin, the CLI, glab (the
GitLab CLI, used when no `glab` is on PATH; its version is pinned in `tools\glab.json`), the three
companion plugins under `plugins\`, and the sforge app in `app\`. Extract it and run
`powershell -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1`, which installs sforge and the companions
with the same names as online, and the app with its Start menu shortcut (`-SkipApp` leaves the app out); see the
README inside the zip.
Build a package with `scripts\New-OfflinePackage.ps1` (it downloads the CLI, glab, the app, and the pinned commits
of the companions, so it needs GitHub access). `-AppPath <zip> -AllowUnverifiedApp` packages a local app build.

To pin a new app release, set its version and the SHA256 of `sforge-app-v<version>-win-x64.zip` in
`tools\sforge-app.json`.

## A model for the designer

The `ui-ux` role draws mockups and reads the developer's sketches, so it works best with a model that sees images.
When your main model takes only text, give the role another one in `.sforge.json`:

```json
{
  "roles": {
    "definitions": {
      "ui-ux": { "model": "sonnet" }
    }
  }
}
```

`model` is any name that `claude --model` accepts in your setup. `sforge role list` shows the model in effect. It
applies to the roles that `sforge meet run` starts. Without a model that sees images, mockups and screens are checked
by their measured values instead, and the reports say so.

## Developing sforge: skill evals

`evals/<case>/case.yaml` holds behavior evals of the workflow and knowledge skills in the `claude plugin eval` format.
`claude plugin eval` cannot grant Bash or PowerShell on Windows, so a runner runs them with headless Claude Code
in a throwaway repository per case (each case is a real, paid run; under USD 1 for most cases, tens of USD for all of them; the firmware design cases cost USD 2-4 each):

```powershell
dotnet run --project evals\runner\Sforge.SkillEvals -- --max-cost-usd 15 [--case "lessons-*"] [--keep-temp]
dotnet run --project evals\runner\Sforge.SkillEvals -- --regrade evals\results\<run>   # grade again, no agent runs
```

A case whose `execution` has `answers` (a question regex and the option number to pick, or the `text` typed under Other) or `deny` (command
regexes) runs with a permission tool that answers AskUserQuestion and declines the matched commands, the way the
developer would; its calls go to `traces\<case>.permissions.jsonl`.
A case with `execution.app_tool` (`opened` or `refused`) also gets a stand-in for sforge-app's
`mcp__sforge_app__open_task`, which opens nothing and answers that way; its calls go to `traces\<case>.open-task.jsonl`.
The plugin under test needs a `tools\sforge.exe` with the commands the skills call (`--plugin <folder>`).
The agent loads only the plugin under test: the runner leaves out the user's settings, so the plugins installed
for the developer do not take part.
Cases tagged `desktop` drive a real WPF window with `sforge ui`: run them from an unlocked desktop session and
leave the mouse and keyboard alone meanwhile.
The report goes to `evals\results\` (not committed); `evals\` is left out of the offline package.

## License

MIT. See [LICENSE](LICENSE) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

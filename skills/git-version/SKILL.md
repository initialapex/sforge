---
name: git-version
description: "Take a project's version from its git tags instead of from files: copy the version generator that sforge ships (Update-GitVersion.ps1 with GitVersion.targets for MSBuild or GitVersion.cmake for CMake) into the project, wire it into the build (MSBuild C# and C++, ESP-IDF PROJECT_VER and version.h, a firmware pre-build step in Keil, STM32CubeIDE, or IAR that writes version.h), remove the old places that carried the version, or update copied scripts that sforge version check reports as older or changed. Use when the developer wants the version to come from git tags, asks for automatic or tag-based versioning, says builds show a wrong or stale version, wants a generated version header, assembly version, or PROJECT_VER, or when sforge setup or sforge release reports that the version has no source or that the generator scripts are older."
---

# Version from git tags

The version of a project is the highest version tag (`vX.Y.Z`, `vX.Y.Z-beta4`, ...) that `HEAD` contains.
The build reads it and writes it into generated files that git ignores, so no commit ever changes a version
and a release is just a tag.

The scripts are **copied** into the project, never referenced from this plugin: colleagues without sforge,
build servers, and old checkouts must build. A build needs only git and Windows PowerShell 3.0 or later (or
PowerShell 7) on the machine.

The plugin folder is two levels above this skill's folder; the CLI is `<plugin>/tools/sforge.exe`, written
`sforge` below. Read before converting:

- [references/generator.md](references/generator.md): the version written in each state, the tags that count,
  the output formats.
- [references/toolchains.md](references/toolchains.md): the wiring for each toolchain and the old version
  places to remove.

## Before you start

1. Run `sforge version check --json` in the repository. It reports `toolchains` (`msbuild`, `esp-idf`,
   `firmware`), the version `source` (`git-version`, `files`, `none`), and the state of copied scripts.
2. A toolchain that is not listed in references/toolchains.md is not supported here: say so; do not improvise
   a generator.
3. Find every place the version lives today (references/toolchains.md lists them per toolchain). A second
   source of the version is the bug this skill exists to prevent.
4. The change goes through a `/sforge:forge` task of type `chore` named `git-version` when `.sforge.json`
   exists; otherwise edit the repository after the developer agrees.

## Convert

1. Copy from this skill's `scripts/` into the project's `tools/` folder, unchanged (the developer may choose
   another folder):

   | Toolchain | Files |
   |-----------|-------|
   | msbuild (C#, C++) | `Update-GitVersion.ps1`, `GitVersion.targets` |
   | esp-idf | `Update-GitVersion.ps1`, `GitVersion.cmake` |
   | firmware with an IDE project (Keil, STM32CubeIDE, IAR) | `Update-GitVersion.ps1` |
   | firmware with plain CMake | `Update-GitVersion.ps1`, `GitVersion.cmake` |

   Each file carries `sforge-script: <file> <version>`, which `sforge version check` compares.
2. Wire it into every project that builds a binary, as references/toolchains.md says for the toolchain.
3. Remove the old version places, and add the generated files to `.gitignore`.
4. In `.sforge.json`, remove from `versionFiles` every file whose version the generator replaces.
5. With no version tag yet, the build writes `0.1.0-unknown`. Tell the developer; tagging the current version
   is part of a release (`/sforge:release`), not of this task.
6. Acceptance cases of the chore, each run, never claimed from reading files:
   - the build passes, and `git status --porcelain` is empty after it;
   - on a commit tagged `vX.Y.Z` the binary carries `X.Y.Z` (assembly file version, PROJECT_VER in the build
     log `App "<name>" version: X.Y.Z`, or `VERSION_STRING` in `version.h`);
   - one commit later it carries `X.Y.Z-1-g<sha>`.
7. Write in the project's README (build section): the version comes from git tags through `tools/`, a new
   project file needs the same wiring, and the machine needs git and PowerShell.

## Update the copied scripts

Run this when the developer asks, when `sforge setup` or `sforge release start` reports a script, or before
changing a project that already uses the generator.

`sforge version check` gives each copy a state; report it and change nothing without the developer's go-ahead:

| State | Meaning | Offer |
|-------|---------|-------|
| `older` | The copy has an older `sforge-script` (or `ss-build-script`, `ss-workflow-script`) version | A `chore` task that copies the new files unchanged |
| `modified` | Same version, different content: someone changed it in the project | Ask; an update would overwrite that change |
| `missing` | A file the toolchain needs is not tracked | The conversion is unfinished, or the project does it another way: ask |
| `newer` | The copy is newer than this plugin | Nothing; suggest updating the plugin |
| `current` | Same as bundled | Nothing |

## Reply

The toolchains found, the files copied and wired, the old version places removed, the build evidence for each
acceptance case, and what the developer still has to do (the first tag, wiring that could not be built here).

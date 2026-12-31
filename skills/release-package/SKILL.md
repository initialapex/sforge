---
name: release-package
description: "Make a project's release zip with one script instead of by hand: copy the package script that sforge ships (New-ReleasePackage.ps1) into the project, write its package.psd1 with the developer (which files go into the zip, one zip per platform such as x86 and x64), and update copies that sforge version check reports as older or changed. Works for MSBuild C# and C++ and for ESP-IDF images. Use when the developer wants a repeatable release package, says the zip is made by hand or differs between people or machines, wants one zip per platform, wants the release to produce the same zip as the developer, or when sforge setup or sforge release start proposes the package script."
---

# Release package script

A release builds the tagged version and ships its zip. This skill puts a small PowerShell script into the project
that makes that zip from a list of files kept with the code, so the developer, a build server, and
`/sforge:release` produce the same file.

The script is **copied** into the project, never referenced from this plugin: colleagues without sforge and build
servers must package too. It needs only git and Windows PowerShell 3.0 or later.

The plugin folder is two levels above this skill's folder; the CLI is `<plugin>/tools/sforge.exe`, written
`sforge` below. Read [references/package-script.md](references/package-script.md) before you write
`package.psd1`: what the script accepts and refuses, and the files of an ESP-IDF package.

## Before you start

1. Run `sforge version check --json` in the repository. It reports the `toolchains` (`msbuild`, `esp-idf`,
   `firmware`) and, under `package`, a copied `New-ReleasePackage.ps1` and its state.
2. A project that packages another way (an installer built by another tool, a web publish) keeps it: write that
   command as `packageCommand` in `.sforge.json` instead of adding the script, and stop. It must build too: a
   release packages a clean checkout of its tag.
3. A toolchain other than msbuild or esp-idf is not supported here yet: say so; do not improvise a package.
4. The change goes through a `/sforge:forge` task of type `chore` named `release-package` when `.sforge.json`
   exists; otherwise edit the repository after the developer agrees.

## Convert

1. Copy `New-ReleasePackage.ps1` from this skill's `scripts/` into the project's `tools/` folder, unchanged. If
   `Update-GitVersion.ps1` (from `/sforge:git-version`) is there, the script uses its version when `HEAD` has no
   tag.
2. Propose `package.psd1` to the developer and write it only after they agree (class B: what ships):
   - **Name**: the product name, letters, digits, `.`, `_`, `-`; the zip is `<Name>-v<version>.zip`.
   - **Platforms** (msbuild): read the solution file and list its Release platforms: in a `.sln`, the
     `Release|<platform>` entries of section `SolutionConfigurationPlatforms`; in a `.slnx`, the `<Platform>`
     entries of `<Configurations>` (none listed means `Any CPU`). Ask which of them ship. One platform, or `Any CPU` alone,
     means no `Platforms`.
   - **Files**: the executables and libraries of the release output (`OutputPath`, `OutDir`, or the SDK default
     `bin\Release\<framework>\` of each project file), and anything else the developer names (configuration
     files, documents). Leave out `.pdb` files unless the developer wants them. For esp-idf, the images that
     `build\flash_args` lists, `flash_args`, and `flasher_args.json` (references/package-script.md).

   ```powershell
   @{
       Name      = 'SSDisp'                  # the zip is SSDisp-v<version>.zip
       Platforms = @('x86', 'x64')           # optional: one zip per platform
       Files     = @(
           @{ From = 'SSDisp\bin\{Platform}\Release\*.exe'; To = '' }
           @{ From = 'SSDisp\bin\{Platform}\Release\*.dll'; To = '' }
           @{ From = 'config';                             To = 'config' }
       )
   }
   ```
3. Add `dist/` to the project's `.gitignore` (the script writes there).
4. Set `packageCommand` in `.sforge.json` to the release build of every listed platform, then the script, joined
   with `&&`. A release packages a clean checkout of its tag, and the script alone builds nothing:

   ```json
   "packageCommand": "dotnet build src\\App -c Release && powershell -NoProfile -ExecutionPolicy Bypass -File tools\\New-ReleasePackage.ps1 -Version %SFORGE_VERSION%"
   ```

   `sforge` runs it with cmd.exe and sets `SFORGE_VERSION`. A build that needs more than one line goes into a script
   of the project that the command calls. Without `.sforge.json` there is nothing to set.
5. Acceptance cases of the chore, each run, never claimed from reading files:
   - in a new clone of the task branch (no build output), the `packageCommand` with `SFORGE_VERSION` set to
     `0.0.0` builds and writes one zip per platform into `dist/` with the expected entries (list them); without
     `.sforge.json`, the release build and then the script with `-Version 0.0.0`;
   - `git status --porcelain` is empty afterwards.
6. Write in the project's README (build section): `tools\package.psd1` lists what ships, a new output file or
   platform is added there, and the command is
   `powershell -NoProfile -ExecutionPolicy Bypass -File tools\New-ReleasePackage.ps1`.

## Update the copied script

Run this when the developer asks, when `sforge setup` or `sforge release start` reports the script, or before
changing a project that already uses it. `sforge version check` gives the copy a state; report it and change
nothing without the developer's go-ahead:

| State | Meaning | Offer |
|-------|---------|-------|
| `older` | An older `sforge-script` version, or an ss-build or ss-workflow copy | A `chore` task that copies the new script unchanged; `package.psd1` is never touched |
| `modified` | Same version, different content: someone changed it in the project | Ask; an update would overwrite that change |
| `newer` | The copy is newer than this plugin | Nothing; suggest updating the plugin |
| `current` | Same as bundled | Nothing |

In every state, also look at `packageCommand` in `.sforge.json`: when it is missing or does not build first, a
release cannot package its tag. Offer a `chore` task that does steps 4 and 5 of Convert.

## Reply

The toolchain, the platforms and files agreed with the developer, the files copied and changed, the zip names and
entries from the real run, and what the developer still has to do (for example a platform that could not be
built here).

# How the version generator behaves

`Update-GitVersion.ps1` reads the highest version tag that `HEAD` contains and writes generated files.
`GitVersion.targets` runs it in MSBuild before the compiler; `GitVersion.cmake` runs it at CMake configure
time. The help at the top of `Update-GitVersion.ps1` is the reference for its parameters.

Requirements on every machine that builds: git 1.8.5 or later and Windows PowerShell 3.0 or later (Windows 8
and later have it), or PowerShell 7 (`pwsh`). MSBuild 4.0 (Visual Studio 2010) or later for the targets file,
CMake 3.10 or later for the CMake helper. Nothing from sforge.

## The tag has the `v`, the version it writes does not

| State | Tag that counts | Version it writes | Numeric fields |
|-------|-----------------|-------------------|----------------|
| `HEAD` is the tagged commit | `v1.2.3` | `1.2.3` | `1.2.3.0` |
| The same, with uncommitted changes in tracked files or submodules (untracked files do not count) | `v1.2.3` | `1.2.3-dirty` | `1.2.3.0` |
| Four commits after the tag | `v1.2.3` | `1.2.3-4-g1a2b3c4` | `1.2.3.0` |
| Five commits after a pre-release tag, with changes | `v1.2.3-beta4` | `1.2.3-beta4-5-g1a2b3c4-dirty` | `1.2.3.0` |
| A dot-form pre-release tag | `v0.1.0-alpha.2` | `0.1.0-alpha.2` | `0.1.0.0` |
| No version tag, a shallow clone without tags, or no git | none | `0.1.0-unknown` | `0.1.0.0` |

Only tags of the form `vX.Y.Z` or `vX.Y.Z-<alpha|beta|rc>R` count (X, Y, Z from 0 to 99, R from 1, no leading
zeros), annotated or lightweight; `-beta.4` counts like `-beta4`. Of those that `HEAD` contains, the highest
version wins (final > rc > beta > alpha), not the nearest tag. The sha has 7 characters. sforge tags
pre-releases as `vX.Y.Z-beta4`.

## What it writes

The extension of each output file picks the format:

| Extension | Content |
|-----------|---------|
| `.cs` | `AssemblyVersion` and `AssemblyFileVersion` take the numeric fields, `AssemblyInformationalVersion` the full version |
| `.h`, `.hpp` | `<PREFIX>VERSION_MAJOR`, `_MINOR`, `_PATCH`, `_BUILD` (0), `_STRING` (the full version), `_NUMERIC_STRING`; usable in a `.rc` file too |
| `.txt` | The full version and a line feed (ESP-IDF reads `version.txt` as PROJECT_VER) |

A file is written only when its content changes, so an unchanged version does not trigger a rebuild. The
generated files must be ignored by git; otherwise every build makes the version `-dirty`.

## When it runs

| Wiring | When |
|--------|------|
| `GitVersion.targets` (C#) | Before `CoreCompile` in every build; writes `obj\...\GitVersion.g.cs` |
| `GitVersion.targets` (C++) | Before `PrepareForBuild` in every build; writes `GitVersion.g.h` next to the project file |
| `GitVersion.cmake` | At configure time, before `project()`. HEAD, the branch ref, the index, `packed-refs`, and `refs/tags` are configure dependencies, so a commit, a checkout, a tag, or `git add` configures again before the next build. A tracked file edited without `git add` shows `-dirty` only after the next configure |
| Firmware IDE pre-build step | Before every build of the IDE project |

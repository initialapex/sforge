# Wiring the generator into each toolchain

Paths below assume the scripts in `<repo>/tools/`; adjust the relative paths to where each project file is.

## MSBuild: C# and C++

Import `GitVersion.targets` in **each project file that builds a binary**, with the path from that file:

| Project file | Position |
|--------------|----------|
| Old-style `.csproj` | After `<Import Project="$(MSBuildToolsPath)\Microsoft.CSharp.targets" />` |
| SDK-style `.csproj` | Anywhere inside `<Project>`, usually at the end |
| `.vcxproj` | After `<Import Project="$(VCTargetsPath)\Microsoft.Cpp.targets" />`; a `GitVersionHeader` or `GitVersionPrefix` property goes before the import |

```xml
<Import Project="..\tools\GitVersion.targets" />
```

Not `Directory.Build.targets`: Visual Studio 2015 and older do not read it, and an explicit import works in
every version.

- **C#**: remove `AssemblyVersion`, `AssemblyFileVersion`, and `AssemblyInformationalVersion` from
  `Properties/AssemblyInfo.cs`, and `<Version>`, `<VersionPrefix>`, `<AssemblyVersion>`, `<FileVersion>`, and
  `<InformationalVersion>` from project files and `Directory.Build.props`. Other attributes stay.
- **C++**: include `GitVersion.g.h` where the version is used, also in the `.rc` file (`FILEVERSION` from
  `VERSION_MAJOR, VERSION_MINOR, VERSION_PATCH, VERSION_BUILD`, the version strings from `VERSION_STRING`),
  remove the old version defines, and add `GitVersion.g.h` to `.gitignore`.
- Check: the built file's properties show the file version `X.Y.Z.0` and the product version `X.Y.Z`.

## ESP-IDF

ESP-IDF reads `version.txt` next to the top-level `CMakeLists.txt` as PROJECT_VER, at configure time.
`GitVersion.cmake` writes it, and `main/version.h` for the code, before `project()`:

```cmake
cmake_minimum_required(VERSION 3.22)

# Version from the git tags: version.txt (PROJECT_VER) and main/version.h.
include(${CMAKE_CURRENT_LIST_DIR}/tools/GitVersion.cmake)
git_version(OUTPUT version.txt main/version.h)

include($ENV{IDF_PATH}/tools/cmake/project.cmake)
project(app)
```

- `.gitignore`: `/version.txt` and `/main/version.h`. A committed `version.txt` becomes generated:
  `git rm --cached version.txt`.
- Remove: `set(PROJECT_VER ...)` and `project(... VERSION ...)` in CMakeLists.txt,
  `CONFIG_APP_PROJECT_VER_FROM_CONFIG` and `CONFIG_APP_PROJECT_VER` in `sdkconfig.defaults` (both override
  version.txt), and hand-written version defines.
- Code: `#include "version.h"` (`VERSION_STRING`, `VERSION_MAJOR`, ...) or `esp_app_get_description()->version`.
- ESP-IDF keeps 31 characters of PROJECT_VER; `1.2.3-beta4-15-g1a2b3c4-dirty` has 29.
- Check: `idf.py build` prints `App "<name>" version: X.Y.Z`, and `main/version.h` has the same string.
- Linux or macOS builds need `pwsh`; without it the helper warns and ESP-IDF falls back to its own
  `git describe`, which formats the version differently.

Tested with ESP-IDF v6.1.

## Firmware with an IDE project: a pre-build step

Only `Update-GitVersion.ps1` is copied. The IDE runs it before every build and it writes `version.h` into a
folder that is already on the include path. Add the header to `.gitignore`. The step is stored in the project
file, so every colleague's build runs it. Use `-Prefix FW_` when an SDK already defines `VERSION_MAJOR`.

The command, with paths from the folder the IDE runs it in:

```
powershell -NoProfile -ExecutionPolicy Bypass -File "<path>\tools\Update-GitVersion.ps1" -OutputPath "<path>\Inc\version.h"
```

| IDE | Where | Paths |
|-----|-------|-------|
| Keil MDK (µVision) | Options for Target > User > Before Build/Rebuild > Run #1 (stored in `.uvprojx`) | Relative to the `.uvprojx` folder, for example `..\tools\...` |
| STM32CubeIDE | Project > Properties > C/C++ Build > Settings > Build Steps > Pre-build steps, in every build configuration (stored in `.cproject`) | `${ProjDirPath}/tools/Update-GitVersion.ps1`, `${ProjDirPath}/Core/Inc/version.h` |
| IAR Embedded Workbench | Project > Options > Build Actions > Pre-build command line (stored in `.ewp`) | `$PROJ_DIR$\..\tools\...` |

Remove the old version defines (`#define FW_VERSION ...`) and include `version.h` instead.

Not yet verified on real projects: these three IDEs. When converting one, build twice (on a tagged commit and
one commit later) and confirm the header changes before reporting it done; if the IDE skips the pre-build step
when nothing else changed, report it.

## Firmware with plain CMake

Use `GitVersion.cmake` as for ESP-IDF, with the header where the code includes it, before `project()`:

```cmake
include(${CMAKE_CURRENT_LIST_DIR}/tools/GitVersion.cmake)
git_version(OUTPUT Inc/version.h PREFIX FW_)
project(firmware C ASM)
```

## Not covered

Zephyr's own `VERSION` file, Python, Node, and other toolchains: a project may take its version from tags in
its own way; there is nothing to copy.

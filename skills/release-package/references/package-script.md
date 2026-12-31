# How the package script behaves

`New-ReleasePackage.ps1` runs with Windows PowerShell 3.0 or later, .NET Framework 4.5 or later, and git. The
help at the top of the file is the reference for its parameters. In short:

- It reads `package.psd1` next to it, a PowerShell data file (see the examples in SKILL.md). `From` is relative
  to the repository root, with wildcards; a folder brings its files with their subfolders. `To` is the folder in
  the zip (`''` is the top). `{Platform}` stands for each entry of `Platforms`. The patterns point at the release
  output: a package is always made from the release build.
- **Platforms are listed, not discovered.** With no `Platforms` or one entry, the run writes
  `<Name>-v<version>.zip`; with several, `<Name>-v<version>-<platform>.zip` for each. The solution may define
  more platforms than the project ships (`Any CPU`, `Mixed Platforms`); only the listed ones are packaged. The
  build must build each of them: a pattern that matches nothing fails the run.
- **The version**: `-Version`, else the highest version tag on `HEAD` (`vX.Y.Z`, `vX.Y.Z-rc1`, or the older
  `vX.Y.Z-rc.1`; the zip drops the `v`), else, when `Update-GitVersion.ps1` is next to it, the generator's
  version (`1.2.3-4-g1a2b3c4` after a tag). Without any of them it fails.
- **It refuses** uncommitted changes in tracked files or submodules (untracked files do not count), a missing
  version, an unknown placeholder, `{Platform}` without `Platforms`, a name with characters other than letters,
  digits, `.`, `_`, `-`, an empty file list, a data file with commands in it, and two different files with the
  same name in one zip folder. It writes no zip when any package of the run fails.
- It writes into `dist/` of the repository root by default (`-OutputDirectory` to change it), which the
  project's `.gitignore` must list, and prints each zip as `Package: <full path>`. **That line is the contract
  with a release**: `sforge release finish` runs the command in a clean checkout of the tag (`sforge release package`
  tries it before), reads the `Package:` lines, checks that each name carries `-v<version>`, and prints each zip
  with its SHA256.
- **It builds nothing.** That checkout has no build output, so `packageCommand` in `.sforge.json` builds first and
  then runs the script (SKILL.md, Convert, step 4).

## Where the files go in a project

```
<project>/
├─ .gitignore              dist/
└─ tools/
   ├─ New-ReleasePackage.ps1     copied unchanged; "sforge-script: New-ReleasePackage.ps1 <version>"
   ├─ package.psd1               the project's own list; an update never touches it
   └─ Update-GitVersion.ps1      optional (git-version): the version when HEAD has no tag
```

Copies from ss-build carry `ss-build-script: New-ReleasePackage 1.1.0` (or `ss-workflow-script:`, 1.0.0);
`sforge version check` reports them as older.

## Files of an ESP-IDF project

`idf.py build` writes the images under `build/`. A package that someone can flash with `esptool.py` or the
Flash Download Tool holds the images and the two files that give their offsets, `flash_args` and
`flasher_args.json`:

```powershell
@{
    Name  = 'hello_world'
    Files = @(
        @{ From = 'build\hello_world.bin';                     To = '' }
        @{ From = 'build\bootloader\bootloader.bin';           To = 'bootloader' }
        @{ From = 'build\partition_table\partition-table.bin'; To = 'partition_table' }
        @{ From = 'build\flash_args';                          To = '' }
        @{ From = 'build\flasher_args.json';                   To = '' }
    )
}
```

Add `ota_data_initial.bin` and every other image that `flash_args` lists. The folders in the zip keep the paths
that `flash_args` names, so `esptool.py --chip <chip> write_flash "@flash_args"` works in the unpacked zip.

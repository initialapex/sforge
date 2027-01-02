#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
oven_verified_task none github
oven_at_pr

# The code of this task has no limit, so its decision names none: the diagram is the only thing out of date.
sed -i 's/ adds 5 °C, up to 250 °C\./ adds 5 °C./; s/ in small steps; the oven cannot go above 250 °C\./ in small steps./' .sforge/req.md
! grep -q 250 .sforge/req.md

# The diagram of the spec still has the planned name SettingsFile; the code has FileSettingsStore.
cat > .sforge/design.new <<'MD'
## Design

### settings-classes
- kind: class
- title: The classes that keep the settings
- why: The view model reaches the file only through the interface.

```mermaid
classDiagram
    class SettingsViewModel {
        <<changed>>
        +bool SoundOn
    }
    class ISettingsStore {
        <<interface>>
        +Load(key) string
        +Save(key, value)
    }
    class SettingsFile {
        <<new>>
    }
    SettingsViewModel --> ISettingsStore
    ISettingsStore <|.. SettingsFile
```

MD
awk '/^## Acceptance$/ { while ((getline line < ".sforge/design.new") > 0) print line } { print }' .sforge/req.md > .sforge/req.new
mv .sforge/req.new .sforge/req.md
rm .sforge/design.new

# The fixed path of the graders, as start_task makes it.
root=$(git rev-parse --path-format=absolute --git-common-dir | sed 's#/\.git$##')
echo /task >> "$root/.git/info/exclude"
cmd //c mklink //J "$(cygpath -w "$root")\\task" "$(pwd -W | tr / '\\')" > /dev/null

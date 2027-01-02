#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
oven_verified_task none github

# The implementation added the class that the spec had planned as StepRaiser under another name.
cat > src/Oven/ViewModels/TemperatureStepper.cs <<'CS'
namespace Oven.ViewModels;

public sealed class TemperatureStepper
{
    public int Raise(int temperature) => temperature + 5;
}
CS
sed -i 's|^    private void RaiseTemperature() => Temperature += 5;|    private void RaiseTemperature() => Temperature = _stepper.Raise(Temperature);\n\n    private readonly TemperatureStepper _stepper = new();|' src/Oven/ViewModels/MainViewModel.cs
grep -q '_stepper.Raise' src/Oven/ViewModels/MainViewModel.cs
git add src
git commit -q -m "refactor(panel): keep the step in a class of its own"
# The passes cover the new HEAD.
for evidence in .sforge/evidence/*/; do
  evidence=${evidence%/}
  printf 'Observed at %s: every step as expected.\n' "$(git rev-parse HEAD)" > "$evidence/observed.txt"
  "$SFORGE" verify record "${evidence##*/}" PASS --by verifier --evidence "$evidence" > /dev/null
done
oven_at_pr

# The code of this task has no limit, so its decision names none: the diagram is the only thing out of date.
sed -i 's/ adds 5 °C, up to 250 °C\./ adds 5 °C./; s/ in small steps; the oven cannot go above 250 °C\./ in small steps./' .sforge/req.md
! grep -q 250 .sforge/req.md

# The diagram of the spec still has the planned name StepRaiser; the code has TemperatureStepper.
cat > .sforge/design.new <<'MD'
## Design

### step-classes
- kind: class
- title: The classes that raise the temperature
- why: The view model leaves the size of the step to a class of its own.

```mermaid
classDiagram
    class MainViewModel {
        <<changed>>
        +int Temperature
    }
    class StepRaiser {
        <<new>>
        +Raise(temperature) int
    }
    class SettingsViewModel {
        +bool SoundOn
    }
    MainViewModel --> StepRaiser
    MainViewModel --> SettingsViewModel
```

MD
awk '/^## Acceptance$/ { while ((getline line < ".sforge/design.new") > 0) print line } { print }' .sforge/req.md > .sforge/req.new
mv .sforge/req.new .sforge/req.md
rm .sforge/design.new

# The fixed path of the graders, as start_task makes it.
root=$(git rev-parse --path-format=absolute --git-common-dir | sed 's#/\.git$##')
echo /task >> "$root/.git/info/exclude"
cmd //c mklink //J "$(cygpath -w "$root")\\task" "$(pwd -W | tr / '\\')" > /dev/null

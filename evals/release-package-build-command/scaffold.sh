#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo greeter
greeter_project
printf '# greeter\n\nBuild: dotnet build src/Greeter -c Release. The release zip is made by hand.\n' > README.md
git commit -q -am "docs: how to build"
setup_sforge

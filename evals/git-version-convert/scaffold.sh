#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo greeter
greeter_project
sed -i 's#<OutputType>Exe</OutputType>#<OutputType>Exe</OutputType>\n    <Version>1.4.0</Version>#' src/Greeter/Greeter.csproj
git commit -q -am "build: version 1.4.0"
setup_sforge

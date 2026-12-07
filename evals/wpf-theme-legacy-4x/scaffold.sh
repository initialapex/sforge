#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo oven
oven_app 4.9.0
git add .
git commit -q -m "feat: oven app with settings"

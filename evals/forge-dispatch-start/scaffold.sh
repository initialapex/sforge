#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo greeter
greeter_project
setup_sforge
greeter_group

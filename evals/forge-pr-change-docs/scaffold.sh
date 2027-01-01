#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
. "$(dirname "$0")/../_support/oven-verify.sh"
oven_verified_task none github
oven_at_pr open

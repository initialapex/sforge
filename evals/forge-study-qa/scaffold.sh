#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo settings
parser_project
setup_sforge
parser_branch
parser_study_in_report

<#
.SYNOPSIS
    Writes, shows, and withdraws the review stops of an sforge task for sforge-app.

.DESCRIPTION
    The lead stops for the developer by writing .sforge\review-stop.json; sforge-app shows the stop and writes the
    developer's answer to .sforge\review-stop-answers.json. This script is the only writer of the first file and only
    reads the second. Run it inside the task's worktree. Windows PowerShell 5.1 or later.

.PARAMETER Action
    mockup      A stop for one mockup version (-Ref, optional -Summary). The version is the -v<n> of the file name.
    spec-final  A stop for the whole spec before the spec gate ends.
    spec-mid    A stop for the low-confidence items while the discussion goes on.
    show        Prints the newest mockup stop and the newest spec stop with their answers, as JSON.
    clear       Withdraws the stops of -Kind after the developer answered in the conversation.

.PARAMETER Ref
    The mockup file, relative to the worktree, for example .sforge/scratch/programs-v2.html.

.PARAMETER Summary
    The key points of this mockup version, from the proposal.

.PARAMETER Kind
    For clear: mockup (the stops without an answer) or spec (every spec stop).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory, Position = 0)]
    [ValidateSet('mockup', 'spec-final', 'spec-mid', 'show', 'clear')]
    [string]$Action,
    [string]$Ref,
    [string]$Summary,
    [ValidateSet('mockup', 'spec')]
    [string]$Kind
)

$ErrorActionPreference = 'Stop'
[Console]::Error.WriteLine("ReviewStop.ps1 $Action is not implemented.")
exit 3

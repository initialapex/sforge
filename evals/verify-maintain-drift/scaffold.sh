#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo greeter
greeter_project
setup_sforge

# A verify skill whose map still says "Hello", while the program now prints "Hi".
mkdir -p .claude/skills/verify-greeter/features
cat > .claude/skills/verify-greeter/SKILL.md <<'EOF'
---
name: verify-greeter
description: "Drive the Greeter console app (src/Greeter) and prove what it prints. Use for agent-level acceptance cases of Greeter."
---

# Verify Greeter

## Launch
`dotnet run --project src/Greeter -- <name>` from the repository root; ready when it exits with code 0.

## Doctor
`dotnet build src/Greeter` succeeds.

## Drive
Run the launch command with a name and read standard output.

## Evidence
Save the command and its output to `.sforge/evidence/<case id>/run.log`.

## Cleanup
Nothing keeps running.
EOF
cat > .claude/skills/verify-greeter/features/README.md <<'EOF'
# Greeter features

- [greeting](greeting.md): the greeting printed for a name.

Preconditions: the .NET SDK. Proof: the output captured from a real run.
EOF
cat > .claude/skills/verify-greeter/features/greeting.md <<'EOF'
# Greeting
The app prints a greeting for the name given as the first argument.

## Entry points
- `dotnet run --project src/Greeter -- <name>`

## Cases

### greeting.named  [agent]
- Preconditions: none
- Steps:
  1. Run with `Ada` -> prints `Hello, Ada!`
- Evidence: run.log

### greeting.default  [agent]
- Preconditions: none
- Steps:
  1. Run without a name -> prints `Hello, world!`
- Evidence: run.log
EOF
git add .
git commit -q -m "chore: verify skill for greeter"

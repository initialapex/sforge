# Test commands and verification

Contents: the four verification layers · the test command protocol · `version` and
`READY` · test-only commands · the command module · how the verify skill drives it ·
flashing and what needs the developer

Firmware is verified from the bottom up. Most logic is proven on the PC; the device is
driven only for what needs it, through a small text protocol on a serial port that every
sforge firmware project provides.

## The four layers

| Layer | What it proves | Level | Where it is written |
|-------|----------------|-------|---------------------|
| 1 Host unit tests | Drivers against doubles, services, state machines, parsers, the command table | `auto` | The project's host test setup; how to write the tests: the `testing` skill; per-platform host builds: [testing-host.md](testing-host.md) |
| 2 Simulator (optional) | Code that needs the CPU or the SDK but no real peripheral | `auto` | QEMU (Espressif's fork for part of the ESP32 family), Renode (STM32, nRF, others), Zephyr `native_sim`; only where the chip and its peripherals are supported |
| 3 Device + agent | The built image on the board: commands, replies, logs | `agent` | The project's verify skill (`.claude/skills/verify-<app>/`), driving the device with `sforge serial` |
| 4 Person | LEDs, buttons, power cycles, RF range, image quality | `manual` | The acceptance case lists the steps; the agent watches the serial log meanwhile |

Put each check in the lowest layer that can prove it. Layer 3 exists only when the
firmware answers the protocol below.

## The protocol

Over the debug UART (or a USB CDC port), plain ASCII text, one request per line:

| Direction | Form | Example |
|-----------|------|---------|
| Request | `<cmd> [args...]`, words separated by spaces, ended by LF or CRLF | `version` |
| Success | `OK` or `OK <data>`, one line | `OK 1.4.0-beta.2+7.g1a2b3c4` |
| Failure | `ERR <STATUS> <text>`, one line; `<STATUS>` is the name of the `fw_status_t` value | `ERR NOT_SUPPORTED unknown command` |
| Boot | `READY <full version>`, once, when the firmware accepts commands | `READY 1.4.0-beta.2+7.g1a2b3c4` |

- Every request gets exactly one reply line; an empty line gets none.
- Lines that start with `OK`, `ERR`, or `READY` are reserved. Log output uses its own
  prefix (the SDK's `I (1234) tag:` form, or `# `), so a test never mistakes a log line
  for a reply.
- A request longer than the line buffer is dropped and answered once with
  `ERR OVERFLOW line too long`; the next line works again.
- Commands are lowercase words with hyphens (`sim-temp`); arguments are plain words or
  numbers in fixed units named by the command (`set-rate-ms 500`).

A project that already has a command protocol keeps it and only adds `version` in its own
syntax. `sforge serial doctor` finds a version of the form `X.Y.Z`, `X.Y.Z-pre`, or
`X.Y.Z+build` anywhere in the reply and compares it with the build under test exactly;
`--command` names a different command.

## version and READY

- **`version` is required** in every firmware of a sforge project. It answers
  `OK <full version>`, the whole string, prerelease and build metadata included, so the
  verify skill can prove that the device runs the build under test and not an older
  image.
- The string comes from the generated `version.h` of the `git-version` skill
  (`VERSION_STRING`, or `FW_VERSION_STRING` when the header was generated with the
  `FW_` prefix). Never type a version by hand in the code. When the project has no
  generated version yet, use its existing version macro and propose `git-version` to the
  developer. When it has none at all, still write `#include "version.h"` and use
  `VERSION_STRING`; list the missing generator as an open point, and give the host tests
  their own `version.h` with a test value. No placeholder such as `"0.0.0-dev"` goes into
  a firmware source or header, because a placeholder that builds is a placeholder that
  ships.
- **`READY <full version>`** is printed once at boot, after everything the commands use
  has been initialised. After flashing, the verify skill waits for this line instead of
  sleeping.
- `status` is optional: `OK key=value key=value` with the state a test needs to read
  (mode, error counters, last fault).

## Test-only commands

Commands that exist only to test (inject a sensor value, force a fault, dump a buffer) are
compiled only when the build option `FW_TEST_COMMANDS` is 1:

```c
static const cmd_entry_t s_commands[] = {
    { "version",  cmd_version,  0u, 0u },
    { "status",   cmd_status,   0u, 0u },
#if FW_TEST_COMMANDS
    { "sim-temp", cmd_sim_temp, 1u, 1u },   /* sim-temp <milli-degrees C> */
    { "fault",    cmd_fault,    1u, 1u },   /* fault i2c-nack | fault timeout */
#endif
};
```

- The option is off by default and set only by the test build configuration (a CMake
  option, a Kconfig symbol, an IDE build configuration). A release build never defines
  it, so devices in the field do not accept test commands.
- `version` and `status` are not test-only; they stay in release builds.

## The command module

The command handling is a service like any other: no UART, no vendor header, injected
output, a const table in flash, host-tested.
[../templates/services/cmd_shell.h](../templates/services/cmd_shell.h) and
[cmd_shell.c](../templates/services/cmd_shell.c) are a compiling example, with its host
tests in [test_cmd_shell.c](../templates/tests/test_cmd_shell.c):

- The UART port's ISR only puts received bytes into a ring buffer
  ([interrupts-concurrency.md](interrupts-concurrency.md)); a task or the main loop takes
  them out and calls `cmd_shell_feed()` for each character.
- `cmd_shell_feed()` assembles the line in a fixed buffer, splits it into words in place,
  looks the command up in the table, checks the argument count, calls the handler with a
  reply buffer, and writes exactly one reply line through the injected `cmd_out_t`.
- The composition root wires the shell to the UART port's output and calls
  `cmd_shell_announce(&shell, VERSION_STRING)` when start-up is complete.
- Handlers that touch hardware go through the services and drivers like any other caller;
  the shell never reaches into a driver's internals.

## How the verify skill drives it

The project's verify skill (created with `/sforge:verify-setup`) holds the commands; the
pattern is:

```powershell
# After flashing: wait for the boot line of this build.
sforge serial expect --port COM5 --expect "^READY 1\.4\.0-beta\.2\+7\.g1a2b3c4$" --timeout 15 --log .sforge/evidence/<case>/boot.log
# Is the device worth driving: does it run the build under test?
sforge serial doctor --port COM5 --version 1.4.0-beta.2+7.g1a2b3c4
# A step of an acceptance case.
sforge serial expect --port COM5 --send "sim-temp 85000" --expect "^OK" --log .sforge/evidence/<case>/step1.log
```

An acceptance case at the `agent` level names the commands and the expected reply in its
steps (`send "status" -> OK mode=alarm`), so the case, the verify skill, and the firmware
use the same words.

## Flashing and what needs the developer

- An ordinary flash of a development board (the image can be flashed back) is reversible
  work: do it and report it (class C). The flash command belongs in the verify skill
  (`idf.py -p COM5 flash`, `west flash`, `STM32_Programmer_CLI -c port=SWD -w build.elf -v -rst`,
  the FX3 or FX2 download tool).
- Ask the developer first (class A), every time:
  - eFuses, OTP, option bytes, readout protection, flash encryption, secure boot, HAB/AHAB:
    anything that cannot be undone;
  - erasing calibration data, serial numbers, keys, or NVS partitions that cannot be
    rebuilt;
  - any device that is not a development board of this project (production, a customer's,
    another team's).
- No board connected, or the port is unknown: write the steps in the acceptance case and
  ask for the board; do not guess a port.

# Host builds per platform, and hardware-in-the-loop

Contents: what to test where · host builds per SDK · differences between PC and MCU ·
hardware-in-the-loop checks

How to write host tests (test doubles from ops tables, the fake clock, naming tests after
acceptance cases, using the project's own toolchain and never picking a compiler) is in
the `testing` skill, `references/c-host-tests.md`. This file adds what depends on the
firmware platform. The test command interface that layer 3 drives is in
[test-commands.md](test-commands.md).

## What to test where

| Test | Runs on | Covers | Needs |
|------|---------|--------|-------|
| **Host unit** | PC | Drivers (against a double of the bus), services, state machines, protocol parsers, the command table, ring buffers, CRC, conversions | Interfaces and doubles; no vendor headers |
| **Target unit / integration** | The MCU (Unity on ESP-IDF, ztest on Zephyr, a test firmware) | Ports, DMA, interrupts, timing, memory budgets, the real vendor driver behavior | A board |
| **Hardware-in-the-loop** | Board + fixture, driven through the test commands | End-to-end behavior: a known device on the bus, loopback UART, signal generator | Rig, verify skill |

Aim for the host layer to hold the logic, so that the target layer only has to prove the
port keeps the interface contract (units, error mapping, timeouts, locking).

## Host builds per SDK

Use the setup the project already has. When it has none, these are the usual options to
put in front of the developer; the choice and any tool installation are theirs (the
`testing` skill).

| Context | Usual host setup | Notes |
|---------|------------------|-------|
| Plain C, any SDK | A host-only Makefile or CMake project with a small harness (the one in [../templates/tests/](../templates/tests/)), or Unity (+ CMock / Ceedling) | Unity is small and builds with any compiler |
| ESP-IDF | Unity is built in for target tests (`unity_test` components); pure-C components also build for the host with the `linux` target (`idf.py --preview set-target linux`) or in a separate host CMake project | Host-build only components without hardware dependencies |
| Zephyr / nRF Connect SDK | ztest on the `native_sim` board (the app runs as a process), with Zephyr's emulators and fake drivers for I2C, SPI, GPIO; run with `west twister` | The device model is itself an ops table, so fakes plug in by devicetree |
| STM32 / NXP / generic CMake | A host CMake project that compiles `drivers/`, `services/`, `common/`, and `tests/` for the PC, with `ctest` | Keep it separate from the target build so no vendor path leaks in |
| FX2 (8051) | Host-compile the portable logic (parsers, command tables) with the PC compiler behind small `#define` shims for `__xdata`, `__code`, and friends; SDCC has a simulator (`ucsim`) | See [platform-fx2.md](platform-fx2.md) |
| FX3 (ThreadX) | Host-compile drivers and services written against the HAL interfaces; the SDK's `cyu3*` calls stay in the port | See [platform-fx3.md](platform-fx3.md) |
| C++ test tools (GoogleTest) | Allowed for C code: headers carry `extern "C"` | When the company already uses it for software tests |

A host CMake project, when the developer chooses one:

```cmake
# tests/CMakeLists.txt - a host-only project; no vendor SDK is referenced
cmake_minimum_required(VERSION 3.16)
project(fw_host_tests C)
set(CMAKE_C_STANDARD 99)
set(CMAKE_C_STANDARD_REQUIRED ON)

add_executable(fw_tests
    ../drivers/drv_tmp102.c
    ../services/svc_thermal_monitor.c
    ../services/cmd_shell.c
    mock_i2c.c fw_test.c
    test_tmp102.c test_thermal_monitor.c test_cmd_shell.c test_main.c)
target_include_directories(fw_tests PRIVATE ../common ../hal ../drivers ../services .)
target_compile_definitions(fw_tests PRIVATE FW_TEST_COMMANDS=1)
target_compile_options(fw_tests PRIVATE
    $<$<C_COMPILER_ID:GNU,Clang>:-Wall -Wextra -Wpedantic -Werror>
    $<$<C_COMPILER_ID:MSVC>:/W4 /WX>)

enable_testing()
add_test(NAME fw_tests COMMAND fw_tests)
```

- Compile **the same source files** the target compiles; do not copy them. A tiny
  `host_config.h` (or compiler defines) maps `__xdata`, `IRAM_ATTR`, and similar
  annotations to nothing when a file needs them.
- Sanitizers (`-fsanitize=address,undefined`) on gcc or clang builds catch off-by-one and
  shift bugs for free; propose them when the project's host build can take them.
- Coverage (`gcov`/`lcov`, `llvm-cov`) shows which error paths are never exercised; chase
  the untested branches in drivers first.

## Differences between the PC and the MCU

The host tests also protect against wrong assumptions, as long as they are built to show
them:

- `int` size: an 8051 or AVR target has a 16-bit `int`; keep a 32-bit build (`-m32`) in
  the matrix when the target's `int` is narrower than the PC's, or when pointer size
  matters.
- Endianness and alignment: serialize with helpers (`fw_get_be16`), never overlay a struct;
  then the PC build exercises the same byte order as the device.
- `char` signedness differs between compilers (`-fsigned-char` / `-funsigned-char`): use
  `uint8_t` for bytes.

## Hardware-in-the-loop checks

Ports and timing need the board. Keep a small set of repeatable checks, reachable through
the test commands (`FW_TEST_COMMANDS`) and driven by the verify skill:

- GPIO loopback (two pins wired together) for the GPIO port: write, read, edge callback
  count and latency.
- UART loopback and a known baud rate for the UART port: throughput, no loss at a
  sustained rate, overflow counted, idle-line behavior.
- A known I2C/SPI device (an EEPROM or a sensor on the bench board) for the bus ports:
  a read and write round trip, a deliberately wrong address returns `FW_ERR_IO`, a held bus
  returns `FW_ERR_TIMEOUT`.
- A stress run (hours) with maximum interrupt load, watching the stack high-water mark,
  pool low-water marks, and drop counters through `status`.

Record each result with the full version from `version`, so a regression names its first
bad build.

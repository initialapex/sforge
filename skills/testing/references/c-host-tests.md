# Host-side C unit tests

Firmware logic that sits behind interfaces (drivers against a bus, services, state machines, parsers, ring
buffers, checksums, command tables) runs on the PC in milliseconds, with no board and no vendor SDK. The
target and the board are left for the layers above: the device driven by the verify skill (`sforge serial`),
then a person.

## Use the project's own setup

Every firmware project has its own toolchain. Before writing a test, find how this project builds and runs
its host tests:

- `.sforge.json` `testCommand`, the README, CI files;
- a `tests/` (or `test/`, `host_test/`) folder with a `Makefile`, a `CMakeLists.txt`, a Ceedling `project.yml`,
  a `west`/`twister` setup (`native_sim`), or an ESP-IDF host build (`idf.py --preview set-target linux`);
- the harness it uses: Unity, CMock, ztest, GoogleTest, or a small header of its own.

Then:

- **There is a setup:** add the test to it. Use its harness and its assertions, register the test where the
  runner lists tests, and add the sources to its build (the `Makefile` source list, the CMake target). Keep
  its compiler and flags. Do not add a second build system or another framework next to it.
- **There is none:** ask the developer which host toolchain and framework to use, and say what you found
  (target SDK, compilers on the PATH, the team's CI). Never pick, download, or install a compiler or build
  tool yourself; a new test setup is a decision for the developer.
- **The toolchain is not on this machine:** write the test, say that it was not built or run here and why,
  and give the exact command to run (for example `make -C tests test`). Do not build it with another compiler to make
  up for it: a pass under a different compiler is not evidence for the project's one.

Platform details (ESP-IDF components, Zephyr emulators, STM32 or NXP host CMake projects, FX2 memory
qualifiers) are in the firmware C skill (`fw-c`) when it is installed.

## Naming and registering

- One behavior per test function, named for it, with the case id when it proves one:
  case `sensor-poll.over-temp-alarm` → `test_sensor_poll_over_temp_alarm_is_reported_once`.
- Register it in the runner (`RUN_TEST(...)` in Unity, the project's `main` or test table), or it never runs.
- When `sforge target` must run one case alone, the project's runner needs a filter, and `.sforge.json`
  needs a `testCommand` with `{case_c}`; propose both to the developer rather than adding them silently.

## Test doubles from the interfaces

A C interface is a struct of function pointers (an ops table), so a test double is another ops table in the
test code:

- **Stub:** returns scripted values. Most tests need only this.
- **Spy:** also records what it was called with (the bytes written, the address, the call count) so the
  test asserts the traffic on the bus.
- **Fake:** a small working implementation (an in-RAM flash with erase rules, a loopback UART).
- **Strict script:** a queue of expected transactions; for device init sequences that must happen in order.

```c
/* A spy I2C bus: records the last write and answers reads from a script. */
typedef struct spy_i2c {
    hal_i2c_t base;
    uint8_t last_addr7;
    uint8_t written[16];
    size_t written_len;
    int result;
} spy_i2c_t;

static int spy_write(hal_i2c_t *self, uint8_t addr7, const uint8_t *data, size_t len)
{
    spy_i2c_t *spy = (spy_i2c_t *)self;   /* base is the first member */
    spy->last_addr7 = addr7;
    memcpy(spy->written, data, len);
    spy->written_len = len;
    return spy->result;
}

static const hal_i2c_ops_t spy_ops = { spy_write };
```

- Without an ops table (direct calls into a port function), link a fake `.c` that defines the same functions
  instead of the port file.
- Time: inject the clock and give tests a fake whose `now_ms` they set; test timeouts by moving the fake
  clock, also across the 32-bit wrap. Never sleep.
- Compile the same source files the target compiles; do not copy them into the test folder. Map
  target-only annotations (`IRAM_ATTR`, `__xdata`) to nothing in a host config header.

## Checklist

- The test is in the project's existing harness and build, under its compiler.
- Its name contains the case id in C form when it proves a case.
- No vendor or hardware header is included; the hardware is a double.
- Each error path of the unit is covered by a double that returns that error.
- Nothing about the toolchain was chosen or installed without the developer.

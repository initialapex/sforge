# Firmware review checklist

Use it for a review request, a self-review before a merge, or a port. Go through every
section that applies to the change and say which you skipped. Report each finding on one
line:

```
<file>:<line>  [FW-xx] <what is wrong, and what it does on a device>  ->  <the fix>
```

Group the findings by severity:

- **must fix**: corrupts data, hangs, resets, damages hardware, loses an event, or leaves
  an unbounded wait (was "blocker");
- **should fix**: breaks the layering, testability, a memory or timing budget, or the test
  command interface (was "major");
- **consider**: style, naming, comments (was "minor").

Code the change did not touch goes in a separate "later" list. A review changes nothing
unless the developer asks for the fixes. The ids start with `FW-` so they do not collide
with the checklists of the `ood` and `testing` skills used in the same review.

## FW-L: Layering and dependencies

- FW-L1 No vendor header (`stm32*`, `esp_*`, `driver/`, `fsl_*`, `<zephyr/...>`, `nrfx_*`,
  `cyu3*`, RTOS headers) outside port, board, and generated or glue code.
- FW-L2 Includes point down only; no lower layer includes a higher layer's header; no cycles.
- FW-L3 Each file's layer is visible from its name and matches what it does (a `drv_` file
  has no vendor calls; a `port_` file has no device knowledge or product logic).
- FW-L4 Objects are created and wired in one place (composition root); no module picks its
  own bus or reaches for a global handle (`hi2c1`, `huart2`).
- FW-L5 Upward communication uses callbacks or events, not includes of higher layers.

## FW-O: Object structure (struct + function pointers)

- FW-O1 State is in the struct, not in file-scope variables (unless the module is
  documented as single-instance, or the target is the 8051).
- FW-O2 Methods take `self` first; the module prefix matches the type; private helpers are
  `static`.
- FW-O3 `init` validates, copies config values (not a pointer to a stack config), and does
  not allocate.
- FW-O4 Ops tables are `static const`; every call goes through a checking wrapper; optional
  methods are documented and `NULL`-checked.
- FW-O5 The base struct is the first member of a concrete object, and `FW_CONTAINER_OF`
  (not a raw cast) recovers it.
- FW-O6 Interfaces are small and owned by the consumer; an interface with one
  implementation has a reason (a test double, a second target, or a second implementation
  planned) or it is removed.
- FW-O7 Callbacks carry `void *ctx` and state their calling context (ISR, task, any).
- FW-O8 State machines have one transition site, explicit states, and a safe `default`.

## FW-I: Interrupts and concurrency

- FW-I1 ISRs are short: no blocking calls, no logging, no `malloc`, no flash access, no
  mutex.
- FW-I2 Only `FromISR`/`_from_isr` RTOS calls in ISRs, at an allowed interrupt priority.
- FW-I3 Every variable shared with an ISR or another task has one writer and is
  `volatile`, atomic, or behind a queue/ring buffer/critical section; no unprotected
  read-modify-write.
- FW-I4 Multi-byte values shared with an ISR are read atomically (critical section or
  retry); 16/32-bit accesses on an 8-bit core are protected.
- FW-I5 Lost wake-ups handled (flag check + sleep is atomic); events are counted or
  latched, not dropped silently; overflow has a counter.
- FW-I6 Lock order is documented where two locks exist; no callback is invoked while
  holding the module's lock; mutexes (with inheritance), not binary semaphores, protect
  shared resources.
- FW-I7 Task priorities, stack sizes, and queue depths are named constants with a reason;
  stack high-water marks were measured.
- FW-I8 DMA buffers: reachable memory, aligned and sized for the cache line, cache
  maintenance done, lifetime until completion documented, never on the stack.

## FW-E: Errors, timeouts, and faults

- FW-E1 Every fallible call is checked; deliberate ignores are `(void)` with a reason.
- FW-E2 One status type across layer boundaries; vendor codes are mapped in the port.
- FW-E3 Output parameters are untouched on failure; no error hidden in a valid-looking
  value.
- FW-E4 Every wait has a bound (`timeout_ms`, named constant with its source); timeouts
  are tested.
- FW-E5 Time comparisons use subtraction (`(int32_t)(now - deadline) >= 0`), safe across
  wrap-around.
- FW-E6 Retry loops are bounded with a back-off; failures are counted and surfaced upward.
- FW-E7 Asserts only for programmer errors, no side effects in them, policy defined
  (debug/release).
- FW-E8 Watchdog fed by a supervisor that proves liveness, not by a timer ISR; reset cause
  recorded; fault handler captures state; outputs go to a safe state.

## FW-M: Memory and types

- FW-M1 No `malloc`/`free` after start-up; objects and buffers are static or
  caller-provided; pools for variable-lifetime data have a counter of the lowest free
  count.
- FW-M2 No recursion, no variable-length arrays; large buffers are not stack locals.
- FW-M3 `const` tables are in flash (code-space qualifier on Harvard cores); `static` on
  everything not exported; no variables defined in headers.
- FW-M4 Fixed-width types for registers, wire data, and storage; `size_t` for sizes; no
  reliance on the width of `int`.
- FW-M5 Integer promotion and overflow considered (`(uint16_t)b[0] << 8`, signed overflow,
  sign extension of narrow fields, division by zero).
- FW-M6 No struct overlay on buffers, no bit-fields for hardware or wire formats; explicit
  serialization with endianness helpers; lengths checked before reading; every buffer
  write is bounded by the buffer's size.
- FW-M7 Flash/RAM budget checked from the map file; stack depth known (8051: internal
  stack and call depth); no `printf("%f")` pulling in float formatting on a small target.

## FW-P: Platform specifics (read the matching platform file)

- FW-P1 ESP-IDF: `ESP_ERROR_CHECK` only in start-up; IRAM-safe ISRs touch only IRAM/DRAM
  (including `const` tables); stack sizes in bytes; DMA memory capabilities;
  `sdkconfig.defaults` in sync.
- FW-P2 STM32: only `USER CODE` regions edited in generated files; I2C address shifted
  exactly once; weak callbacks overridden in port files; HAL time base vs RTOS; NVIC
  grouping and FromISR priorities; cache maintenance on F7/H7.
- FW-P3 Nordic/Zephyr: pins and addresses from devicetree; negative errno handled; no
  blocking in ISR or `k_timer`; work handlers short; Kconfig dependencies verified in the
  build log.
- FW-P4 NXP: generated `pin_mux`/`clock_config`/`peripherals` untouched; address
  convention of the driver; blocking transfers bounded; i.MX RT placement of DMA buffers
  and hot code.
- FW-P5 FX2LP: `SYNCDELAY` present; both interrupt flags cleared; `HSNAK` or stall on every
  control transfer; memory space on every pointer; reentrancy of shared functions; stack
  budget; descriptors and endpoint config from one set of constants.
- FW-P6 FX3: DMA buffers 32-byte aligned and sized; streams started and stopped from the
  app thread; teardown on reset/disconnect; endpoint config matches the descriptors per
  speed; `CyU3PReturnStatus_t` mapped, not swallowed.

## FW-T: Tests, test commands, and style

- FW-T1 Drivers and services have host tests against doubles: argument checks, normal
  path, each error path, boundaries, state transitions; tests run in CI with warnings as
  errors (how: the `testing` skill).
- FW-T2 Parsers and converters have table-driven tests from datasheet or captured data.
- FW-T3 The firmware answers `version` with the full generated version (`OK <version>`),
  prints `READY <version>` once at boot, and keeps test-only commands behind
  `FW_TEST_COMMANDS` ([test-commands.md](test-commands.md)).
- FW-T4 Hardware constants cite their source (datasheet section, errata, SDK file); units
  are in names.
- FW-T5 Comments are in English and explain why; no commented-out code; `TODO(owner)` has
  an owner.
- FW-T6 Names follow the module prefix and layer conventions; deviations from MISRA-style
  rules are recorded with a reason.
- FW-T7 Generated files are regenerated from their source (`.ioc`, `.mex`, GPIF Designer
  project, devicetree), not hand-edited, and the source is committed.

## Report format

```
Reviewed: <what>, <n> must fix, <n> should fix, <n> consider

## Must fix
drivers/drv_foo.c:88  [FW-E4] The bus wait has no timeout: a held SDA line hangs the sensor
  task forever, and the watchdog is fed by the timer ISR, so the system never resets.
  ->  Pass cfg->timeout_ms to hal_i2c_write_read(); map FW_ERR_TIMEOUT to one retry, then a fault.

## Should fix
...

## Consider
...

## Later (code the change did not touch)
...

Not reviewed: <sections skipped and why>
Open questions: <items that need the datasheet or the developer>
```

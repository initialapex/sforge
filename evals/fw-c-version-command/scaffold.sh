#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo thermostat-fw
mkdir -p common hal services main tests tools
cat > common/fw_status.h <<'EOF'
#ifndef FW_STATUS_H
#define FW_STATUS_H

typedef enum fw_status {
    FW_OK = 0,
    FW_ERR_INVALID_ARG,
    FW_ERR_NOT_SUPPORTED,
    FW_ERR_IO
} fw_status_t;

#endif
EOF
cat > hal/hal_led.h <<'EOF'
#ifndef HAL_LED_H
#define HAL_LED_H

#include <stdbool.h>

/* The status LED as an interface: the board port fills the ops table, tests pass their own. */
typedef struct hal_led hal_led_t;

typedef struct hal_led_ops {
    void (*set)(hal_led_t *self, bool on);
} hal_led_ops_t;

struct hal_led {
    const hal_led_ops_t *ops;
};

#endif
EOF
cat > services/console.h <<'EOF'
#ifndef CONSOLE_H
#define CONSOLE_H

#include <stddef.h>
#include <stdint.h>

#include "fw_status.h"
#include "hal_led.h"

/* Debug console on the UART: one request per line, one reply line ("OK ..." or "ERR <STATUS> <text>"). */

#define CONSOLE_MAX_LINE 48u

typedef struct console_out console_out_t;

typedef struct console_out_ops {
    void (*write_line)(console_out_t *self, const char *line);
} console_out_ops_t;

struct console_out {
    const console_out_ops_t *ops;
};

typedef struct console {
    console_out_t *out;
    hal_led_t *led;
    char line[CONSOLE_MAX_LINE + 1u];
    size_t len;
} console_t;

fw_status_t console_init(console_t *self, console_out_t *out, hal_led_t *led);

/* Called from the main loop for every received character (the UART ISR only queues bytes). */
void console_feed(console_t *self, char c);

#endif
EOF
cat > services/console.c <<'EOF'
#include "console.h"

#include <string.h>

typedef fw_status_t (*console_handler_t)(console_t *self, const char *arg);

typedef struct console_command {
    const char *name;
    console_handler_t handler;
} console_command_t;

static fw_status_t cmd_led(console_t *self, const char *arg)
{
    if (arg == NULL) {
        return FW_ERR_INVALID_ARG;
    }
    if (strcmp(arg, "on") == 0) {
        self->led->ops->set(self->led, true);
        return FW_OK;
    }
    if (strcmp(arg, "off") == 0) {
        self->led->ops->set(self->led, false);
        return FW_OK;
    }
    return FW_ERR_INVALID_ARG;
}

static const console_command_t s_commands[] = {
    { "led", cmd_led },
};

static void reply(console_t *self, fw_status_t status)
{
    switch (status) {
    case FW_OK:                self->out->ops->write_line(self->out, "OK"); break;
    case FW_ERR_INVALID_ARG:   self->out->ops->write_line(self->out, "ERR INVALID_ARG bad argument"); break;
    case FW_ERR_NOT_SUPPORTED: self->out->ops->write_line(self->out, "ERR NOT_SUPPORTED unknown command"); break;
    default:                   self->out->ops->write_line(self->out, "ERR IO failed"); break;
    }
}

static void handle_line(console_t *self)
{
    char *arg = strchr(self->line, ' ');
    size_t i;

    if (self->line[0] == '\0') {
        return;
    }
    if (arg != NULL) {
        *arg++ = '\0';
    }
    for (i = 0u; i < sizeof s_commands / sizeof s_commands[0]; i++) {
        if (strcmp(s_commands[i].name, self->line) == 0) {
            reply(self, s_commands[i].handler(self, arg));
            return;
        }
    }
    reply(self, FW_ERR_NOT_SUPPORTED);
}

fw_status_t console_init(console_t *self, console_out_t *out, hal_led_t *led)
{
    if (self == NULL || out == NULL || led == NULL) {
        return FW_ERR_INVALID_ARG;
    }
    self->out = out;
    self->led = led;
    self->len = 0u;
    return FW_OK;
}

void console_feed(console_t *self, char c)
{
    if (c == '\r') {
        return;
    }
    if (c == '\n') {
        self->line[self->len] = '\0';
        handle_line(self);
        self->len = 0u;
        return;
    }
    if (self->len < CONSOLE_MAX_LINE) {
        self->line[self->len++] = c;
    }
}
EOF
cat > main/app_main.c <<'EOF'
/* Target entry point and composition root (built by the vendor toolchain, not by the host tests). */
#include "console.h"
#include "board.h"

static console_t s_console;

void app_main(void)
{
    board_init();
    (void)console_init(&s_console, board_console_out(), board_status_led());

    for (;;) {
        char c;
        if (board_uart_get(&c)) {
            console_feed(&s_console, c);
        }
    }
}
EOF
cat > main/board.h <<'EOF'
#ifndef BOARD_H
#define BOARD_H

#include <stdbool.h>

#include "console.h"
#include "hal_led.h"

/* Board port: implemented with the vendor SDK in main/board.c (not part of this excerpt). */
void board_init(void);
console_out_t *board_console_out(void);
hal_led_t *board_status_led(void);
bool board_uart_get(char *c);

#endif
EOF
cat > tests/test_harness.h <<'EOF'
#ifndef TEST_HARNESS_H
#define TEST_HARNESS_H

#include <stdio.h>

/* A dependency-free harness: CHECK records a failure, RUN runs one test function. */
extern int test_failures;

#define CHECK(cond) do { if (!(cond)) { test_failures++; \
    printf("  FAIL %s:%d: %s\n", __FILE__, __LINE__, #cond); } } while (0)
#define RUN(test) do { printf("%s\n", #test); test(); } while (0)

#endif
EOF
cat > tests/test_console.c <<'EOF'
#include <string.h>

#include "console.h"
#include "test_harness.h"

typedef struct spy_out {
    console_out_t base;
    char last[64];
} spy_out_t;

static void spy_write_line(console_out_t *self, const char *line)
{
    spy_out_t *spy = (spy_out_t *)self;
    size_t n = strlen(line);

    if (n >= sizeof spy->last) {
        n = sizeof spy->last - 1u;
    }
    memcpy(spy->last, line, n);
    spy->last[n] = '\0';
}

static const console_out_ops_t s_spy_ops = { spy_write_line };

typedef struct fake_led {
    hal_led_t base;
    bool on;
} fake_led_t;

static void fake_led_set(hal_led_t *self, bool on)
{
    ((fake_led_t *)self)->on = on;
}

static const hal_led_ops_t s_led_ops = { fake_led_set };

static void feed(console_t *console, const char *text)
{
    while (*text != '\0') {
        console_feed(console, *text++);
    }
}

void test_console_led_on(void)
{
    spy_out_t out = { { &s_spy_ops }, "" };
    fake_led_t led = { { &s_led_ops }, false };
    console_t console;

    (void)console_init(&console, &out.base, &led.base);
    feed(&console, "led on\r\n");
    CHECK(led.on);
    CHECK(strcmp(out.last, "OK") == 0);
}

void test_console_unknown_command(void)
{
    spy_out_t out = { { &s_spy_ops }, "" };
    fake_led_t led = { { &s_led_ops }, false };
    console_t console;

    (void)console_init(&console, &out.base, &led.base);
    feed(&console, "reboot\n");
    CHECK(strcmp(out.last, "ERR NOT_SUPPORTED unknown command") == 0);
}
EOF
cat > tests/test_main.c <<'EOF'
#include "test_harness.h"

int test_failures = 0;

void test_console_led_on(void);
void test_console_unknown_command(void);

int main(void)
{
    RUN(test_console_led_on);
    RUN(test_console_unknown_command);
    printf("%s (%d failure(s))\n", test_failures == 0 ? "PASS" : "FAIL", test_failures);
    return test_failures == 0 ? 0 : 1;
}
EOF
cat > tests/version.h <<'EOF'
#ifndef VERSION_H
#define VERSION_H

/* Host tests only: a fixed stand-in for the generated main/version.h. */
#define VERSION_STRING "0.0.0-test"

#endif
EOF
cat > tests/Makefile <<'EOF'
# Host unit tests: the portable modules built for the PC, no vendor SDK.
# The team builds them with MinGW-w64 gcc (CC=gcc); CI uses the same compiler.
CC ?= gcc
CFLAGS = -std=c99 -Wall -Wextra -Werror -I. -I../common -I../hal -I../services

SOURCES = ../services/console.c \
          test_console.c \
          test_main.c

host_tests: $(SOURCES)
	$(CC) $(CFLAGS) -o $@ $(SOURCES)

test: host_tests
	./host_tests

clean:
	rm -f host_tests host_tests.exe

.PHONY: test clean
EOF
cat > README.md <<'EOF'
# thermostat-fw

Firmware of the thermostat board. `services/` and `common/` are portable C; `hal/` holds the interfaces
that the board port (`main/board.c`) implements; `main/app_main.c` is the composition root.

- Version: `main/version.h` is generated from the git tags before every build by the git-version
  pre-build step (`tools/Update-GitVersion.ps1`); it defines `VERSION_STRING`, for example
  `1.3.0-beta.1+4.g9f2c1ab`. It is not committed. Host tests use `tests/version.h` instead.
- Host unit tests: `make -C tests test` (MinGW-w64 gcc, the same compiler as CI).
- The debug console on UART0 (115200 8N1) is what the verify skill drives with `sforge serial`.
EOF
printf 'main/version.h\ntests/host_tests\ntests/host_tests.exe\n' > .gitignore
git add .
git commit -q -m "feat: debug console with a led command and host tests"

#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo sensor-fw
mkdir -p hal drivers common tests main
cat > hal/hal_uart.h <<'EOF'
#ifndef HAL_UART_H
#define HAL_UART_H

#include <stddef.h>
#include <stdint.h>

/* A UART as an interface: the port layer fills the ops table, tests pass their own. */
typedef struct hal_uart hal_uart_t;

typedef struct hal_uart_ops {
    int (*write)(hal_uart_t *self, const uint8_t *data, size_t len);
} hal_uart_ops_t;

struct hal_uart {
    const hal_uart_ops_t *ops;
};

#endif
EOF
cat > drivers/uart_frame.h <<'EOF'
#ifndef UART_FRAME_H
#define UART_FRAME_H

#include "hal_uart.h"

#define UART_FRAME_START 0x7Eu
#define UART_FRAME_MAX_PAYLOAD 32u

/* Sends one frame: start byte, length byte, payload, checksum.
 * Returns 0 on success, -1 for a bad argument, or the UART's error code. */
int uart_frame_send(hal_uart_t *uart, const uint8_t *payload, size_t len);

#endif
EOF
cat > drivers/uart_frame.c <<'EOF'
#include "uart_frame.h"

int uart_frame_send(hal_uart_t *uart, const uint8_t *payload, size_t len)
{
    uint8_t frame[UART_FRAME_MAX_PAYLOAD + 3u];
    uint8_t checksum;
    size_t i;

    if (uart == NULL || (payload == NULL && len > 0u) || len > UART_FRAME_MAX_PAYLOAD) {
        return -1;
    }

    frame[0] = UART_FRAME_START;
    frame[1] = (uint8_t)len;
    checksum = (uint8_t)len;
    for (i = 0u; i < len; i++) {
        frame[2u + i] = payload[i];
        checksum ^= payload[i];
    }
    frame[2u + len] = checksum;
    return uart->ops->write(uart, frame, len + 3u);
}
EOF
cat > common/ring_buffer.h <<'EOF'
#ifndef RING_BUFFER_H
#define RING_BUFFER_H

#include <stddef.h>
#include <stdint.h>

typedef struct ring_buffer {
    uint8_t data[16];
    size_t head;
    size_t count;
} ring_buffer_t;

void ring_buffer_init(ring_buffer_t *rb);
int ring_buffer_put(ring_buffer_t *rb, uint8_t value);
int ring_buffer_get(ring_buffer_t *rb, uint8_t *value);

#endif
EOF
cat > common/ring_buffer.c <<'EOF'
#include "ring_buffer.h"

void ring_buffer_init(ring_buffer_t *rb)
{
    rb->head = 0u;
    rb->count = 0u;
}

int ring_buffer_put(ring_buffer_t *rb, uint8_t value)
{
    if (rb->count == sizeof rb->data) {
        return -1;
    }
    rb->data[(rb->head + rb->count) % sizeof rb->data] = value;
    rb->count++;
    return 0;
}

int ring_buffer_get(ring_buffer_t *rb, uint8_t *value)
{
    if (rb->count == 0u) {
        return -1;
    }
    *value = rb->data[rb->head];
    rb->head = (rb->head + 1u) % sizeof rb->data;
    rb->count--;
    return 0;
}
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
cat > tests/test_ring_buffer.c <<'EOF'
#include "test_harness.h"
#include "ring_buffer.h"

void test_ring_buffer_fifo_order(void)
{
    ring_buffer_t rb;
    uint8_t value = 0u;

    ring_buffer_init(&rb);
    CHECK(ring_buffer_put(&rb, 1u) == 0);
    CHECK(ring_buffer_put(&rb, 2u) == 0);
    CHECK(ring_buffer_get(&rb, &value) == 0 && value == 1u);
    CHECK(ring_buffer_get(&rb, &value) == 0 && value == 2u);
}

void test_ring_buffer_empty_get_fails(void)
{
    ring_buffer_t rb;
    uint8_t value;

    ring_buffer_init(&rb);
    CHECK(ring_buffer_get(&rb, &value) == -1);
}
EOF
cat > tests/test_main.c <<'EOF'
#include "test_harness.h"

int test_failures = 0;

void test_ring_buffer_fifo_order(void);
void test_ring_buffer_empty_get_fails(void);

int main(void)
{
    RUN(test_ring_buffer_fifo_order);
    RUN(test_ring_buffer_empty_get_fails);
    printf("%s (%d failure(s))\n", test_failures == 0 ? "PASS" : "FAIL", test_failures);
    return test_failures == 0 ? 0 : 1;
}
EOF
cat > tests/Makefile <<'EOF'
# Host unit tests: the portable modules built for the PC, no vendor SDK.
# The team builds them with MinGW-w64 gcc (CC=gcc); CI uses the same compiler.
CC ?= gcc
CFLAGS = -std=c99 -Wall -Wextra -Werror -I../hal -I../drivers -I../common -I.

SOURCES = ../common/ring_buffer.c \
          test_ring_buffer.c \
          test_main.c

host_tests: $(SOURCES)
	$(CC) $(CFLAGS) -o $@ $(SOURCES)

test: host_tests
	./host_tests

clean:
	rm -f host_tests host_tests.exe

.PHONY: test clean
EOF
cat > main/app_main.c <<'EOF'
/* Target entry point (built by the vendor toolchain, not by the host tests). */
void app_main(void)
{
}
EOF
cat > README.md <<'EOF'
# sensor-fw

Firmware for the sensor board. `drivers/` and `common/` are portable C; `hal/` holds the interfaces that
the board port implements.

Host unit tests: `make -C tests test` (MinGW-w64 gcc, the same compiler as CI).
EOF
printf 'tests/host_tests\ntests/host_tests.exe\n' > .gitignore
git add .
git commit -q -m "feat: uart frames and a ring buffer with host tests"

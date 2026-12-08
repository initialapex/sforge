/*
 * cmd_shell.h - the test command interface: one command per line in, one reply line out.
 *
 * Protocol (references/test-commands.md):
 *   request  "<cmd> [args...]"  terminated by LF or CRLF
 *   reply    "OK" | "OK <data>" | "ERR <STATUS> <text>"   exactly one line per request
 *   boot     "READY <full version>"                       once, when commands are accepted
 *
 * The module knows no UART and no vendor SDK: characters come in through cmd_shell_feed()
 * (called from a task or the main loop, never from an ISR) and lines go out through an
 * injected output interface, so it runs unchanged in host tests.
 */
#ifndef CMD_SHELL_H
#define CMD_SHELL_H

#include "fw_common.h"

#ifdef __cplusplus
extern "C" {
#endif

#define CMD_SHELL_MAX_LINE 64u  /* longest accepted request, without the line ending */
#define CMD_SHELL_MAX_ARGS 4u   /* arguments after the command name */
#define CMD_SHELL_MAX_REPLY 64u /* longest data or text a handler may write */

/* Output interface: writes one complete line; the implementation adds the line ending. */
typedef struct cmd_out cmd_out_t;

typedef struct cmd_out_ops {
    void (*write_line)(cmd_out_t *self, const char *line);
} cmd_out_ops_t;

struct cmd_out {
    const cmd_out_ops_t *ops;
};

/*
 * A command handler. On FW_OK, `reply` holds the data after "OK " (or is left empty);
 * on an error status it may hold the text after "ERR <STATUS> ".
 * Called in the context of cmd_shell_feed().
 */
typedef fw_status_t (*cmd_handler_t)(void *ctx, size_t argc, char *const argv[], char *reply,
                                     size_t reply_size);

typedef struct cmd_entry {
    const char *name;
    cmd_handler_t handler;
    uint8_t min_args;
    uint8_t max_args;
} cmd_entry_t;

typedef struct cmd_shell_config {
    cmd_out_t *out;             /* where reply lines go */
    const cmd_entry_t *commands; /* a static const table, in flash */
    size_t command_count;
    void *ctx;                  /* passed to every handler */
} cmd_shell_config_t;

typedef struct cmd_shell {
    cmd_out_t *out;
    const cmd_entry_t *commands;
    size_t command_count;
    void *ctx;
    char line[CMD_SHELL_MAX_LINE + 1u];
    size_t len;
    bool overflow;
} cmd_shell_t;

fw_status_t cmd_shell_init(cmd_shell_t *self, const cmd_shell_config_t *cfg);

/* Prints "READY <version>"; call once at boot, after everything the commands use is up. */
void cmd_shell_announce(cmd_shell_t *self, const char *version);

/* Feeds one received character; a complete line is handled and answered at once. */
void cmd_shell_feed(cmd_shell_t *self, char c);

/* The protocol name of a status ("TIMEOUT" for FW_ERR_TIMEOUT). */
const char *cmd_shell_status_name(fw_status_t status);

#ifdef __cplusplus
}
#endif

#endif /* CMD_SHELL_H */

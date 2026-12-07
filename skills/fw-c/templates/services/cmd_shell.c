#include "cmd_shell.h"

#include <stdio.h>
#include <string.h>

/* A reply line: "ERR " + the longest status name + " " + the handler's text. */
#define CMD_SHELL_LINE_OUT (CMD_SHELL_MAX_REPLY + 32u)

static void write_line(cmd_shell_t *self, const char *line)
{
    self->out->ops->write_line(self->out, line);
}

static void reply_error(cmd_shell_t *self, fw_status_t status, const char *text)
{
    char out[CMD_SHELL_LINE_OUT];

    (void)snprintf(out, sizeof(out), "ERR %s %s", cmd_shell_status_name(status), text);
    write_line(self, out);
}

/* Splits the line in place at spaces; returns the number of words, or SIZE_MAX if too many. */
static size_t split_words(char *line, char *words[], size_t max_words)
{
    size_t count = 0u;
    char *p = line;

    while (*p != '\0') {
        while (*p == ' ') {
            *p++ = '\0';
        }
        if (*p == '\0') {
            break;
        }
        if (count == max_words) {
            return SIZE_MAX;
        }
        words[count++] = p;
        while (*p != ' ' && *p != '\0') {
            p++;
        }
    }
    return count;
}

static const cmd_entry_t *find_command(const cmd_shell_t *self, const char *name)
{
    size_t i;

    for (i = 0u; i < self->command_count; i++) {
        if (strcmp(self->commands[i].name, name) == 0) {
            return &self->commands[i];
        }
    }
    return NULL;
}

static void handle_line(cmd_shell_t *self)
{
    char *words[CMD_SHELL_MAX_ARGS + 1u];
    char reply[CMD_SHELL_MAX_REPLY + 1u];
    char out[CMD_SHELL_LINE_OUT];
    const cmd_entry_t *cmd;
    size_t count;
    size_t argc;
    fw_status_t status;

    count = split_words(self->line, words, FW_ARRAY_SIZE(words));
    if (count == 0u) {
        return; /* an empty line gets no reply */
    }
    if (count == SIZE_MAX) {
        reply_error(self, FW_ERR_INVALID_ARG, "too many arguments");
        return;
    }

    cmd = find_command(self, words[0]);
    if (cmd == NULL) {
        reply_error(self, FW_ERR_NOT_SUPPORTED, "unknown command");
        return;
    }

    argc = count - 1u;
    if (argc < cmd->min_args || argc > cmd->max_args) {
        reply_error(self, FW_ERR_INVALID_ARG, "wrong number of arguments");
        return;
    }

    reply[0] = '\0';
    status = cmd->handler(self->ctx, argc, &words[1], reply, sizeof(reply));
    if (status != FW_OK) {
        reply_error(self, status, (reply[0] != '\0') ? reply : "failed");
        return;
    }

    if (reply[0] == '\0') {
        write_line(self, "OK");
    } else {
        (void)snprintf(out, sizeof(out), "OK %s", reply);
        write_line(self, out);
    }
}

fw_status_t cmd_shell_init(cmd_shell_t *self, const cmd_shell_config_t *cfg)
{
    if (self == NULL || cfg == NULL || cfg->out == NULL || cfg->out->ops == NULL ||
        cfg->out->ops->write_line == NULL || cfg->commands == NULL) {
        return FW_ERR_INVALID_ARG;
    }
    self->out = cfg->out;
    self->commands = cfg->commands;
    self->command_count = cfg->command_count;
    self->ctx = cfg->ctx;
    self->len = 0u;
    self->overflow = false;
    return FW_OK;
}

void cmd_shell_announce(cmd_shell_t *self, const char *version)
{
    char out[CMD_SHELL_LINE_OUT];

    (void)snprintf(out, sizeof(out), "READY %s", version);
    write_line(self, out);
}

void cmd_shell_feed(cmd_shell_t *self, char c)
{
    if (c == '\r') {
        return; /* CRLF and LF both end a line */
    }
    if (c == '\n') {
        if (self->overflow) {
            reply_error(self, FW_ERR_OVERFLOW, "line too long");
        } else {
            self->line[self->len] = '\0';
            handle_line(self);
        }
        self->len = 0u;
        self->overflow = false;
        return;
    }
    if (self->len < CMD_SHELL_MAX_LINE) {
        self->line[self->len++] = c;
    } else {
        self->overflow = true; /* drop the rest of the line, answer once at its end */
    }
}

const char *cmd_shell_status_name(fw_status_t status)
{
    switch (status) {
    case FW_OK:                return "OK";
    case FW_ERR_INVALID_ARG:   return "INVALID_ARG";
    case FW_ERR_INVALID_STATE: return "INVALID_STATE";
    case FW_ERR_TIMEOUT:       return "TIMEOUT";
    case FW_ERR_BUSY:          return "BUSY";
    case FW_ERR_IO:            return "IO";
    case FW_ERR_NO_MEM:        return "NO_MEM";
    case FW_ERR_NOT_SUPPORTED: return "NOT_SUPPORTED";
    case FW_ERR_OVERFLOW:      return "OVERFLOW";
    default:                   return "UNKNOWN";
    }
}

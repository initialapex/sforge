#include <stdio.h>
#include <string.h>

#include "cmd_shell.h"
#include "fw_test.h"

/* In the firmware this comes from version.h, generated from the git tags (git-version). */
#define VERSION_STRING "1.4.0-beta.2+7.g1a2b3c4"

#ifndef FW_TEST_COMMANDS
#define FW_TEST_COMMANDS 1 /* the host test build includes the test-only commands */
#endif

/* A spy output: keeps the last line written and counts the lines. */
typedef struct spy_out {
    cmd_out_t base;
    char last[128];
    int lines;
} spy_out_t;

static void spy_write_line(cmd_out_t *self, const char *line)
{
    spy_out_t *spy = FW_CONTAINER_OF(self, spy_out_t, base);

    (void)snprintf(spy->last, sizeof(spy->last), "%s", line);
    spy->lines++;
}

static const cmd_out_ops_t s_spy_ops = { spy_write_line };

static fw_status_t cmd_version(void *ctx, size_t argc, char *const argv[], char *reply,
                               size_t reply_size)
{
    int written;

    FW_UNUSED(ctx);
    FW_UNUSED(argc);
    FW_UNUSED(argv);
    written = snprintf(reply, reply_size, "%s", VERSION_STRING);
    return (written >= 0 && (size_t)written < reply_size) ? FW_OK : FW_ERR_NO_MEM;
}

#if FW_TEST_COMMANDS
/* A test-only command: fails on purpose, to show how a handler reports an error. */
static fw_status_t cmd_fail(void *ctx, size_t argc, char *const argv[], char *reply,
                            size_t reply_size)
{
    FW_UNUSED(ctx);
    FW_UNUSED(argc);
    FW_UNUSED(argv);
    (void)snprintf(reply, reply_size, "sensor did not answer");
    return FW_ERR_TIMEOUT;
}
#endif

static const cmd_entry_t s_commands[] = {
    { "version", cmd_version, 0u, 0u },
#if FW_TEST_COMMANDS
    { "fail", cmd_fail, 0u, 1u },
#endif
};

static void setup(spy_out_t *out, cmd_shell_t *shell)
{
    cmd_shell_config_t cfg;

    memset(out, 0, sizeof(*out));
    out->base.ops = &s_spy_ops;
    cfg.out = &out->base;
    cfg.commands = s_commands;
    cfg.command_count = FW_ARRAY_SIZE(s_commands);
    cfg.ctx = NULL;
    (void)cmd_shell_init(shell, &cfg);
}

static void feed_text(cmd_shell_t *shell, const char *text)
{
    while (*text != '\0') {
        cmd_shell_feed(shell, *text++);
    }
}

static void test_version_answers_ok_with_the_full_version(void)
{
    spy_out_t out;
    cmd_shell_t shell;

    setup(&out, &shell);
    feed_text(&shell, "version\r\n");
    TEST_ASSERT_EQUAL_INT(1, out.lines);
    TEST_ASSERT_TRUE(strcmp(out.last, "OK " VERSION_STRING) == 0);
}

static void test_announce_prints_the_ready_line(void)
{
    spy_out_t out;
    cmd_shell_t shell;

    setup(&out, &shell);
    cmd_shell_announce(&shell, VERSION_STRING);
    TEST_ASSERT_TRUE(strcmp(out.last, "READY " VERSION_STRING) == 0);
}

static void test_unknown_command_answers_not_supported(void)
{
    spy_out_t out;
    cmd_shell_t shell;

    setup(&out, &shell);
    feed_text(&shell, "reboot\n");
    TEST_ASSERT_TRUE(strcmp(out.last, "ERR NOT_SUPPORTED unknown command") == 0);
}

static void test_wrong_argument_count_answers_invalid_arg(void)
{
    spy_out_t out;
    cmd_shell_t shell;

    setup(&out, &shell);
    feed_text(&shell, "version now\n");
    TEST_ASSERT_TRUE(strcmp(out.last, "ERR INVALID_ARG wrong number of arguments") == 0);
}

static void test_handler_error_answers_err_with_the_status_name(void)
{
    spy_out_t out;
    cmd_shell_t shell;

    setup(&out, &shell);
    feed_text(&shell, "fail\n");
    TEST_ASSERT_TRUE(strcmp(out.last, "ERR TIMEOUT sensor did not answer") == 0);
}

static void test_too_long_line_answers_overflow_once_and_the_next_line_works(void)
{
    spy_out_t out;
    cmd_shell_t shell;
    size_t i;

    setup(&out, &shell);
    for (i = 0u; i < CMD_SHELL_MAX_LINE + 10u; i++) {
        cmd_shell_feed(&shell, 'x');
    }
    cmd_shell_feed(&shell, '\n');
    TEST_ASSERT_EQUAL_INT(1, out.lines);
    TEST_ASSERT_TRUE(strcmp(out.last, "ERR OVERFLOW line too long") == 0);

    feed_text(&shell, "version\n");
    TEST_ASSERT_TRUE(strcmp(out.last, "OK " VERSION_STRING) == 0);
}

static void test_empty_lines_and_extra_spaces_are_accepted(void)
{
    spy_out_t out;
    cmd_shell_t shell;

    setup(&out, &shell);
    feed_text(&shell, "\r\n\n   version   \n");
    TEST_ASSERT_EQUAL_INT(1, out.lines);
    TEST_ASSERT_TRUE(strcmp(out.last, "OK " VERSION_STRING) == 0);
}

void run_cmd_shell_tests(void)
{
    RUN_TEST(test_version_answers_ok_with_the_full_version);
    RUN_TEST(test_announce_prints_the_ready_line);
    RUN_TEST(test_unknown_command_answers_not_supported);
    RUN_TEST(test_wrong_argument_count_answers_invalid_arg);
    RUN_TEST(test_handler_error_answers_err_with_the_status_name);
    RUN_TEST(test_too_long_line_answers_overflow_once_and_the_next_line_works);
    RUN_TEST(test_empty_lines_and_extra_spaces_are_accepted);
}

#include <stdio.h>

#include "fw_test.h"

void run_tmp102_tests(void);
void run_thermal_monitor_tests(void);
void run_cmd_shell_tests(void);

int main(void)
{
    printf("tmp102 driver\n");
    run_tmp102_tests();
    printf("thermal monitor service\n");
    run_thermal_monitor_tests();
    printf("command shell\n");
    run_cmd_shell_tests();
    return fw_test_summary();
}

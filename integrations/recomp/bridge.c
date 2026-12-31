#include <stddef.h>
#include "rl_achievements.h"

__declspec(dllexport) int mp4_init(void) { return rl_ach_init("", NULL, NULL); }
__declspec(dllexport) void mp4_tick(void) { rl_ach_frame(); }
__declspec(dllexport) void mp4_load(void) { rl_ach_save_loaded(); }
__declspec(dllexport) void mp4_event(const char *id, int prior) {
    if (prior) rl_ach_event_earlier(id);
    else rl_ach_event(id);
}
__declspec(dllexport) void mp4_casual(void) { rl_ach_casual("assisted_session"); }
__declspec(dllexport) void mp4_stop(void) { rl_ach_shutdown(); }

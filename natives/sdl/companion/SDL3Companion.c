/* SDL3Companion: see SDL3Companion.h. */
#include "SDL3Companion.h"

bool MicroEngine_SDL_SetError(const char *message)
{
    return SDL_SetError("%s", message);
}

void MicroEngine_SDL_Log(const char *message)
{
    SDL_Log("%s", message);
}

void MicroEngine_SDL_LogMessage(int category, SDL_LogPriority priority, const char *message)
{
    SDL_LogMessage(category, priority, "%s", message);
}

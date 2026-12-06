/* What SDL3Companion exports (natives/README.md, companions): SDL's variadic functions with a fixed format, which
   .NET can call on every runtime. The bindings generator reads this header; natives/sdl/native.json builds it. */
#ifndef MICROENGINE_SDL3_COMPANION_H
#define MICROENGINE_SDL3_COMPANION_H

#include <SDL3/SDL.h>

/* SDL_SetError("%s", message): sets the error a later SDL_GetError returns, and returns false. */
extern bool MicroEngine_SDL_SetError(const char *message);

/* SDL_Log("%s", message). */
extern void MicroEngine_SDL_Log(const char *message);

/* SDL_LogMessage(category, priority, "%s", message). */
extern void MicroEngine_SDL_LogMessage(int category, SDL_LogPriority priority, const char *message);

#endif

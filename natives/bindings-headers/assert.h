/* A hosted C header for binding generation (natives/README.md): assertions that check nothing, and C11's
   static_assert, which the compiler itself provides. Bindings come from what a library declares, not from a
   platform's C library. */
#define assert(e) ((void)0)
#ifndef __cplusplus
#define static_assert _Static_assert
#endif

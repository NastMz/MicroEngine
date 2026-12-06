/* A hosted C header for binding generation (natives/README.md): the math functions library headers call in their
   inline functions, as the compiler's own builtins. Bindings come from what a library declares, not from a platform's
   C library. */
#define sqrtf(x) __builtin_sqrtf(x)
#define nextafterf(x, y) __builtin_nextafterf(x, y)

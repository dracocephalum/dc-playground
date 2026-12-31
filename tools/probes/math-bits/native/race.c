/* What the CORE-MATH project's functions, which are rounded correctly,
   cost in the C they are written in, against the C library's own of the
   system this is built on: each function over values made as the probe
   makes them, timed in turn, round after round; and a fingerprint of
   what each gives, to be held against what the port to C# gave of the
   same values. Built with the functions that compiled, each named by a
   HAVE_ macro. */
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <time.h>

#define COUNT 50000
#define ROUNDS 9

static uint64_t state;
static void seed_with (uint64_t seed) { state = (seed * 0x9E3779B97F4A7C15ull) | 1; }
static uint64_t next (void) { state ^= state << 13; state ^= state >> 7; state ^= state << 17; return state; }
static double unit (void) { return (double) (next () >> 11) * (1.0 / 9007199254740992.0); }
static double between (double low, double high) { return low + ((high - low) * unit ()); }

static double now (void) { struct timespec t; clock_gettime (CLOCK_MONOTONIC, &t); return t.tv_sec * 1e9 + t.tv_nsec; }
static int by_size (const void *a, const void *b) { double x = *(const double *) a, y = *(const double *) b; return (x > y) - (x < y); }
#include <stdlib.h>

static double xs[COUNT], ys[COUNT];
static volatile double kept;

static void race1 (const char *name, double (*exact) (double), double (*own) (double), uint64_t seed, double low, double high)
{
  double t_exact[ROUNDS], t_own[ROUNDS], ratio[ROUNDS], sum = 0;
  uint64_t fingerprint = 14695981039346656037ull, bits;
  int differ = 0;
  seed_with (seed);
  for (int i = 0; i < COUNT; i++)
    {
      xs[i] = between (low, high);
      double right = exact (xs[i]), theirs = own (xs[i]);
      memcpy (&bits, &right, 8);
      fingerprint = (fingerprint ^ bits) * 1099511628211ull;
      differ += memcmp (&right, &theirs, 8) != 0;
    }
  for (int round = -1; round < ROUNDS; round++)
    {
      double began = now ();
      for (int i = 0; i < COUNT; i++) sum += own (xs[i]);
      double first = (now () - began) / COUNT;
      began = now ();
      for (int i = 0; i < COUNT; i++) sum += exact (xs[i]);
      double second = (now () - began) / COUNT;
      if (round >= 0) { t_own[round] = first; t_exact[round] = second; ratio[round] = second / first; }
    }
  kept = sum;
  qsort (t_own, ROUNDS, sizeof (double), by_size);
  qsort (t_exact, ROUNDS, sizeof (double), by_size);
  qsort (ratio, ROUNDS, sizeof (double), by_size);
  printf ("native %s exact:%016llx system-differs:%d system:%.1f ns exact:%.1f ns exact-to-system:%.2f (%.2f to %.2f)\n", name,
          (unsigned long long) fingerprint, differ, t_own[ROUNDS / 2], t_exact[ROUNDS / 2], ratio[ROUNDS / 2], ratio[0], ratio[ROUNDS - 1]);
}

static void race2 (const char *name, double (*exact) (double, double), double (*own) (double, double), uint64_t seed, double low, double high, double low2, double high2)
{
  double t_exact[ROUNDS], t_own[ROUNDS], ratio[ROUNDS], sum = 0;
  uint64_t fingerprint = 14695981039346656037ull, bits;
  int differ = 0;
  seed_with (seed);
  for (int i = 0; i < COUNT; i++)
    {
      xs[i] = between (low, high);
      ys[i] = between (low2, high2);
      double right = exact (xs[i], ys[i]), theirs = own (xs[i], ys[i]);
      memcpy (&bits, &right, 8);
      fingerprint = (fingerprint ^ bits) * 1099511628211ull;
      differ += memcmp (&right, &theirs, 8) != 0;
    }
  for (int round = -1; round < ROUNDS; round++)
    {
      double began = now ();
      for (int i = 0; i < COUNT; i++) sum += own (xs[i], ys[i]);
      double first = (now () - began) / COUNT;
      began = now ();
      for (int i = 0; i < COUNT; i++) sum += exact (xs[i], ys[i]);
      double second = (now () - began) / COUNT;
      if (round >= 0) { t_own[round] = first; t_exact[round] = second; ratio[round] = second / first; }
    }
  kept = sum;
  qsort (t_own, ROUNDS, sizeof (double), by_size);
  qsort (t_exact, ROUNDS, sizeof (double), by_size);
  qsort (ratio, ROUNDS, sizeof (double), by_size);
  printf ("native %s exact:%016llx system-differs:%d system:%.1f ns exact:%.1f ns exact-to-system:%.2f (%.2f to %.2f)\n", name,
          (unsigned long long) fingerprint, differ, t_own[ROUNDS / 2], t_exact[ROUNDS / 2], ratio[ROUNDS / 2], ratio[0], ratio[ROUNDS - 1]);
}

#define ONE(fn, seed, low, high) { extern double cr_##fn (double); race1 (#fn, cr_##fn, fn, seed, low, high); }

int main (void)
{
  /* The seeds are the places the probe has each function at, so that the
     values, and so the fingerprints, are the probe's. */
#ifdef HAVE_sin
  ONE (sin, 1, -10, 10)
#endif
#ifdef HAVE_cos
  ONE (cos, 4, -10, 10)
#endif
#ifdef HAVE_tan
  ONE (tan, 6, -10, 10)
#endif
#ifdef HAVE_asin
  ONE (asin, 7, -1, 1)
#endif
#ifdef HAVE_acos
  ONE (acos, 8, -1, 1)
#endif
#ifdef HAVE_atan
  ONE (atan, 9, -1000, 1000)
#endif
#ifdef HAVE_exp
  ONE (exp, 11, -700, 700)
#endif
#ifdef HAVE_log
  ONE (log, 14, 0.5, 2)
#endif
#ifdef HAVE_log10
  ONE (log10, 15, 0.001, 1000)
#endif
#ifdef HAVE_sinh
  ONE (sinh, 18, -20, 20)
#endif
#ifdef HAVE_cosh
  ONE (cosh, 19, -20, 20)
#endif
#ifdef HAVE_tanh
  ONE (tanh, 20, -20, 20)
#endif
#ifdef HAVE_cbrt
  ONE (cbrt, 22, -1000, 1000)
#endif
#ifdef HAVE_pow
  { extern double cr_pow (double, double); race2 ("pow", cr_pow, pow, 16, 0.01, 100, -20, 20); }
#endif
#ifdef HAVE_atan2
  { extern double cr_atan2 (double, double); race2 ("atan2", cr_atan2, atan2, 10, -1000, 1000, -1000, 1000); }
#endif
  return 0;
}

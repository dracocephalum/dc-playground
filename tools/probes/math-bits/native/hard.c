/* Writes what the CORE-MATH project's sine, cosine, or the two at once
   give of every number in the function's own list of those hardest to
   round, and of each with the other sign: each number and what it gives,
   as their bits, the least significant byte first, for the port to be
   held against. A list has one number a line, as C writes a double in
   hexadecimal, with a remark after some.

     hard <sin|cos|sincos> <the list> <the file to write> */
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

extern double cr_sin (double);
extern double cr_cos (double);
extern void cr_sincos (double, double *, double *);

static void put (FILE *out, double value)
{
  uint64_t bits;
  unsigned char bytes[8];
  memcpy (&bits, &value, 8);
  for (int i = 0; i < 8; i++) bytes[i] = (unsigned char) (bits >> (8 * i));
  fwrite (bytes, 1, 8, out);
}

static void one (FILE *out, const char *function, double x)
{
  put (out, x);
  if (!strcmp (function, "sin")) put (out, cr_sin (x));
  else if (!strcmp (function, "cos")) put (out, cr_cos (x));
  else { double s, c; cr_sincos (x, &s, &c); put (out, s); put (out, c); }
}

int main (int argc, char **argv)
{
  if (argc != 4) return 2;
  FILE *in = fopen (argv[2], "r"), *out = fopen (argv[3], "wb");
  if (!in || !out) return 1;
  char line[256];
  long count = 0;
  while (fgets (line, sizeof line, in))
    {
      if (line[0] == '#' || line[0] == '\n') continue;
      char *end;
      double x = strtod (line, &end);
      if (end == line) continue;
      one (out, argv[1], x);
      one (out, argv[1], -x);
      count += 2;
    }
  fclose (out);
  printf ("native hard %s cases:%ld\n", argv[1], count);
  return 0;
}

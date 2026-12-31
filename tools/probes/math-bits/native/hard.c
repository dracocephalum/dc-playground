/* Writes what the CORE-MATH project's sine gives of every number in its
   own list of those hardest to round, sin.wc: each number and its sine, as
   their bits, the least significant byte first, for the port to be held
   against. The list has one number a line, as C writes a double in
   hexadecimal, with a remark after some. */
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

extern double cr_sin (double);

static void put (FILE *out, double value)
{
  uint64_t bits;
  unsigned char bytes[8];
  memcpy (&bits, &value, 8);
  for (int i = 0; i < 8; i++) bytes[i] = (unsigned char) (bits >> (8 * i));
  fwrite (bytes, 1, 8, out);
}

int main (int argc, char **argv)
{
  if (argc != 3) return 2;
  FILE *in = fopen (argv[1], "r"), *out = fopen (argv[2], "wb");
  if (!in || !out) return 1;
  char line[256];
  long count = 0;
  while (fgets (line, sizeof line, in))
    {
      if (line[0] == '#' || line[0] == '\n') continue;
      char *end;
      double x = strtod (line, &end);
      if (end == line) continue;
      /* Each number and the one of the other sign, which the list leaves
         to the function's symmetry. */
      put (out, x); put (out, cr_sin (x));
      put (out, -x); put (out, cr_sin (-x));
      count += 2;
    }
  fclose (out);
  printf ("native hard sin cases:%ld\n", count);
  return 0;
}

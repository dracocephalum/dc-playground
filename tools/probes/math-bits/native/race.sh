#!/usr/bin/env bash
# Builds the CORE-MATH project's functions from its public sources, each
# that compiles, with the program beside this that times them against the
# system's own, and runs it: once built for the processor it runs on, and
# once for any processor of its kind.
#
#   race.sh <a folder to work in>
set -uo pipefail

here=$(cd "$(dirname "$0")" && pwd)
work=$1
mkdir -p "$work"
cd "$work"
[ -d core-math ] || git clone --quiet --depth 1 https://gitlab.inria.fr/core-math/core-math.git || { echo "native sources not-fetched"; exit 0; }
echo "native sources $(git -C core-math rev-parse --short HEAD) $(${CC:-cc} --version | head -n 1)"

for build in "for-this-processor:-O3 -march=native" "for-any-processor:-O3"; do
  name=${build%%:*}
  flags=${build#*:}
  have=
  objects=
  mkdir -p "$name"
  for function in sin cos tan asin acos atan exp log log10 sinh cosh tanh cbrt pow atan2; do
    source=core-math/src/binary64/$function/$function.c
    if [ -f "$source" ] && ${CC:-cc} $flags -I core-math/src/generic/support -I "core-math/src/binary64/$function" -c "$source" -o "$name/$function.o" 2> "$name/$function.log"; then
      have="$have -DHAVE_$function"
      objects="$objects $name/$function.o"
    else
      echo "native $name $function not-built: $(head -n 1 "$name/$function.log" 2> /dev/null | sed 's/.*error: //' | cut -c1-120)"
    fi
  done
  # The system's own functions are called as functions, not worked out
  # by the compiler in their place.
  if ${CC:-cc} $flags -fno-builtin $have "$here/race.c" $objects -lm -o "$name/race" 2> "$name/link.log"; then
    echo "native build $name"
    "$name/race"
  else
    echo "native $name not-linked: $(head -n 3 "$name/link.log" | cut -c1-200)"
  fi
done
exit 0

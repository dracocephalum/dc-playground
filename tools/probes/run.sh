#!/usr/bin/env bash
# Runs one probe as build.sh built it, once for each run its probe.json
# lists, with that run's environment variables. What it writes goes to the
# job's log and to a file, which the comparison reads.
#
#   run.sh <probe> <the file to write> [<the library's folder>]
#
# With CONTAINER set, the program runs in the container of that name, which
# has this folder at the path it has here: a machine of another kind,
# emulated. The scripts stay on the runner; only the program runs there.
set -euo pipefail

probe=$1
result=$2
library=${3:-}
here=$(cd "$(dirname "$0")" && pwd)
settings=$here/$probe/probe.json

{
  # The processor, which a runner's name does not say: the same name is
  # given machines of several makes.
  case "$(uname -s)" in
    Linux) processor=$(lscpu | sed -n 's/^Model name:[[:space:]]*//p' | head -n 1) ;;
    Darwin) processor=$(sysctl -n machdep.cpu.brand_string) ;;
    *) processor=${PROCESSOR_IDENTIFIER:-unknown} ;;
  esac
  [ -z "${CONTAINER:-}" ] || processor="emulated: $(docker exec "$CONTAINER" uname -m), on $processor"
  echo "runner ${RUNNER_LABEL:-local}"
  echo "processor ${processor:-unknown}"
  [ -z "$library" ] || echo "library $(git -C "$library" rev-parse HEAD)"
} | tee "$result"

count=$(jq '.runs | length' "$settings")
for ((index = 0; index < count; index++)); do
  name=$(jq -r ".runs[$index].name" "$settings")
  echo "run $name" | tee -a "$result"
  (
    given=()
    while IFS='=' read -r variable value; do
      [ -z "$variable" ] || { export "$variable=$value"; given+=(-e "$variable=$value"); }
    done < <(jq -r ".runs[$index].environment // {} | to_entries[] | \"\(.key)=\(.value)\"" "$settings" | tr -d '\r')
    program=$here/$probe/bin/probe/$(jq -r '.assembly' "$settings").dll
    if [ -n "${CONTAINER:-}" ]; then
      # As the runner's own user and not the container's root; and told
      # that it is emulated, for a probe that takes less there.
      docker exec -u "$(id -u):$(id -g)" -e HOME=/tmp -e PROBE_EMULATED=1 "${given[@]}" "$CONTAINER" dotnet "$program"
    else
      dotnet "$program"
    fi
  ) | tr -d '\r' | tee -a "$result"
done

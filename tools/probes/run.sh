#!/usr/bin/env bash
# Builds one probe against the library checked out beside it and runs it,
# once for each run its probe.json lists, with that run's environment
# variables. What it writes goes to the job's log and to a file, which the
# comparison reads.
#
#   run.sh <probe> <the library's folder> <the file to write>
set -euo pipefail

probe=$1
library=$2
result=$3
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
  echo "runner ${RUNNER_LABEL:-local}"
  echo "processor ${processor:-unknown}"
  echo "library $(git -C "$library" rev-parse HEAD)"
} | tee "$result"

dotnet build "$here/$probe" --configuration Release --nologo --verbosity quiet "-p:LibraryRoot=$library" --output "$here/$probe/bin/probe"

count=$(jq '.runs | length' "$settings")
for ((index = 0; index < count; index++)); do
  name=$(jq -r ".runs[$index].name" "$settings")
  echo "run $name" | tee -a "$result"
  (
    while IFS='=' read -r variable value; do
      [ -z "$variable" ] || export "$variable=$value"
    done < <(jq -r ".runs[$index].environment // {} | to_entries[] | \"\(.key)=\(.value)\"" "$settings" | tr -d '\r')
    dotnet "$here/$probe/bin/probe/$(jq -r '.assembly' "$settings").dll"
  ) | tr -d '\r' | tee -a "$result"
done

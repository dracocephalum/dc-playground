#!/usr/bin/env bash
# Runs the probe again inside a container whose C library is another, on
# a runner of Linux: the platform's image for Alpine, whose library is
# musl. Its lines are added under another first word, since they are not
# this runner's own to be held against the others', and its bits are
# written beside the runner's.
#
#   elsewhere.sh <the file to add to>
set -uo pipefail

result=$1
here=$(cd "$(dirname "$0")" && pwd)
assembly=$(jq -r '.assembly' "$here/probe.json")

[ "$(uname -s)" = "Linux" ] || exit 0
image=mcr.microsoft.com/dotnet/runtime:10.0-alpine
if timeout 240 docker pull -q "$image" > /dev/null 2>&1; then
  docker run --rm -u "$(id -u):$(id -g)" -e HOME=/tmp -e "RUNNER_LABEL=${RUNNER_LABEL:-local}-musl" \
    -v "$here/bin/probe:/probe:ro" -v "$PWD:/work" -w /work "$image" dotnet "/probe/$assembly.dll" \
    | tr -d '\r' | sed 's/^same /musl /' | tee -a "$result"
else
  echo "musl not-run" | tee -a "$result"
fi
exit 0

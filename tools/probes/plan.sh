#!/usr/bin/env bash
# Reads what a run of a probe is to be, and writes it as the outputs of the
# workflow's first job: the probe, its runners, the library it probes and
# at which commit, and how long a runner may take.
#
# The probe is the one asked for, or the one a branch named probe/<probe>
# is named for. What was asked for by hand comes first; then the probe's
# own probe.json; then the defaults here.
set -euo pipefail

# The longest a runner may take, in minutes. A probe that wants longer is
# not for this workflow as it stands: docs/rules/probes.md, Long runs.
limit=15

probe=${ASKED_PROBE:-}
if [ -z "$probe" ]; then
  case "$BRANCH" in
    probe/*) probe=${BRANCH#probe/}; probe=${probe%%/*} ;;
    *) echo "No probe was asked for, and the branch '$BRANCH' is named for none." >&2; exit 1 ;;
  esac
fi

case "$probe" in
  *[!a-z0-9-]*|'') echo "'$probe' is no name of a probe: lower-case letters, digits and hyphens." >&2; exit 1 ;;
esac

settings=tools/probes/$probe/probe.json
[ -f "$settings" ] || { echo "There is no probe '$probe': $settings is not there." >&2; exit 1; }

runners=${ASKED_RUNNERS:-}
[ -n "$runners" ] || runners=$(jq -c '.runners // ["ubuntu-24.04", "ubuntu-24.04-arm", "windows-2025", "windows-11-arm"]' "$settings")
echo "$runners" | jq -e 'type == "array" and length > 0 and all(.[]; type == "string")' > /dev/null \
  || { echo "The runners are to be a JSON list of names, and are: $runners" >&2; exit 1; }

# The runners a run takes only where it is asked to: those whose queue a
# run would wait out, and be read no sooner than the queue allows, since
# the lines of every runner are given when the last has ended.
if [ "${ASKED_OPTIONAL:-}" = "true" ]; then
  optional=$(jq -c '.["optional-runners"] // ["macos-15"]' "$settings")
  echo "$optional" | jq -e 'type == "array" and all(.[]; type == "string")' > /dev/null \
    || { echo "The optional runners are to be a JSON list of names, and are: $optional" >&2; exit 1; }
  runners=$(jq -c -n --argjson asked "$runners" --argjson optional "$optional" '$asked + ($optional - $asked)')
fi

# A probe has a library checked out beside it, or reads packages, or both.
library=$(jq -r '.library // empty' "$settings")
packages=$(jq -r '.packages.owner // empty' "$settings")
[ -n "$library$packages" ] || { echo "$settings names no library and no registry of packages: there is nothing to probe." >&2; exit 1; }
ref=${ASKED_REF:-}
[ -n "$ref" ] || ref=$(jq -r '.["library-ref"] // "main"' "$settings")

timeout=$(jq -r '.["timeout-minutes"] // 10' "$settings")
case "$timeout" in
  *[!0-9]*|'') echo "The timeout is to be a whole number of minutes, and is: $timeout" >&2; exit 1 ;;
esac
[ "$timeout" -le "$limit" ] || { echo "The probe asks for $timeout minutes, and a runner may take $limit." >&2; exit 1; }

echo "probe=$probe"
echo "runners=$(echo "$runners" | jq -c .)"
echo "library=$library"
echo "packages=$packages"

# The machines no runner is, each emulated on one: none unless the probe
# lists them.
emulated=$(jq -c '.emulated // []' "$settings")
echo "$emulated" | jq -e 'all(.[]; . == "s390x")' > /dev/null \
  || { echo "The emulated machines are to be of: s390x. They are: $emulated" >&2; exit 1; }
echo "emulated=$emulated"
echo "library-ref=$ref"
echo "timeout=$timeout"

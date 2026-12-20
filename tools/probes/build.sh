#!/usr/bin/env bash
# Builds one probe: against the library checked out beside it, where it has
# one, and with packages read from a registry, where its probe.json names
# one. Apart from run.sh, so that the step that builds is the only one
# given the token that reads packages.
#
#   build.sh <probe> [<the library's folder>]
set -euo pipefail

probe=$1
library=${2:-}
here=$(cd "$(dirname "$0")" && pwd)
root=$(cd "$here/../.." && pwd)
settings=$here/$probe/probe.json
arguments=()
[ -z "$library" ] || arguments+=("-p:LibraryRoot=$library")

owner=$(jq -r '.packages.owner // empty' "$settings")
if [ -n "$owner" ]; then
  pattern=$(jq -r '.packages.pattern // empty' "$settings")
  [ -n "$pattern" ] || { echo "$settings names a registry's owner and no pattern of the packages that come from it." >&2; exit 1; }

  # Said without the token, which is never written: only whether it is there.
  [ -n "${GITHUB_PACKAGES_TOKEN:-}" ] || { echo "The token that reads packages was not given to this step: the secret PACKAGES_READ_TOKEN is not set, or the workflow did not pass it." >&2; exit 1; }

  # The repository's nuget.config with the registry added: made from it,
  # so that the two cannot come to differ, and holding the variable's name
  # and never the token. agentics/rules/delivery/github.md, Reading a
  # package.
  config=$here/$probe/bin/nuget.local.config
  mkdir -p "$(dirname "$config")"
  sed -e 's|</packageSources>|  <add key="github" value="https://nuget.pkg.github.com/'"$owner"'/index.json" />\n  </packageSources>|' \
      -e 's|</packageSourceMapping>|  <packageSource key="github">\n      <package pattern="'"$pattern"'" />\n    </packageSource>\n  </packageSourceMapping>\n  <packageSourceCredentials>\n    <github>\n      <add key="Username" value="token" />\n      <add key="ClearTextPassword" value="%GITHUB_PACKAGES_TOKEN%" />\n    </github>\n  </packageSourceCredentials>|' \
      "$root/nuget.config" > "$config"
  grep -q 'key="github"' "$config" && grep -q '<packageSourceCredentials>' "$config" \
    || { echo "nuget.config has changed shape; the registry was not added whole." >&2; exit 1; }
  arguments+=("-p:RestoreConfigFile=$config")
fi

dotnet build "$here/$probe" --configuration Release --nologo --verbosity quiet "${arguments[@]}" --output "$here/$probe/bin/probe"

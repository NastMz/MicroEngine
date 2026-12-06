#!/usr/bin/env bash
# Makes one runtime of every library that has it and runs the named validation gates on it (natives/README.md,
# "Validation"). platforms.yml runs it where the runtime runs: the Android emulator, the iOS simulator, macOS.
#
# Usage: natives/verify-runtime.sh <rid> <gates>
#   The driver is $NATIVES_DRIVER (default $RUNNER_TEMP/natives/natives.dll); results are appended to
#   $GITHUB_STEP_SUMMARY when it is set. Exit code 1 if a gate failed on any library.
set -euo pipefail
rid=${1:?runtime identifier}; gates=${2:?gates, comma-separated}
driver=${NATIVES_DRIVER:-${RUNNER_TEMP:?}/natives/natives.dll}
summary=${GITHUB_STEP_SUMMARY:-/dev/null}
natives() { dotnet "$driver" "$@"; }

libraries=$(natives list --json | jq -r --arg rid "$rid" '[.[] | select(.rid == $rid) | .library] | unique | .[]')
[ -n "$libraries" ] || { echo "no library has the runtime $rid"; exit 0; }
status=0
{ echo "### Native runtimes $rid"; echo; echo '```'; } >> "$summary"
for library in $libraries; do
  natives build "$library" "$rid"
  natives verify "$library" "$rid" --gates "$gates" | tee -a "$summary" || status=1
done
echo '```' >> "$summary"
exit $status

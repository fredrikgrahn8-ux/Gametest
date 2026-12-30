#!/usr/bin/env bash
# Runs Stryker over the logic project and copies its reports: tools/mutation.sh <out-dir>
# Restores the pinned tool (.config/dotnet-tools.json), runs dotnet-stryker in tests/Gametest.Logic.Tests with its
# stryker-config.json, and copies mutation-report.html and mutation-report.json into <out-dir>.
# Exit 0 when the reports are copied, 2 for a usage error, 3 with "stryker did not run: <why>" when the tool, the
# build or the run fails. Read the result with tools/mutation-summary.sh <out-dir>/mutation-report.json.
set -uo pipefail

if [[ $# -ne 1 ]]; then
    echo "usage: tools/mutation.sh <out-dir>" >&2
    exit 2
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$1" || { echo "stryker did not run: cannot create $1"; exit 3; }
out="$(cd "$1" && pwd)"
cd "$root" || exit 3

if ! dotnet tool restore >"$out/tool-restore.log" 2>&1; then
    echo "stryker did not run: dotnet tool restore failed, see $out/tool-restore.log"
    exit 3
fi

work="$root/tests/Gametest.Logic.Tests"
run_out="$out/stryker-output"
rm -rf "$run_out"
cd "$work" || exit 3
if ! dotnet tool run dotnet-stryker --config-file stryker-config.json --output "$run_out" >"$out/stryker.log" 2>&1; then
    echo "stryker did not run: dotnet-stryker failed, see $out/stryker.log"
    exit 3
fi

report="$(find "$run_out" -name mutation-report.json -print -quit)"
html="$(find "$run_out" -name mutation-report.html -print -quit)"
if [[ -z "$report" || -z "$html" ]]; then
    echo "stryker did not run: no report was written, see $out/stryker.log"
    exit 3
fi
cp "$report" "$out/mutation-report.json" && cp "$html" "$out/mutation-report.html" \
    || { echo "stryker did not run: cannot copy the reports"; exit 3; }
echo "mutation reports in $out"


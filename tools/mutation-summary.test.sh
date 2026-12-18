#!/usr/bin/env bash
# Tests tools/mutation-summary.sh against small hand-written reports in the shape Stryker writes. Never runs Stryker.
# tools/mutation-summary.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="$(cd "$here/.." && pwd)"
script="$here/mutation-summary.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

total=0
passed=0
check() { # name, status of the condition (0 = ok)
    total=$((total + 1))
    if [[ "$2" -eq 0 ]]; then
        passed=$((passed + 1))
        echo "ok   $1"
    else
        echo "FAIL $1"
    fi
}

# file <path> <killed> <timeout> <survived> <nocoverage> <ignored>: one entry of "files", mutants with only a status.
file() {
    local path="$1" i status n out="" sep=""
    shift
    for status in Killed Timeout Survived NoCoverage Ignored; do
        n="$1"
        shift
        for ((i = 0; i < n; i++)); do
            out+="$sep{\"id\":\"$status$i\",\"status\":\"$status\"}"
            sep=","
        done
    done
    printf '"%s":{"language":"cs","mutants":[%s]}' "$path" "$out"
}
report() { printf '{"schemaVersion":"1","thresholds":{"high":80,"low":60},"files":{%s}}' "$1" >"$2"; }

# All green: an absolute path inside the repository, a relative one, a file of 0 counted, ignored mutants not counted.
report "$(file "$root/src/B.cs" 8 1 1 0 0),$(file "src/A.cs" 5 0 0 0 3),$(file "src/C.cs" 0 0 0 0 2)" "$work/green.json"
out="$("$script" "$work/green.json")"; status=$?
check "all green: exit 0" $((status))
[[ "$out" == *"green src/A.cs 5 of 5 (100 %)"* ]]; check "all green: 100 % file, ignored not counted" $?
[[ "$out" == *"green src/B.cs 9 of 10 (90 %)"* ]]; check "all green: absolute path made repo-relative" $?
[[ "$out" == *"green src/C.cs 0 of 0 (no mutants)"* ]]; check "all green: no mutants reads green" $?
[[ "$(sed -n 1p <<<"$out")" == "green src/A.cs"* ]]; check "all green: sorted by path" $?
[[ "$(tail -n 1 <<<"$out")" == "files: 3 green, 0 yellow, 0 red" ]]; check "all green: last line" $?

# One file at 59 % among files at 100 %.
report "$(file src/A.cs 10 0 0 0 0),$(file src/B.cs 59 0 20 21 0),$(file src/C.cs 0 4 0 0 0)" "$work/red.json"
out="$("$script" "$work/red.json")"; status=$?
check "red: exit 1" $((status == 1 ? 0 : 1))
[[ "$out" == *"red src/B.cs 59 of 100 (59 %)"* ]]; check "red: 59 % is red, survived and nocoverage count" $?
[[ "$out" == *"green src/C.cs 4 of 4 (100 %)"* ]]; check "red: timeout counts as caught" $?
[[ "$(tail -n 1 <<<"$out")" == "files: 2 green, 0 yellow, 1 red" ]]; check "red: last line" $?

# Exactly 60 % is yellow and exactly 80 % is green.
report "$(file src/A.cs 60 0 40 0 0),$(file src/B.cs 0 80 0 20 0)" "$work/edge.json"
out="$("$script" "$work/edge.json")"; status=$?
check "edges: exit 0" $((status))
[[ "$out" == *"yellow src/A.cs 60 of 100 (60 %)"* ]]; check "edges: exactly 60 % is yellow" $?
[[ "$out" == *"green src/B.cs 80 of 100 (80 %)"* ]]; check "edges: exactly 80 % is green" $?
[[ "$(tail -n 1 <<<"$out")" == "files: 1 green, 1 yellow, 0 red" ]]; check "edges: last line" $?

# A missing report and an unreadable one.
out="$("$script" "$work/none.json")"; status=$?
check "missing report: exit 3" $((status == 3 ? 0 : 1))
[[ "$out" == *"missing or unreadable"* ]]; check "missing report: says so" $?
echo "not json" >"$work/bad.json"
"$script" "$work/bad.json" >/dev/null; status=$?
check "unreadable report: exit 3" $((status == 3 ? 0 : 1))

# A report with an empty "files" object is no report.
report "" "$work/empty.json"
out="$("$script" "$work/empty.json")"; status=$?
check "empty files: exit 3" $((status == 3 ? 0 : 1))
[[ "$out" == "no files in the report" ]]; check "empty files: says so" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

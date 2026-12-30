#!/usr/bin/env bash
# Runs the tests of the scripts: every *.test.sh in a folder, this one's by default.
# tools/shell-tests.sh [folder]
#
# Prints one line a test: "ok", "RED" with why (and under it what the test said), or "left out" with why. The last line
# counts them. A test is named in no list to be run: a new one runs by being there. One that starts anything real (a
# cluster, Godot, the network) is left out by a line in the folder's shell-tests-left-out.txt: its name, a tab, and why.
# The runner's own test is not run by it, for a broken runner would judge itself: tools/shell-tests.test.sh.
#
# Exits 1 when a test is red, when none ran, or when the list has a line that names no test there, gives no reason or
# cannot be read. It is a judge, so a test that proves nothing is red whatever it exits with: one ended by the limit,
# one that says nothing, and one that skips itself ("skipped: ..."), for what it needs is missing here.
#
# Each test has 120 s; SHELL_TESTS_LIMIT gives it fewer, never more (else exit 2). It reads nothing from the caller, and
# can be stopped by SIGINT even where the caller cannot (a job in the background).
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
folder="${1:-$here}"
left_out="shell-tests-left-out.txt"
limit="${SHELL_TESTS_LIMIT:-120}"
if ! [[ "$limit" =~ ^[1-9][0-9]{0,2}$ && "$limit" -le 120 ]]; then
    echo "shell tests: SHELL_TESTS_LIMIT is a whole number of seconds from 1 to 120, not '$limit'" >&2
    exit 2
fi
said="$(mktemp)" || exit 2
trap 'rm -f "$said"' EXIT

faults=0
fault() { echo "RED  $left_out$1"; faults=$((faults + 1)); }

declare -A why=(["shell-tests.test.sh"]="the runner's own test is run by itself")
number=0
if [[ -f "$folder/$left_out" && -r "$folder/$left_out" ]]; then
    while IFS= read -r line || [[ -n "$line" ]]; do
        number=$((number + 1))
        name="${line%%$'\t'*}"
        reason="${line#*$'\t'}"
        if [[ "$line" != *$'\t'* || ! "$reason" =~ [[:alnum:]] ]]; then
            fault ", line $number: not a name, a tab and a reason: '$line'"
        elif [[ "$name" == */* || "$name" != *.test.sh || ! -f "$folder/$name" ]]; then
            fault ", line $number: there is no test '$name'"
        elif [[ -n "${why[$name]:-}" ]]; then
            fault ", line $number: '$name' is left out already"
        else
            why[$name]="$reason"
        fi
    done <"$folder/$left_out"
elif [[ -e "$folder/$left_out" || -L "$folder/$left_out" ]]; then
    fault ": it cannot be read"
fi

ran=0
red=0
left=0
shopt -s nullglob
for test in "$folder"/*.test.sh; do
    name="${test##*/}"
    if [[ -n "${why[$name]:-}" ]]; then
        echo "left out: $name: ${why[$name]}"
        left=$((left + 1))
        continue
    fi
    ran=$((ran + 1))
    began=$SECONDS
    timeout --kill-after=5 "$limit" env --default-signal=INT bash "$test" </dev/null >"$said" 2>&1
    status=$?
    took=$((SECONDS - began))
    fell=""
    if [[ "$status" -eq 124 || ("$status" -eq 137 && "$took" -ge "$limit") ]]; then
        fell="ended by the limit of $limit s"
    elif [[ "$status" -ne 0 ]]; then
        fell="exit $status"
    elif [[ ! -s "$said" ]]; then
        fell="it said nothing"
    elif grep -q '^skipped:' "$said"; then
        fell="it did not run: $(grep -m 1 '^skipped:' "$said")"
    fi
    if [[ -z "$fell" ]]; then
        echo "ok   $name ($took s)"
    else
        echo "RED  $name ($took s): $fell"
        sed 's/^/    /' "$said"
        red=$((red + 1))
    fi
done

tally="shell tests: $ran ran, $red red, $left left out"
[[ "$faults" -eq 0 ]] || tally="$tally; the list has $faults fault$([[ "$faults" -eq 1 ]] || echo s)"
[[ "$ran" -gt 0 ]] || tally="$tally; none ran, and that is red"
echo "$tally"
[[ "$red" -eq 0 && "$faults" -eq 0 && "$ran" -gt 0 ]]

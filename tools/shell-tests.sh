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
# one that says nothing or only blank lines, one whose last line counts none ("0 of 0 passed", "0/0 passed",
# "ok 0 of 0", "trial: 0 of 0", as the tests here end), and one that skips itself ("skipped: ..."), for what it needs
# is missing here.
#
# What a test leaves running is ended after it, and its line says so; it is not red for that. What has made a session or
# a process group of its own is not found and goes on, but cannot write into what the next test says.
#
# Stopped by SIGINT, SIGTERM or SIGHUP it ends the test at work and exits 130, 143 or 129.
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
work="$(mktemp -d)" || exit 2
trap 'rm -rf "$work"' EXIT

# Ends what is left in a test's process group, by force after 2 s. Fails when nothing was left.
end_group() {
    kill -0 -- "-$1" 2>/dev/null || return 1
    kill -TERM -- "-$1" 2>/dev/null
    for _ in {1..20}; do
        kill -0 -- "-$1" 2>/dev/null || return 0
        sleep 0.1
    done
    kill -KILL -- "-$1" 2>/dev/null
    return 0
}
group="" # the test at work: timeout leads a process group of its own
stopped() { # signal, exit code
    trap '' INT TERM HUP
    [[ -z "$group" ]] || end_group "$group"
    echo "shell tests: stopped by SIG$1, so nothing is known"
    exit "$2"
}
trap 'stopped INT 130' INT
trap 'stopped TERM 143' TERM
trap 'stopped HUP 129' HUP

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
shopt -s nullglob dotglob # a hidden test is a test
for test in "$folder"/*.test.sh; do
    name="${test##*/}"
    if [[ -n "${why[$name]:-}" ]]; then
        echo "left out: $name: ${why[$name]}"
        left=$((left + 1))
        continue
    fi
    ran=$((ran + 1))
    began=$SECONDS
    said="$work/$ran" # a file of its own: what an earlier test left running may still write into that one's
    timeout --kill-after=5 "$limit" env --default-signal=INT bash "$test" </dev/null >"$said" 2>&1 &
    group=$!
    wait "$group"
    status=$?
    took=$((SECONDS - began))
    after=""
    ! end_group "$group" || after="; it left something running, which was ended"
    group=""
    fell=""
    if [[ "$status" -eq 124 || ("$status" -eq 137 && "$took" -ge "$limit") ]]; then
        fell="ended by the limit of $limit s"
    elif [[ "$status" -ne 0 ]]; then
        fell="exit $status"
    elif ! grep -q '[^[:space:]]' "$said"; then
        fell="it said nothing"
    elif grep -q '^skipped:' "$said"; then
        fell="it did not run: $(grep -m 1 '^skipped:' "$said")"
    elif grep '[^[:space:]]' "$said" | tail -n 1 | grep -qE '^((ok|trial:) )?0( of |/)0( passed)?$'; then
        fell="it ran nothing"
    fi
    if [[ -z "$fell" ]]; then
        echo "ok   $name ($took s)$after"
    else
        echo "RED  $name ($took s): $fell$after"
        sed 's/^/    /' "$said"
        red=$((red + 1))
    fi
done

tally="shell tests: $ran ran, $red red, $left left out"
[[ "$faults" -eq 0 ]] || tally="$tally; the list has $faults fault$([[ "$faults" -eq 1 ]] || echo s)"
[[ "$ran" -gt 0 ]] || tally="$tally; none ran, and that is red"
echo "$tally"
[[ "$red" -eq 0 && "$faults" -eq 0 && "$ran" -gt 0 ]]
# Trial of the lock, 30 December 2026: never merged.

#!/usr/bin/env bash
# Tests tools/shell-tests.sh on folders of small made-up tests. Needs bash and coreutils.
# tools/shell-tests.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
tool="$here/shell-tests.sh"
work="$(mktemp -d)"
trap 'chmod -R u+rwX "$work"; rm -rf "$work"' EXIT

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

fresh() { # a folder with one good test and an empty list, for each case
    folder="$work/tests"
    rm -rf "$folder"
    mkdir "$folder"
    made good 'echo "1 of 1 passed"'
    : >"$folder/shell-tests-left-out.txt"
}
made() { printf '#!/usr/bin/env bash\n%s\n' "$2" >"$folder/$1.test.sh"; }
list() { printf "$@" >"$folder/shell-tests-left-out.txt"; }
run() { # runs the tool on the folder; sets status and last
    "$tool" "$folder" >"$work/out" 2>&1
    status=$?
    last="$(tail -n 1 "$work/out")"
}
says() { grep -qE -- "$1" "$work/out"; }

fresh
run
check "one good test exits 0" $((status == 0 ? 0 : 1))
check "a good test has its line" $(says '^ok   good\.test\.sh'; echo $?)
check "the last line counts it" $([[ "$last" == "shell tests: 1 ran, 0 red, 0 left out" ]]; echo $?)

made bad 'echo "FAIL the thing"; exit 3'
made later 'echo fine'
echo 'exit 1' >"$folder/other.sh"
run
check "one red test exits 1" $((status == 1 ? 0 : 1))
check "a red test has its line, and its exit code" $(says '^RED  bad\.test\.sh.*exit 3'; echo $?)
check "what a red test said is shown" $(says '^ +FAIL the thing$'; echo $?)
check "what a good test said is not shown" $(! says '1 of 1 passed'; echo $?)
check "the ones after a red one still run, and no other script does" \
    $([[ "$last" == "shell tests: 3 ran, 1 red, 0 left out" ]] && says '^ok   later\.test\.sh'; echo $?)

# Left out.
fresh
made real 'echo started >"$(dirname "$0")/started"; exit 1'
list 'real.test.sh\tit starts a cluster\n'
run
check "a test that is left out does not run and is not red" $([[ "$status" -eq 0 && ! -e "$folder/started" ]]; echo $?)
check "why it is left out is said" $(says '^left out: real\.test\.sh: it starts a cluster'; echo $?)
check "it is counted as left out" $([[ "$last" == "shell tests: 1 ran, 0 red, 1 left out" ]]; echo $?)
list 'real.test.sh\tit starts a cluster'
run
check "the list's last line may lack its line break" $([[ "$last" == "shell tests: 1 ran, 0 red, 1 left out" ]]; echo $?)
list 'real.test.sh\tit starts a cluster\ngood.test.sh\tit starts Godot\n'
run
check "with all left out none ran, and that is red" \
    $([[ "$status" -eq 1 && "$last" == "shell tests: 0 ran, 0 red, 2 left out"*"none ran"* ]]; echo $?)

made shell-tests 'exit 1'
list 'real.test.sh\tit starts a cluster\n'
run
check "the runner's own test is not run, and that is said and counted" \
    $([[ "$status" -eq 0 && "$last" == "shell tests: 1 ran, 0 red, 2 left out" ]] && says '^left out: shell-tests\.test\.sh: '; echo $?)

# The list: what it says wrongly, or what cannot be read in it, is red, though every test is good.
wrong() { # name of the case, then the list for printf
    local name="$1"
    shift
    fresh
    list "$@"
    run
    check "$name is red and is said" $([[ "$status" -eq 1 && "$last" == *"the list has 1 fault"* ]] && says '^RED  shell-tests-left-out\.txt, line [12]: '; echo $?)
}
wrong "a name that is no file" 'gone.test.sh\tit starts a cluster\n'
wrong "a name with no tab and no reason" 'good.test.sh\n'
wrong "a tab and then nothing" 'good.test.sh\t\n'
wrong "a reason of blanks alone" 'good.test.sh\t  \r\n'
wrong "a reason after spaces, not a tab" 'good.test.sh  it starts a cluster\n'
wrong "an empty line" 'good.test.sh\tit starts a cluster\n\n'
wrong "a name twice" 'good.test.sh\tit starts a cluster\ngood.test.sh\tit starts Godot\n'
wrong "a path and not a name" '../tests/good.test.sh\tit starts a cluster\n'
wrong "a script that is no test" 'shell-tests-left-out.txt\tit is no test\n'
fresh
list 'good.test.sh\n'
run
check "a test on a line that cannot be read is run all the same" $(says '^ok   good\.test\.sh'; echo $?)

fresh
rm "$folder/shell-tests-left-out.txt"
run
check "with no list none is left out" $([[ "$status" -eq 0 && "$last" == "shell tests: 1 ran, 0 red, 0 left out" ]]; echo $?)
mkdir "$folder/shell-tests-left-out.txt"
run
check "a list that is a folder is red" $([[ "$status" -eq 1 ]] && says '^RED  shell-tests-left-out\.txt: it cannot be read'; echo $?)

# Nothing read.
fresh
rm "$folder/good.test.sh"
run
check "a folder with no test is red" $([[ "$status" -eq 1 && "$last" == "shell tests: 0 ran, 0 red, 0 left out"*"none ran"* ]]; echo $?)
folder="$work/nowhere"
run
check "a folder that is not there is red" $([[ "$status" -eq 1 && "$last" == *"none ran"* ]]; echo $?)
fresh
: >"$folder/empty.test.sh"
run
check "a test that says nothing is red, whatever it exits with" $([[ "$status" -eq 1 ]] && says '^RED  empty\.test\.sh.*said nothing'; echo $?)
fresh
made skips 'echo "skipped: no pwsh"; exit 0'
run
check "a test that skips itself is red" $([[ "$status" -eq 1 ]] && says '^RED  skips\.test\.sh.*skipped: no pwsh'; echo $?)

# The limit.
fresh
made hangs 'echo begun; sleep 30'
made polite 'trap "echo all well; exit 0" TERM; sleep 30 & wait'
made stubborn 'trap "" TERM; echo begun; for _ in $(seq 10); do sleep 1; done; : >"$(dirname "$0")/finished"'
export SHELL_TESTS_LIMIT=1
run
check "tests ended by the limit are red" $([[ "$status" -eq 1 && "$last" == "shell tests: 4 ran, 3 red, 0 left out" ]]; echo $?)
check "that the limit ended it is said" $(says '^RED  hangs\.test\.sh.*ended by the limit of 1 s'; echo $?)
check "one that exits 0 when it is asked to end is red too" $(says '^RED  polite\.test\.sh.*ended by the limit of 1 s'; echo $?)
check "one that will not end is ended" $([[ ! -e "$folder/finished" ]] && says '^RED  stubborn\.test\.sh.*ended by the limit of 1 s'; echo $?)
fresh
for SHELL_TESTS_LIMIT in 0 121 1000 2m ''; do
    run
    if [[ -z "$SHELL_TESTS_LIMIT" ]]; then
        check "an empty limit is the usual one" $((status == 0 ? 0 : 1))
    else
        check "a limit of '$SHELL_TESTS_LIMIT' is refused and nothing runs" $([[ "$status" -eq 2 ]] && ! says '^ok'; echo $?)
    fi
done
unset SHELL_TESTS_LIMIT

# What says nothing in other ways: blank lines, and a count of none, as this repository's tests write their last line.
fresh
made blank 'printf "\n  \n\t\n"'
run
check "a test that says only blank lines is red" $([[ "$status" -eq 1 ]] && says '^RED  blank\.test\.sh.*said nothing'; echo $?)
for none in '0 of 0 passed' '0/0 passed' 'ok 0 of 0' 'trial: 0 of 0'; do
    fresh
    made none "echo begun; echo '$none'; echo"
    run
    check "a test that ends with '$none' is red" $([[ "$status" -eq 1 ]] && says '^RED  none\.test\.sh.*it ran nothing'; echo $?)
done
fresh
made ten 'echo "0 of 0 passed in the part before"; echo "10 of 10 passed"'
run
check "ten of ten is not none of none" $((status == 0 ? 0 : 1))

# A hidden test is a test.
fresh
made .hidden 'echo "FAIL it"; exit 1'
run
check "a hidden test is run" $([[ "$status" -eq 1 && "$last" == "shell tests: 2 ran, 1 red, 0 left out" ]] && says '^RED  \.hidden\.test\.sh'; echo $?)

# What a test leaves running.
fresh
made a '(sleep 1; echo late; : >"$(dirname "$0")/lived") & echo fine'
made b 'sleep 2'
run
check "what a test leaves running is ended, and that is said" \
    $([[ ! -e "$folder/lived" ]] && says '^ok   a\.test\.sh.*left something running'; echo $?)
check "a test that leaves nothing running is not said to" $(! says '^(ok|RED) +(b|good)\.test\.sh.*left something'; echo $?)
fresh
made a 'setsid bash -c "sleep 1; echo late; : >\"$(dirname "$0")/lived\"" & sleep 0.5; echo fine'
made b 'sleep 2'
run
check "what one left in a session of its own does not speak for the next test" \
    $([[ -e "$folder/lived" && "$status" -eq 1 ]] && says '^RED  b\.test\.sh.*said nothing' && ! says late; echo $?)

# Stopped from outside: at once, never green, and nothing left at work.
for signal in INT:130 TERM:143; do
    fresh
    made a 'here="$(dirname "$0")"; echo begun; : >"$here/begun"; sleep 4; : >"$here/lived"'
    env --default-signal=INT "$tool" "$folder" >"$work/out" 2>&1 &
    runner=$!
    for _ in $(seq 100); do [[ -e "$folder/begun" ]] && break; sleep 0.1; done
    began=$SECONDS
    kill -s "${signal%:*}" "$runner"
    wait "$runner"
    status=$?
    check "stopped by SIG${signal%:*} it ends at once with ${signal#*:}" $((status == ${signal#*:} && SECONDS - began < 3 ? 0 : 1))
    check "stopped by SIG${signal%:*} it says so, and runs no more tests" $(says "^shell tests: stopped by SIG${signal%:*}" && ! says '^ok'; echo $?)
    sleep 4
    check "stopped by SIG${signal%:*} it ends the test at work" $([[ -e "$folder/begun" && ! -e "$folder/lived" ]]; echo $?)
done

# The usual limit, seen by a stub timeout that says how long it was given.
fresh
mkdir -p "$work/bin"
printf '#!/usr/bin/env bash\necho "$*" >>"%s/limits"\nexec %s "$@"\n' "$work" "$(command -v timeout)" >"$work/bin/timeout"
chmod +x "$work/bin/timeout"
PATH="$work/bin:$PATH" run
check "a test has 120 s when nobody says otherwise" $(grep -qE '^(--[^ ]+ )*120 ' "$work/limits"; echo $?)

# What the tests are given.
fresh
made interrupted 'trap "echo stopped; exit 0" INT; kill -INT $$; echo "went on"; exit 1'
made reads 'read -r line && exit 1; echo "nothing to read"'
(trap '' INT; echo typed | "$tool" "$folder" >"$work/out" 2>&1)
check "a test can be interrupted even where the runner cannot, and reads nothing" $?

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

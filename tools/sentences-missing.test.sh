#!/usr/bin/env bash
# Tests tools/sentences-missing.sh with a made-up steps file and a made-up sentences folder. Needs bash and coreutils.
# tools/sentences-missing.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
tool="$here/sentences-missing.sh"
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

mkdir -p "$work/sentences"
touch "$work/sentences/border.feature" "$work/sentences/dusk.feature" "$work/sentences/load.feature"

cat >"$work/steps.md" <<'EOF'
| # | Step | The owner plays | Concept | Where it stands |
|---|---|---|---|---|
| 0.5 | The border | a player walks across | 4 | done: played 17 December 2026, #25, sentences/border.feature |
| 0.6 | The bot | the bots' figures | 7.1 | done: played 17 December 2026, #26 |
| 0.7 | Load | the bots' figures | 4 | done: played 19 December 2026, #54, sentences/load.feature, sentences/sending.feature |
| A8 | Dusk | dusk falls | 4 | played, sentence not on main: played 19 December 2026, #65, sentences/dusk.feature |
| B7 | Weather | fog | 3.1 | played, sentence not on main: played 20 December 2026, #72, sentences/weather.feature |
| B8 | Traces | a track | 3.1 | played, sentence not on main: played 20 December 2026, #73 |
| B9 | Marker | something works | 16.4 | built, not yet played: #74 |
| C1 | Ledger | the weekly line | 16.2 | — |
EOF

run() { # steps file; sets status
    "$tool" "$1" "$work/sentences" >"$work/out" 2>"$work/err"
    status=$?
}

run "$work/steps.md"
check "something to change exits 1" $((status == 1 ? 0 : 1))
check "five steps are listed" $(( $(wc -l <"$work/out") == 5 ? 0 : 1 ))
check "a done step with its file in place is not listed" $(grep -q '^0\.5' "$work/out"; [[ $? -ne 0 ]]; echo $?)
check "a done step naming no file is listed" $(grep -qE '^0\.6	done, but names no' "$work/out"; echo $?)
check "a done step whose second file is missing is listed for that file" $(grep -qE '^0\.7	done, but sentences/sending\.feature is not' "$work/out"; echo $?)
check "a waiting step whose file is now in place is told to become done" $(grep -qE '^A8	.*make it "done"' "$work/out"; echo $?)
check "a waiting step whose file is still missing names it" $(grep -qE '^B7	played; the owner puts sentences/weather\.feature on main' "$work/out"; echo $?)
check "a waiting step naming no file is listed" $(grep -qE '^B8	waits for a sentence file, but names none' "$work/out"; echo $?)
check "a step not yet played is not listed" $(grep -qE '^(B9|C1)' "$work/out"; [[ $? -ne 0 ]]; echo $?)
check "the count is said on stderr" $(grep -qF 'sentences: 5 steps need a change' "$work/err"; echo $?)

cat >"$work/good.md" <<'EOF'
| 0.5 | The border | a player walks across | 4 | done: played 17 December 2026, #25, sentences/border.feature |
| A8 | Dusk | dusk falls | 4 | done: played 19 December 2026, #65, sentences/dusk.feature |
| B9 | Marker | something works | 16.4 | built, not yet played: #74 |
EOF
run "$work/good.md"
check "nothing to change exits 0 and prints nothing" $([[ "$status" -eq 0 && ! -s "$work/out" ]]; echo $?)
check "nothing to change says so on stderr" $(grep -qF 'sentences: every played step has its file' "$work/err"; echo $?)

# Red (exit 1) is only for a step that is done and whose file is missing or not named; CI asks for that.
one() { # step's row; runs the tool on that row alone and keeps the last line of stderr in $last
    printf '%s\n' "$1" >"$work/one.md"
    run "$work/one.md"
    last="$(tail -n 1 "$work/err")"
}
says() { # lines that need a change, how many of them are red
    [[ "$last" == "sentences: "* && "$last" == *": $1 steps need a change"*", $2 of them red (done without its file)" ]]
    echo $?
}

one '| A1 | Sending | a crate | 4 | done: played 19 December 2026, #54, sentences/sending.feature |'
check "done without its file is red" $((status == 1 ? 0 : 1))
check "done without its file is counted as red" $(says 1 1)

one '| A2 | Bot | figures | 7.1 | done: played 17 December 2026, #26 |'
check "done that names no file is red" $((status == 1 ? 0 : 1))
check "done that names no file is counted as red" $(says 1 1)

one '| A8 | Dusk | dusk falls | 4 | played, sentence not on main: played 19 December 2026, #65, sentences/dusk.feature |'
check "a played step whose file has come is said, but not red" \
    $([[ "$status" -eq 0 ]] && grep -qE '^A8	.*make it "done"' "$work/out"; echo $?)
check "a played step whose file has come is counted as not red" $(says 1 0)

one '| B7 | Weather | fog | 3.1 | played, sentence not on main: played 20 December 2026, #72, sentences/weather.feature |'
check "a played step that waits is said, but not red" \
    $([[ "$status" -eq 0 ]] && grep -qE '^B7	played; the owner puts sentences/weather\.feature' "$work/out"; echo $?)
check "a played step that waits is counted as not red" $(says 1 0)

one '| B8 | Traces | a track | 3.1 | played, sentence not on main: played 20 December 2026, #73 |'
check "a played step that waits and names no file is said, but not red" \
    $([[ "$status" -eq 0 ]] && grep -qE '^B8	waits for a sentence file, but names none' "$work/out"; echo $?)

run "$work/steps.md"
last="$(tail -n 1 "$work/err")"
check "the last line counts the red ones among all" $(says 5 2)
run "$work/good.md"
last="$(tail -n 1 "$work/err")"
check "the last line says both numbers when there is nothing" $(says 0 0)

last="sentences: 11 steps need a change in one.md or a file in sentences/, 1 of them red (done without its file)"
check "a total of 1 does not match 11" $(( $(says 1 1) == 1 ? 0 : 1 ))

# It is a judge: what it cannot read, it may not pass over.
for id in R1 Z12 '**A1**'; do
    one "| $id | Sending | a crate | 4 | done: played 19 December 2026, #54 |"
    check "a done row with the id $id is red" $((status == 1 ? 0 : 1))
done
for word in 'Done:' '**done**:' '**Done:**'; do
    one "| A1 | Sending | a crate | 4 | $word played 19 December 2026, #54 |"
    check "a status that begins $word is done" $((status == 1 ? 0 : 1))
done

# Every row here is well formed but the one under test; A2 is there so that rows are read either way.
table() { # the row under test
    printf '%s\n' '| # | Step | The owner plays | Concept | Where it stands |' '|---|---|---|---|---|' \
        '| A2 | Ledger | the weekly line | 16.2 | — |' "$1" >"$work/one.md"
    run "$work/one.md"
}
table '| A1 | Sending | a crate | 4 | done: played 19 December 2026, #54'
check "a row with no closing pipe is red and named" \
    $([[ "$status" -eq 1 ]] && grep -q '^A1	cannot be read' "$work/out"; echo $?)
table '| A1 | Sending | a crate | 4 | done: #54 | later |'
check "a row with a column too many is red and named" \
    $([[ "$status" -eq 1 ]] && grep -q '^A1	cannot be read' "$work/out"; echo $?)
table '| A1 | Sending | 4 | built, not yet played: #54 |'
check "a row with a column too few is red and named" \
    $([[ "$status" -eq 1 ]] && grep -q '^A1	cannot be read' "$work/out"; echo $?)

printf '| A1 | Sending \xe9 | a crate | 4 | done: played 19 December 2026, #54 |\n' >"$work/one.md"
LC_ALL=en_US.UTF-8 run "$work/one.md"
check "a row with a byte that is not UTF-8 is read all the same" $((status == 1 ? 0 : 1))

printf '# Steps\n\n| Column | What it says |\n|---|---|\n' >"$work/one.md"
run "$work/one.md"
check "a file with no step row exits 2 and says so" \
    $([[ "$status" -eq 2 ]] && grep -qF 'no step row' "$work/err"; echo $?)

run "$work/sentences"
check "a folder given as the steps file exits 2" $((status == 2 ? 0 : 1))

run "$work/no-such-file.md"
check "an unreadable steps file exits 2" $((status == 2 ? 0 : 1))

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

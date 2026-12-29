#!/usr/bin/env bash
# Tests the words and the line that tools/play.ps1 sends to the development machine, with PowerShell 7 against a stub gh
# and a stub ssh. Never runs the real ones, and starts no client: Gametest.exe is a script that ends at once. That Windows
# PowerShell 5.1 reads the script too is not seen here.
# tools/play.test.sh
set -uo pipefail

if ! command -v pwsh >/dev/null 2>&1; then
    echo "skipped: no pwsh"
    exit 0
fi

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/play.ps1"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

sha=abc1234deadbeef
mkdir -p "$work/bin" "$work/local/Gametest/$sha"

cat >"$work/bin/gh" <<STUB
#!/usr/bin/env bash
echo "gh \$*" >>"$work/gh.log"
[[ "\$1" == "api" ]] && printf '%s\n' fredrikgrahn8-ux/Gametest "$sha"
exit 0
STUB
# Stub ssh: keeps the line that is sent, says what it is told to say, and ends. Its last line comes a moment later, as "ready"
# does: PowerShell may hand on lines that come at once in another order.
cat >"$work/bin/ssh-stub" <<STUB
#!/usr/bin/env bash
printf '%s\n' "\${*: -1}" >>"$work/sent.log"
head -n -1 "$work/answer"
sleep 0.5
tail -n 1 "$work/answer"
sleep 2
STUB
printf '#!/usr/bin/env bash\necho started >>"%s"\n' "$work/client.log" >"$work/local/Gametest/$sha/Gametest.exe"
chmod +x "$work/bin/gh" "$work/bin/ssh-stub" "$work/local/Gametest/$sha/Gametest.exe"
export PATH="$work/bin:$PATH" LOCALAPPDATA="$work/local" GAMETEST_SERVER=play@test.invalid GAMETEST_SSH="$work/bin/ssh-stub"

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

play() { # play.ps1's arguments: sets rc, and out and err
    rm -f "$work/sent.log" "$work/gh.log" "$work/client.log"
    timeout 60 pwsh -NoProfile -NonInteractive -File "$script" "$@" >"$work/out" 2>"$work/err" </dev/null
    rc=$?
}
answers() { printf '%s\n' "$@" >"$work/answer"; }
sends() { # line, play.ps1's arguments
    local line="$1"
    shift
    play "$@"
    [[ $rc -eq 0 && "$(cat "$work/sent.log" 2>/dev/null)" == "$line" ]] && grep -qx started "$work/client.log"
    check "play $* sends: $line" $?
}
says() { # words, play.ps1's arguments: exit 1 with just these words, before anything is fetched or sent
    local words="$1"
    shift
    play "$@"
    [[ $rc -eq 1 && "$(cat "$work/err")" == "$words" && ! -e "$work/gh.log" && ! -e "$work/sent.log" ]]
    check "play $*${GAMETEST_SERVER:+ (with a server)} says: $words" $?
}
ends_with() { # name, words, play.ps1's arguments: the development machine's answer ends in these words
    local name="$1" words="$2"
    shift 2
    play "$@"
    [[ $rc -eq 1 && "$(cat "$work/err")" == "$words" && ! -e "$work/client.log" ]]
    check "$name" $?
}

# The line, without a world as it always was.
answers "cluster of pull request #151, commit abc1234, on 10.0.0.1:7777" ready
sends "cluster 151" 151
sends "cluster 151 full" 151 -Full
sends "cluster 151 small outpost-sell" 151 -Preset outpost-sell
sends "cluster 151 world fjord" 151 -World Fjord
sends "cluster 151 world fjord new" 151 -World fjord -New
sends "cluster 151 small outpost-sell world prov new" 151 -World prov -New -Preset outpost-sell
sends "cluster 151 world 0123" 151 -World 0123
sends "cluster 151 world $(printf 'a%.0s' {1..32})" 151 -World "$(printf 'A%.0s' {1..32})"

# Its own words, before anything is fetched.
says '-New needs -World: it puts that world aside and begins a new one.' 151 -New
says '-World cannot be used with -Full.' 151 -World fjord -Full
for bad in 'a b' 'Fjord!' 'a/b' '-a' 'fjørd' "$(printf 'a%.0s' {1..33})" $'fjord\n'; do
    says "-World '$bad' is not a name for a world: a-z, 0-9 and -, at most 32 signs, such as fjord." 151 "-World:$bad"
done
says "-World '' is not a name for a world: a-z, 0-9 and -, at most 32 signs, such as fjord." 151 -World ''
unset GAMETEST_SERVER
says '-World needs GAMETEST_SERVER: the world is kept on the development machine.' 151 -World fjord
says '-New needs -World: it puts that world aside and begins a new one.' 151 -New
export GAMETEST_SERVER=play@test.invalid

# What the development machine answers.
answers refused
ends_with "refused, with a world: its scripts may be old" \
    'The development machine refused the command: its scripts may be from before worlds could be kept. Ask the AI.' 151 -World fjord
ends_with "refused, without a world: as before" 'The development machine refused the command.' 151
line='"fjord" was last played with pull request #160: use that or a later one, or -New'
answers "$line" "not ready" stopped
ends_with "not ready, with a world: the line above says why" 'The cluster did not get ready: see the line above.' 151 -World fjord
grep -q -x -F -- "$line" "$work/out"
check "and that line is shown" $?
ends_with "not ready, without a world: as before" 'The cluster did not get ready.' 151

# What was said of the world stands last, after everything that the servers say before they are ready.
old='"fjord" is put aside as fjord-2026-12-26, and a new one begins'
many='4 worlds are put aside, 190 MB in all; ask to have old ones cleared away'
answers "$old" "$many" 'postgres-1  | the servers say "fjord" too' ready
play 151 -World fjord -New
[[ $rc -eq 0 && "$(grep -A 2 -x ready "$work/out" | LC_ALL=C sort)" == "$old"$'\n'"$many"$'\n'ready ]]
check "the lines about the world are said again after ready" $?
play 151
[[ $rc -eq 0 && "$(grep -c -F -- "$old" "$work/out")" -eq 1 ]]
check "without a world nothing is said twice" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

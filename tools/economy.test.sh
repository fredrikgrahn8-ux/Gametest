#!/usr/bin/env bash
# Tests tools/economy.ps1 with PowerShell 7 against a stub ssh and a stub in place of the browser; in the last cases the stub ssh
# runs the real tools/remote-cluster.sh, with stub bots and a stub docker. Nothing is started and no machine is asked. That
# Windows PowerShell 5.1 runs the script too, and that Windows opens the page, is not seen here.
# tools/economy.test.sh
set -uo pipefail

if ! command -v pwsh >/dev/null 2>&1; then
    echo "skipped: no pwsh"
    exit 0
fi

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/economy.ps1"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$work/bin" "$work/home"

# Stub ssh: notes its arguments and the first line it is sent, says what "answer" holds, and ends with the code in "code".
# With "cuts" it is gone before the end; with "plays-on" it goes on until its input is closed.
cat >"$work/bin/ssh-stub" <<STUB
#!/usr/bin/env bash
printf '%s\n' "\$*" >"$work/ssh.args"
printf '%s\n' "\${*: -1}" >"$work/sent"
IFS= read -r first && printf '%s\n' "\$first" >"$work/first"
cat "$work/answer"
cat "$work/complaint" >&2 2>/dev/null
if [[ -e "$work/plays-on" ]]; then while IFS= read -r _; do :; done; echo let-go >"$work/let-go"; fi
exit "\$(cat "$work/code" 2>/dev/null || echo 0)"
STUB
printf '#!/usr/bin/env bash\nprintf "%%s\\n" "$@" >>"%s/opened"\n' "$work" >"$work/bin/open-stub"
chmod +x "$work/bin/ssh-stub" "$work/bin/open-stub"
export GAMETEST_SERVER=play@test.invalid GAMETEST_SSH="$work/bin/ssh-stub" GAMETEST_OPEN="$work/bin/open-stub"

total=0
passed=0
check() { # name, status of the condition (0 = ok)
    total=$((total + 1))
    if [[ "$2" -eq 0 ]]; then
        passed=$((passed + 1))
        echo "ok   $1"
    else
        echo "FAIL $1"
        sed 's/^/       /' "$work/out" "$work/err" 2>/dev/null | tail -n 12
    fi
}
economy() { # economy.ps1's arguments: sets rc, and the files out and err
    rm -rf "$work/sent" "$work/first" "$work/opened" "$work/home/gametest-economy"
    HOME="$work/home" timeout 60 pwsh -NoProfile -NonInteractive -File "$script" "$@" >"$work/out" 2>"$work/err" </dev/null
    rc=$?
}
answers() { # exit code, then the lines
    printf '%s\n' "$1" >"$work/code"
    shift
    printf '%s\n' "$@" >"$work/answer"
}
saved() { find "$work/home/gametest-economy" -name "$1.html" 2>/dev/null; }

# Two pages, longer than a line of base64, and one with a letter that is not ASCII.
printf '<p>Summan stämmer. %s</p>\n' "$(printf 'x%.0s' {1..9000})" >"$work/page.html"
printf '<p>1,000 cell saknas</p>' >"$work/missing.html"
green=("economy bots: the servers are up after 12 s; 2 at the outpost" "verdict: THE SUM HOLDS."
    page-begin "$(base64 "$work/page.html")" page-end missing-begin "$(base64 "$work/missing.html")" missing-end)

# What is sent.
answers 0 "${green[@]}"
for asked in '151|economy 151' '151 -Alone|economy 151 alone' '151 -Days 7|economy 151 7' '151 -Days 28 -Alone|economy 151 alone 28'; do
    # shellcheck disable=SC2086
    economy ${asked%%|*}
    [[ $rc -eq 0 && "$(cat "$work/sent")" == "${asked#*|}" ]]
    check "economy ${asked%%|*} sends: ${asked#*|}" $?
done
economy 151
[[ "$(cat "$work/ssh.args")" == *"/gametest_play -o BatchMode=yes "*" play@test.invalid economy 151" && "$(cat "$work/first")" == alive ]]
check "with play's own key and server, and it says that it is alive at once" $?

# The pages.
[[ "$(saved page)" =~ ^"$work/home/gametest-economy/151-"20[0-9]{2}-[0-9]{2}-[0-9]{2}-[0-9]{4}/page\.html$ ]]
check "the page is saved under the pull request's number and the time" $?
cmp -s "$(saved page)" "$work/page.html" && cmp -s "$(saved missing)" "$work/missing.html"
check "both pages are what was sent, letter for letter" $?
[[ -s "$work/opened" && "$(cat "$work/opened")" == "$(saved page)" ]]
check "the evening's page is opened, and no other" $?
grep -qx "economy bots: the servers are up after 12 s; 2 at the outpost" "$work/out" && grep -qF "$(saved missing)" "$work/out" && ! grep -q "page-begin\|$(head -c 40 <(base64 "$work/page.html"))" "$work/out"
check "the run's lines are shown, and the pages as places and not as text" $?
[[ "$(tail -n 2 "$work/out")" == "THE SUM HOLDS."$'\n'"The evening is green." ]]
check "the verdict stands last" $?

answers 1 "verdict: THE SUM DOES NOT HOLD." "verdict: 1.000 cell is missing, at player 1." "${green[@]:2}"
economy 151
[[ $rc -eq 1 && "$(cat "$work/opened")" == "$(saved page)" && "$(tail -n 3 "$work/out")" == "THE SUM DOES NOT HOLD."$'\n'"1.000 cell is missing, at player 1."$'\n'"The evening is red." ]]
check "a red evening's page is opened too, and it is called red" $?

answers 255 "${green[@]}"
economy 151
[[ $rc -eq 1 && "$(cat "$work/opened")" == "$(saved page)" && "$(tail -n 2 "$work/out")" == "THE SUM HOLDS."$'\n'"The connection broke before the run said how it ended: read the page." ]]
check "a connection that breaks after the page is not called a red evening" $?
answers 0 "${green[@]:0:5}"
economy 151
[[ $rc -eq 0 && -s "$work/opened" ]] && grep -qx "the page of how it looks when a cell is missing did not come" "$work/out"
check "it is said when the page of the trial did not come" $?
answers 0 "${green[@]:0:5}" missing-begin "<p>not base64</p>" missing-end
economy 151
[[ $rc -eq 0 && -s "$work/opened" ]] && grep -qx "the page of how it looks when a cell is missing did not come" "$work/out"
check "and when it came broken" $?

# No page: it says so and why, and opens nothing.
no_page() { # name, words, economy.ps1's arguments
    local name="$1" words="$2"
    shift 2
    economy "$@"
    [[ $rc -eq 1 && "$(cat "$work/err")" == "$words" && ! -e "$work/opened" && -z "$(saved page)$(saved missing)" ]]
    check "$name" $?
}
answers 2 "economy bots: the servers did not start" "gateway-1  | a line of the servers' log"
no_page "servers that did not start" "No page came: economy bots: the servers did not start" 151
answers 1 "busy: a cluster is already running on this machine (project bots); wait until it has stopped, then start again"
no_page "busy" "No page came: $(cat "$work/answer")" 151
answers 1 refused
no_page "refused" "No page came: the development machine refused the command. Its scripts may be from before the economy bots. Ask the AI." 151
answers 1 "economy bots: the servers are up after 12 s; 2 at the outpost" "${green[@]:2:1}" "$(base64 "$work/page.html" | head -n 20)"
no_page "a connection that ends in the middle of the page" "No page came: the connection ended in the middle of it." 151
answers 2 "pull request #151 is not from fredrikgrahn8-ux/Gametest itself: its build is not fetched and not run"
no_page "a pull request from outside" "No page came: $(cat "$work/answer")" 151
answers 1 page-begin "<p>not base64</p>" page-end
no_page "a page that came broken" "No page came: the page came broken" 151

# What ended the evening is the reason, and not how far it had come.
up="economy bots: the servers are up after 12 s; 2 at the outpost"
broken="No page came: the connection was broken, or the development machine stopped the bots, before the evening was over"
echo "client_loop: send disconnect: Connection reset" >"$work/complaint"
answers 255 "$up" "bots: 2 with the trade silo, evening 1"
no_page "a connection that breaks while the bots play" "$broken (client_loop: send disconnect: Connection reset)" 151
answers 255 "economy bots: the earlier diary.jsonl is kept as x" "$up" "economy bots: the ledger stands still at 41 transfers" "economy bots: the diary (x)"
no_page "and one that breaks when they have played" "$broken (client_loop: send disconnect: Connection reset)" 151
rm "$work/complaint"
answers 1 "$up" stopped
no_page "bots that the development machine stopped" "$broken" 151
answers 1 "$up" "economy bots: the diary (x)" "economy bots: no page could be made of the evening (the program ended with 2)" "economy bots: took 612 s, and is red"
no_page "a page that could not be made" "No page came: economy bots: no page could be made of the evening (the program ended with 2)" 151
answers 2 "economy bots: the servers did not start" "gateway-1  | a line" "economy bots: the cluster could not be taken down (attempt 1)"
no_page "servers that did not start and were not taken down either" "No page came: economy bots: the servers did not start" 151

: >"$work/answer"
echo "ssh: connect to host test.invalid port 22: Connection timed out" >"$work/complaint"
echo 255 >"$work/code"
no_page "a machine that does not answer" "No page came: ssh: connect to host test.invalid port 22: Connection timed out" 151
rm "$work/complaint"
no_page "a machine that says nothing" "No page came, and the development machine said nothing. Is GAMETEST_SERVER right, and the key in place?" 151
GAMETEST_SSH="$work/no-such-program" no_page "no ssh" "ssh could not be started. Windows OpenSSH is an optional feature (Settings, Optional features)." 151

# Its own words, before anything is asked.
for asked in "0|'0' is not the number of a pull request." "1234567|'1234567' is not the number of a pull request." \
    "151 -Days 0|-Days is 1 to 28, and not 0." "151 -Days 29|-Days is 1 to 28, and not 29."; do
    # shellcheck disable=SC2086
    no_page "economy ${asked%%|*} is not asked for" "${asked#*|}" ${asked%%|*}
    [[ ! -e "$work/sent" ]]
    check "and nothing is sent" $?
done
GAMETEST_SERVER='' no_page "without a server" "economy needs GAMETEST_SERVER: the bots play on the development machine." 151

# A window that is closed in the middle: the input of ssh ends, and with it the run on the development machine.
answers 0 "economy bots: the servers are up after 12 s; 2 at the outpost"
touch "$work/plays-on"
rm -f "$work/sent" "$work/let-go"
HOME="$work/home" pwsh -NoProfile -NonInteractive -File "$script" 151 >"$work/out" 2>"$work/err" </dev/null &
pid=$!
for _ in $(seq 100); do grep -q "servers are up" "$work/out" && break; sleep 0.2; done
pkill -KILL -P "$pid" -f economy.ps1 2>/dev/null
kill -KILL "$pid" 2>/dev/null
wait "$pid" 2>/dev/null
for _ in $(seq 50); do [[ -e "$work/let-go" ]] && break; sleep 0.2; done
[[ -e "$work/let-go" ]]
check "a closed window lets the development machine's run go" $?
rm -f "$work/plays-on"

# Both ends together: what the forced command sends is what the script reads.
sha=abc1234deadbeef
mkdir -p "$work/build/$sha" "$work/far-home" "$work/run"
printf '#!/usr/bin/env bash\nexit 0\n' >"$work/bin/docker"
printf '#!/usr/bin/env bash\n# knows FETCH_ONLY\necho "%s"\n' "$work/build/$sha" >"$work/bin/cluster-stub.sh"
cat >"$work/build/$sha/economy-bots.sh" <<STUB
echo "economy bots: played as \$*"
cp "$work/page.html" "$work/missing.html" "\$3/"
echo "THE SUM HOLDS." >"\$3/verdict.txt"
STUB
cat >"$work/bin/ssh-to-the-real" <<STUB
#!/usr/bin/env bash
export PATH="$work/bin:\$PATH" HOME="$work/far-home" XDG_RUNTIME_DIR="$work/run" CLUSTER_SH="$work/bin/cluster-stub.sh"
SSH_ORIGINAL_COMMAND="\${*: -1}" exec "$here/remote-cluster.sh"
STUB
chmod +x "$work/bin/docker" "$work/bin/cluster-stub.sh" "$work/bin/ssh-to-the-real"
export GAMETEST_SSH="$work/bin/ssh-to-the-real"
economy 151 -Alone
[[ $rc -eq 0 ]] && cmp -s "$(saved page)" "$work/page.html" && cmp -s "$(saved missing)" "$work/missing.html" &&
    grep -qx "economy bots: played as $work/build/$sha --out $work/far-home/.cache/gametest/economy --alone" "$work/out" && [[ "$(tail -n 2 "$work/out")" == "THE SUM HOLDS."$'\n'"The evening is green." ]]
check "through the real forced command both pages and the verdict come over" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

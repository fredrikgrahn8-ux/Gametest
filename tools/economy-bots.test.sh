#!/usr/bin/env bash
# Tests tools/economy-bots.sh against a stub docker, a stub bot (a stub dotnet) and a stub sleep: no cluster is started.
# tools/economy-bots.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/economy-bots.sh"
work="$(mktemp -d)"
real_sleep="$(command -v sleep)"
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

# Stub docker: notes each call with the environment Compose gets, and answers as a cluster that is up does. In $work,
# "running" holds the projects that run already, "deaf" makes the gateway never listen, "restless" the ledger never still,
# "no-docker" ps fail.
mkdir -p "$work/bin" "$work/cluster/bot" "$work/cluster/presets"
touch "$work/cluster/compose.yml" "$work/cluster/presets/expedition.json" "$work/cluster/bot/Gametest.Bot.dll"
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
if [[ "\$1" == ps ]]; then
    [[ ! -e "$work/no-docker" ]] || exit 1
    cat "$work/running" 2>/dev/null
    exit 0
fi
echo "\$* | \${COMPOSE_PROJECT_NAME:-none} preset=\${PRESET:-none} trial=\${LEDGER_TRIAL-unset} file=\${COMPOSE_FILE:-none}" >>"$work/docker.log"
case "\$*" in
    "compose logs --no-color servicehost") echo "cell server 1 registered"; echo "cell server 2 registered" ;;
    "compose logs --no-color gateway") [[ -e "$work/deaf" ]] || echo "gateway local, listening on udp 7777" ;;
    *psql*) if [[ -e "$work/restless" ]]; then wc -l <"$work/docker.log"; else echo 41; fi ;;
esac
exit 0
STUB
cat >"$work/bin/dotnet" <<STUB
#!/usr/bin/env bash
echo "\$*" >"$work/bot.args"
while [[ \$# -gt 0 ]]; do
    [[ "\$1" == --diary ]] && diary="\$2"
    shift
done
echo '{"day":1,"bot":1,"end":null}' >>"\$diary"
[[ ! -e "$work/dies" ]] || exit 134
if [[ -e "$work/plays-on" ]]; then
    echo \$\$ >"$work/bot.pid"
    exec $real_sleep 30
fi
echo '{"day":1,"bot":1,"end":"Paid"}' >>"\$diary"
STUB
printf '#!/usr/bin/env bash\necho "$*" >>"%s/sleeps"\n' "$work" >"$work/bin/sleep"
chmod +x "$work/bin/docker" "$work/bin/dotnet" "$work/bin/sleep"
export PATH="$work/bin:$PATH"

run() { # the script's arguments; its output in $said, its exit code in $status
    rm -f "$work/docker.log" "$work/bot.args" "$work/sleeps"
    rm -rf "$work/cluster/economy"
    touch "$work/docker.log"
    said="$(LEDGER_TRIAL=1 PRESET=bots-crates timeout 60 "$script" "$@" 2>&1)"
    status=$?
}
downs() { grep -c "^compose down -v " "$work/docker.log"; }

run
check "without a build folder it says how it is used" "$([[ $status == 2 && "$said" == "usage: "* && ! -s "$work/docker.log" ]]; echo $?)"
run "$work"
check "a folder that is no build is refused" "$([[ $status == 2 && "$said" == *"has no compose.yml"* && ! -s "$work/docker.log" ]]; echo $?)"
for bad in "--days" "--days 0" "--days x" "--days 100" "--out" "--fast" "more"; do
    # shellcheck disable=SC2086
    run "$work/cluster" $bad
    check "refused: $bad" "$([[ $status == 2 && "$said" == "usage: "* && ! -s "$work/docker.log" ]]; echo $?)"
done
run "$work/cluster" --days 7
check "a week is refused until there is a daily order" "$([[ $status == 2 && "$said" == *"a week needs the daily order"* && ! -s "$work/docker.log" ]]; echo $?)"

run "$work/cluster"
check "an evening whose bots wrote their endings exits 0" "$status"
check "the diary is printed" "$([[ "$said" == *'"end":"Paid"'* ]]; echo $?)"
grep -q "^compose up -d .*| gametest-economy-[0-9]* preset=expedition trial=unset file=compose.yml$" "$work/docker.log"
check "the cluster is one of its own, of the untouched preset and without trial changes" $?
[[ -z "$(grep -v "| gametest-economy-[0-9]* preset=expedition trial=unset" "$work/docker.log")" ]]
check "and so is every call to it" $?
[[ "$(cat "$work/bot.args")" == "bot/Gametest.Bot.dll --address 127.0.0.1 --trade silo --count 2 --day 1 --diary $work/cluster/economy/diary.jsonl" ]]
check "two bots go through the gateway" $?
check "its own cluster is taken down, once" "$([[ "$(downs)" == 1 ]]; echo $?)"
check "it waits until the ledger has been alike for 3 s" "$([[ "$(cat "$work/sleeps" | wc -l)" == 3 && "$said" == *"stands still at 41 transfers"* ]]; echo $?)"

run "$work/cluster" --out "$work/elsewhere/economy" --alone
check "--alone sends one bot, and --out says where the diary goes" "$([[ $status == 0 && "$(cat "$work/bot.args")" == *"--count 1 --day 1 --diary $work/elsewhere/economy/diary.jsonl" ]]; echo $?)"
run "$work/cluster" --out "$work/elsewhere/economy"
check "the diary of an evening before is not in it" "$([[ "$(wc -l <"$work/elsewhere/economy/diary.jsonl")" == 2 ]]; echo $?)"

touch "$work/restless"
run "$work/cluster"
check "a ledger that never stands still is waited for 30 s and told of" "$([[ "$(cat "$work/sleeps" | wc -l)" == 30 && "$said" == *"did not stand still in 30 s"* && "$said" == *'"end":"Paid"'* ]]; echo $?)"
rm "$work/restless"

touch "$work/dies"
run "$work/cluster"
check "a bot program that dies: the diary is still printed, and it is red" "$([[ $status == 1 && "$said" == *"ended with 134"* && "$said" == *'"end":null'* && "$(downs)" == 1 ]]; echo $?)"
rm "$work/dies"

touch "$work/deaf"
run "$work/cluster"
check "a gateway that never listens: nothing is played" "$([[ $status == 2 && "$said" == *"the servers did not start"* && ! -e "$work/bot.args" ]]; echo $?)"
check "and the cluster is taken down" "$([[ "$(downs)" == 1 ]]; echo $?)"
rm "$work/deaf"

touch "$work/plays-on"
rm -f "$work/docker.log" "$work/bot.pid"
"$script" "$work/cluster" >/dev/null 2>&1 &
script_pid=$!
until [[ -s "$work/bot.pid" ]]; do "$real_sleep" 0.1; done
kill -TERM "$script_pid"
wait "$script_pid"
status=$?
"$real_sleep" 0.2
check "stopped in the middle, it stops its bots and takes its cluster down" \
    "$([[ $status == 143 && "$(downs)" == 1 ]] && ! kill -0 "$(cat "$work/bot.pid")" 2>/dev/null; echo $?)"
rm "$work/plays-on"

echo "gametest-evening" >"$work/running"
run "$work/cluster"
check "another cluster of the game: it does not start, and takes nothing down" "$([[ $status == 2 && "$said" == *"busy: "*"gametest-evening"* && ! -s "$work/docker.log" ]]; echo $?)"
rm "$work/running"
touch "$work/no-docker"
run "$work/cluster"
check "nor when Docker does not say what runs" "$([[ $status == 2 && ! -s "$work/docker.log" ]]; echo $?)"
rm "$work/no-docker"

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

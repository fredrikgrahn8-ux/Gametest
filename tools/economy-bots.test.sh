#!/usr/bin/env bash
# Tests tools/economy-bots.sh against a stub docker, a stub bot (a stub dotnet), a stub ss and a stub sleep: no cluster is started.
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
# "running" holds the services and projects that run already, "ports" what ss says, "deaf" makes the gateway never listen,
# "restless" the ledger never still, "no-docker" ps fail, "slow" the last reading of the log take a while, "stuck" the first
# taking down fail, "poor" that no one has a cell to take. The program that makes the page is noted in the same log, so that
# the order can be seen; "missing" makes the page red, "deaf-ledger" that there is none, and "breaks-off" that it ends in error
# when it has written some of it.
mkdir -p "$work/bin" "$work/cluster/bot" "$work/cluster/botcheck" "$work/cluster/presets"
touch "$work/cluster/compose.yml" "$work/cluster/presets/expedition.json" "$work/cluster/bot/Gametest.Bot.dll" "$work/cluster/botcheck/Gametest.BotCheck.dll"
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
if [[ "\$1" == ps ]]; then
    [[ ! -e "$work/no-docker" ]] || exit 1
    if [[ "\$*" == *service=gateway* ]]; then grep "^gateway " "$work/running" 2>/dev/null; else cat "$work/running" 2>/dev/null; fi
    exit 0
fi
echo "\$* | \${COMPOSE_PROJECT_NAME:-none} preset=\${PRESET:-none} trial=\${LEDGER_TRIAL-unset} shadows=\${SHADOWS-unset} file=\${COMPOSE_FILE:-none}" >>"$work/docker.log"
case "\$*" in
    "compose logs --no-color servicehost") echo "cell server 1 registered"; echo "cell server 2 registered" ;;
    "compose logs --no-color gateway") [[ -e "$work/deaf" ]] || echo "gateway local, listening on udp 7777" ;;
    "compose logs --no-color") [[ ! -e "$work/slow" ]] || $real_sleep 1 ;;
    "compose down -v") if [[ -e "$work/stuck" ]]; then rm "$work/stuck"; exit 1; fi ;;
    *psql*UPDATE*) [[ -e "$work/poor" ]] || echo player:1 ;;
    *psql*) if [[ -e "$work/restless" ]]; then wc -l <"$work/docker.log"; else echo 41; fi ;;
esac
exit 0
STUB
cat >"$work/bin/dotnet" <<STUB
#!/usr/bin/env bash
if [[ "\$1" == botcheck/* ]]; then
    echo "page \$*" >>"$work/docker.log"
    while [[ \$# -gt 0 ]]; do
        [[ "\$1" == --page ]] && page="\$2"
        shift
    done
    [[ ! -e "$work/deaf-ledger" ]] || { echo "the page: could not read the ledger"; exit 2; }
    for name in page.html page.txt verdict.txt missing.html; do echo "THE SUM HOLDS OR NOT" >"\$page/\$name"; done
    [[ ! -e "$work/breaks-off" ]] || { echo "the page: could not write"; exit 2; }
    [[ ! -e "$work/missing" ]] || { echo "1.000 cell is missing, at player 1." >>"\$page/page.txt"; exit 1; }
    exit 0
fi
echo "\$*" >"$work/bot.args"
while [[ \$# -gt 0 ]]; do
    [[ "\$1" == --diary ]] && diary="\$2"
    shift
done
echo '{"day":1,"bot":1,"end":null}' >>"\$diary"
[[ ! -e "$work/dies" ]] || exit 134
[[ ! -e "$work/hangs" ]] || trap '' INT TERM
if [[ -e "$work/plays-on" || -e "$work/hangs" ]]; then
    echo \$\$ >"$work/bot.pid"
    exec $real_sleep 30
fi
echo '{"day":1,"bot":1,"end":"Paid"}' >>"\$diary"
[[ ! -e "$work/sends-past" ]] || { echo "bots: something was sent past it" >&2; exit 3; }
STUB
printf '#!/usr/bin/env bash\ncat "%s/ports" 2>/dev/null\nexit 0\n' "$work" >"$work/bin/ss"
printf '#!/usr/bin/env bash\necho "$*" >>"%s/sleeps"\n' "$work" >"$work/bin/sleep"
chmod +x "$work/bin/docker" "$work/bin/dotnet" "$work/bin/sleep" "$work/bin/ss"
mkdir "$work/run"
export PATH="$work/bin:$PATH" XDG_RUNTIME_DIR="$work/run" ECONOMY_GRACE=1

run() { # the script's arguments; its output in $said, its exit code in $status
    rm -f "$work/docker.log" "$work/bot.args" "$work/sleeps"
    rm -rf "$work/cluster/economy"
    touch "$work/docker.log"
    said="$(LEDGER_TRIAL=1 SHADOWS=direct PRESET=bots-crates timeout 60 "$script" "$@" 2>&1)"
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
check "an evening whose bots wrote their endings, with a page that has nothing to say of it, exits 0" "$([[ $status == 0 && "$said" == *", and is green"* ]]; echo $?)"
check "the diary is printed" "$([[ "$said" == *'"end":"Paid"'* ]]; echo $?)"
grep -q "^compose up -d .*| gametest-economy-[0-9]* preset=expedition trial=unset shadows=unset file=compose.yml$" "$work/docker.log"
check "the cluster is one of its own, of the untouched preset and without trial changes" $?
[[ -z "$(grep -v "^page " "$work/docker.log" | grep -v "| gametest-economy-[0-9]* preset=expedition trial=unset shadows=unset")" ]]
check "and so is every call to it" $?
[[ "$(cat "$work/bot.args")" == "bot/Gametest.Bot.dll --address 127.0.0.1 --trade silo --count 2 --day 1 --diary $work/cluster/economy/diary.jsonl" ]]
check "two bots go through the gateway" $?
check "its own cluster is taken down, once" "$([[ "$(downs)" == 1 ]]; echo $?)"
check "it waits until the ledger has been alike for 3 s" "$([[ "$(cat "$work/sleeps" | wc -l)" == 3 && "$said" == *"stands still at 41 transfers"* ]]; echo $?)"

check "the page is made of the ledger and the diary, and its text is printed" \
    "$(grep -q "^page botcheck/Gametest.BotCheck.dll --registry Host=127.0.0.1;Port=55432;.* --page $work/cluster/economy --diary $work/cluster/economy/diary.jsonl$" "$work/docker.log" && [[ "$said" == *"THE SUM HOLDS OR NOT"* ]]; echo $?)"
order() { grep -oE '^page |UPDATE ledger_balances|^compose down -v|SELECT count' "$work/docker.log" | uniq | paste -sd, -; }
check "once the ledger stands still, and before its database is gone" "$([[ "$(order)" == "SELECT count,page ,compose down -v" ]]; echo $?)"

run "$work/cluster" --out "$work/elsewhere/economy" --alone
check "one alone is judged as one alone" "$(grep -q "^page .* --page $work/elsewhere/economy .* --alone$" "$work/docker.log"; echo $?)"
check "--alone sends one bot, and --out says where the diary goes" "$([[ $status == 0 && "$(cat "$work/bot.args")" == *"--count 1 --day 1 --diary $work/elsewhere/economy/diary.jsonl" ]]; echo $?)"
run "$work/cluster" --out "$work/elsewhere/economy"
check "the diary of an evening before is not in it" "$([[ "$(wc -l <"$work/elsewhere/economy/diary.jsonl")" == 2 ]]; echo $?)"
run "$work/cluster" --out "$work/elsewhere/economy"
kept=("$work/elsewhere/economy"/diary-20??-??-??T??-??-??Z*.jsonl)
check "but is kept beside it, each under its time, and that is told" \
    "$([[ ${#kept[@]} == 2 && "$(wc -l <"${kept[0]}")" == 2 && "$(wc -l <"${kept[1]}")" == 2 && "$said" == *"the earlier diary.jsonl is kept as $work/elsewhere/economy/diary-20"* ]]; echo $?)"

kept=("$work/elsewhere/economy"/page-20??-??-??T??-??-??Z*.html "$work/elsewhere/economy"/missing-20??-??-??T??-??-??Z*.html)
check "and so are the pages" "$([[ ${#kept[@]} == 4 && -e "${kept[0]}" && -e "${kept[3]}" ]]; echo $?)"

touch "$work/missing"
run "$work/cluster"
check "a page with something to say is red" "$([[ $status == 1 && "$said" == *"1.000 cell is missing, at player 1."* && "$said" == *", and is red"* && "$(downs)" == 1 ]]; echo $?)"
rm "$work/missing"

touch "$work/deaf-ledger"
run "$work/cluster"
check "an evening no page could be made of is red, and not one that was never played" "$([[ $status == 1 && "$said" == *"no page could be made"* && "$(downs)" == 1 ]]; echo $?)"
rm "$work/deaf-ledger"
touch "$work/breaks-off"
run "$work/cluster"
check "and what was written of one that broke off is not left to be read as an evening's page" \
    "$([[ $status == 1 && "$said" == *"no page could be made"* && ! -e "$work/cluster/economy/page.html" && ! -e "$work/cluster/economy/page.txt" && -s "$work/cluster/economy/diary.jsonl" ]]; echo $?)"
rm "$work/breaks-off"
faults() { # what the page's program was told went wrong
    grep "^page " "$work/docker.log" | grep -oE -- "--fault [a-z-]+|--tampered" | paste -sd, -
}
run "$work/cluster"
check "of an evening where nothing went wrong the page is told of nothing" "$([[ $status == 0 && -z "$(faults)" ]]; echo $?)"

touch "$work/missing"
TAMPER=1 run "$work/cluster"
check "TAMPER takes a cell from its own database, after the bots and before the page" \
    "$([[ $status == 1 && "$(order)" == "SELECT count,UPDATE ledger_balances,page ,compose down -v" && "$said" == *"taken from the stored balance of player:1"* && "$(faults)" == --tampered ]] \
        && grep -q "UPDATE ledger_balances.*| gametest-economy-[0-9]* " "$work/docker.log"; echo $?)"
rm "$work/missing"
touch "$work/poor"
TAMPER=1 run "$work/cluster"
check "and says so when there is none to take" "$([[ $status == 1 && "$said" == *"nothing could be taken"* && "$(faults)" == "--fault nothing-taken" ]]; echo $?)"
rm "$work/poor"
TAMPER=0 run "$work/cluster"
check "and not unless it is asked to" "$([[ $status == 0 && "$(order)" != *UPDATE* ]]; echo $?)"
TAMPER="" run "$work/cluster"
check "nor when it is empty" "$([[ $status == 0 && "$(order)" != *UPDATE* ]]; echo $?)"
for other in yes 2 01 " 1" true; do
    TAMPER="$other" run "$work/cluster"
    check "TAMPER='$other' is refused, and not passed over" "$([[ $status == 2 && "$said" == *"TAMPER is 1 or 0"* && ! -s "$work/docker.log" ]]; echo $?)"
done
own="$script"
for other in gametest-evening my-gametest-economy-1 gametest-economy-1-evening gametest-economy-; do
    sed "s/gametest-economy-[$][$]/$other/" "$own" >"$work/other.sh"
    chmod +x "$work/other.sh"
    script="$work/other.sh"
    TAMPER=1 run "$work/cluster"
    check "TAMPER is refused for the project $other" "$([[ $status == 2 && "$said" == *"$other is another's"* && ! -s "$work/docker.log" ]]; echo $?)"
done
run "$work/cluster"
check "which without TAMPER is played, so it was the name" "$(grep -q "^compose up .*| gametest-economy- " "$work/docker.log"; echo $?)"
script="$own"

touch "$work/restless"
run "$work/cluster"
check "a ledger that never stands still is waited for 30 s and told of, also on the page, and is red" "$([[ $status == 1 && "$(faults)" == "--fault not-still" && "$said" == *", and is red"* && "$(cat "$work/sleeps" | wc -l)" == 30 && "$said" == *"did not stand still in 30 s"* && "$said" == *'"end":"Paid"'* ]]; echo $?)"
rm "$work/restless"

touch "$work/dies"
run "$work/cluster"
check "a bot program that dies: the diary is still printed, the page still made, and it is red" "$(grep -q "^page " "$work/docker.log" && [[ $status == 1 && "$said" == *"ended with 134"* && "$said" == *'"end":null'* && "$(faults)" == "--fault stopped" && "$(downs)" == 1 ]]; echo $?)"
touch "$work/restless"
run "$work/cluster"
check "two faults are both told of" "$([[ $status == 1 && "$(faults)" == "--fault stopped,--fault not-still" ]]; echo $?)"
rm "$work/dies" "$work/restless"

touch "$work/deaf"
run "$work/cluster"
check "a gateway that never listens: nothing is played" "$([[ $status == 2 && "$said" == *"the servers did not start"* && ! -e "$work/bot.args" ]]; echo $?)"
check "and the cluster is taken down" "$([[ "$(downs)" == 1 ]]; echo $?)"
rm "$work/deaf"

touch "$work/sends-past"
run "$work/cluster"
check "more sent than the trades sent has an exit code of its own, and no word of missing endings" \
    "$(grep -q "^page " "$work/docker.log" && [[ $status == 3 && "$said" == *"more was sent than"* && "$said" != *"not as it should"* && "$(faults)" == "--fault sent-past" && "$(downs)" == 1 ]]; echo $?)"
rm "$work/sends-past"

begin() { # starts the script beside the test, and waits until its bot plays; it hears every signal, also under nohup
    rm -f "$work/docker.log" "$work/bot.pid"
    env --default-signal=HUP,INT,TERM "$script" "$work/cluster" >"$work/begun.log" 2>&1 &
    script_pid=$!
    for _ in $(seq 100); do [[ -s "$work/bot.pid" ]] && return; "$real_sleep" 0.1; done
    echo "FAIL the bot was never started"
}
is_gone() { ! kill -0 "$(cat "$work/bot.pid")" 2>/dev/null; }

touch "$work/plays-on"
for signal in TERM:143 INT:130 HUP:129; do
    begin
    kill "-${signal%:*}" "$script_pid"
    wait "$script_pid"
    status=$?
    check "stopped in the middle by ${signal%:*}, it stops its bots and takes its cluster down" "$([[ $status == "${signal#*:}" && "$(downs)" == 1 ]] && is_gone; echo $?)"
done

touch "$work/slow"
begin
kill -TERM "$script_pid"
"$real_sleep" 0.5
kill -HUP "$script_pid"
kill -TERM "$script_pid"
wait "$script_pid"
status=$?
check "a second stop signal during the clean-up does not leave the cluster up" "$([[ $status == 143 && "$(downs)" == 1 ]] && is_gone; echo $?)"
rm "$work/slow" "$work/plays-on"

touch "$work/hangs"
began=$SECONDS
rm -f "$work/bot.pid"
ECONOMY_LIMIT=2 run "$work/cluster"
check "a bot program that hangs and hears no signal is ended at the limit" \
    "$([[ $status == 1 && "$said" == *"was killed; its limit is 2 s"* && "$(faults)" == "--fault stopped" && "$(downs)" == 1 ]] && (( SECONDS - began < 10 )) && is_gone; echo $?)"
begin
kill -TERM "$script_pid"
wait "$script_pid"
check "and is ended too when the script is stopped" "$([[ "$(downs)" == 1 ]] && is_gone; echo $?)"
rm "$work/hangs"

touch "$work/stuck"
run "$work/cluster"
check "a taking down that fails is tried once more" "$([[ $status == 0 && "$(downs)" == 2 && "$said" == *"could not be taken down (attempt 1)"* && "$said" != *"it may still run"* ]]; echo $?)"

is_busy() { [[ $status == 2 && "$said" == *"busy: "*"$1"* && ! -s "$work/docker.log" && ! -e "$work/cluster/economy" ]]; }
for service in gateway nats postgres; do
    echo "$service gametest-evening" >"$work/running"
    run "$work/cluster"
    check "a $service of another cluster runs: it does not start, and takes nothing down" "$(is_busy gametest-evening; echo $?)"
done
printf 'web shop\n \n' >"$work/running"
run "$work/cluster"
check "a container that is no part of a cluster is no hindrance" "$status"
rm "$work/running"
for line in "tcp LISTEN 0 4096 127.0.0.1:4222 0.0.0.0:*" "tcp LISTEN 0 244 [::1]:55432 [::]:*" "udp UNCONN 0 0 0.0.0.0:7777 0.0.0.0:*"; do
    port="$(grep -oE ':(4222|55432|7777) ' <<<"$line" | tr -d ': ')"
    echo "$line" >"$work/ports"
    run "$work/cluster"
    check "port $port is taken: it does not start" "$(is_busy "port $port"; echo $?)"
done
printf 'tcp LISTEN 0 128 0.0.0.0:22 0.0.0.0:*\ntcp LISTEN 0 128 0.0.0.0:14222 0.0.0.0:*\n' >"$work/ports"
run "$work/cluster"
check "other ports are no hindrance" "$status"
rm "$work/ports"

exec 8>"$work/run/gametest-economy-$(id -u).lock"
flock 8
run "$work/cluster"
check "another run of the script goes on: it does not start" "$(is_busy "another run of this script"; echo $?)"
exec 8>&-
XDG_RUNTIME_DIR="" run "$work/cluster"
check "without XDG_RUNTIME_DIR the lock is in /tmp, and that is told" "$([[ $status == 0 && "$said" == *"the lock is /tmp/gametest-economy-$(id -u).lock"* ]]; echo $?)"
XDG_RUNTIME_DIR="$work/nowhere" run "$work/cluster"
check "a lock that cannot be opened: it does not start" "$([[ $status == 2 && "$said" == *"cannot be opened"* && ! -s "$work/docker.log" ]]; echo $?)"

touch "$work/no-docker"
run "$work/cluster"
check "nor when Docker does not say what runs" "$([[ $status == 2 && ! -s "$work/docker.log" ]]; echo $?)"
rm "$work/no-docker"

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

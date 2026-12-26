#!/usr/bin/env bash
# Two bots with a trade play one evening on an unpacked cluster (the cluster-linux artifact, or tools/publish-cluster.sh's
# output), from the order on the board to the pay, through the gateway as people do:
# tools/economy-bots.sh <cluster-dir> [--alone] [--days n] [--out dir]
#   --alone   one bot, which comes to the lift and finds that it takes two
#   --days    how many evenings; more than one needs the daily order, which the game does not have yet
#   --out     where the pages, the diary and the servers' log go (<cluster-dir>/economy without it)
# It starts the cluster with Docker Compose in a project of its own, with the untouched preset expedition and no trial
# changes in the ledger, lets the bots play until each has an ending, waits until the ledger has stood still for 3 s (at
# most 30 s), and has the page of figures made from the ledger and the bots' diary, before the cluster and its database are
# gone: page.html for the owner, in Swedish, page.txt, the same in English, which is printed, verdict.txt, and missing.html,
# the page as it looks when a cell is missing. The page is made also when the bots did not get to the end. An evening takes
# about 10 minutes. Needs dotnet 10 on the host.
#
# It takes its cluster down in every case but its own violent death (SIGKILL), and no other cluster. It does not start while
# another of the game runs or is on its way up or down (a gateway, a NATS or a PostgreSQL of Compose), while one of the ports
# they share is taken (4222, 55432, 7777), or while another run of this script goes on: that one holds a lock in
# $XDG_RUNTIME_DIR, or in /tmp when the variable is empty, where only runs without the variable see each other's. The owner's own
# start takes no such lock: for the few seconds between the look here and the start of NATS the two can still meet.
#
# Exit code: 0 when the evening is green: the sum holds, and the expedition came home paid (with --alone: found that the lift
# takes two); 1 when it is not, when the bots did not write every ending, or when no page could be made; 2 when nothing was
# played: bad arguments, another cluster, or servers that did not start; 3 when every ending was written, but more went out on
# the bots' connections than their trades sent. What goes wrong here is told to the page too, so that it is never green when the
# run is red: more sent, a bot program that did not end by itself, and a ledger that did not stand still, which is red as well.
# TAMPER=1 shows that the page finds a fault: 1000 Wh are taken from one stored balance in this script's own database, after
# the bots and before the page, and the run is to end red. The page says that it is a trial, and there is no missing.html. It is
# refused for any project not named gametest-economy-<number>. TAMPER=0 is no trial, and anything else is refused.
# The gateway is the published cluster's, unless ECONOMY_GATEWAY says otherwise. ECONOMY_LIMIT is the seconds a bot program that
# hangs is given (1600), and ECONOMY_GRACE those between asking a program to stop and killing it (15).
# tools/economy-bots.test.sh tests it.
set -euo pipefail

usage() {
    echo "usage: economy-bots.sh <cluster-dir> [--alone] [--days n] [--out dir]" >&2
    exit 2
}

dir=""
out=""
count=2
days=1
while [[ $# -gt 0 ]]; do
    case "$1" in
        --alone) count=1 ;;
        --days | --out)
            [[ $# -ge 2 && -n "$2" ]] || usage
            if [[ "$1" == --days ]]; then days="$2"; else out="$2"; fi
            shift
            ;;
        -*) usage ;;
        *)
            [[ -z "$dir" ]] || usage
            dir="$1"
            ;;
    esac
    shift
done
[[ -n "$dir" && "$days" =~ ^[1-9][0-9]?$ ]] || usage
if [[ "$days" != 1 ]]; then
    echo "economy bots: a week needs the daily order, which the game does not have yet; one evening is played without --days" >&2
    exit 2
fi
for need in compose.yml presets/expedition.json bot/Gametest.Bot.dll botcheck/Gametest.BotCheck.dll; do
    if [[ ! -f "$dir/$need" ]]; then
        echo "economy bots: $dir has no $need; publish the cluster first with tools/publish-cluster.sh" >&2
        exit 2
    fi
done

refuse() { # why nothing is started
    echo "economy bots: $1" >&2
    exit 2
}
[[ "${TAMPER:-0}" == [01] ]] || refuse "TAMPER is 1 or 0, and not '$TAMPER'"
# One run at a time, from here to the end. The lock goes along to what is started below, so it is held until that is gone too.
lock="${XDG_RUNTIME_DIR:-/tmp}/gametest-economy-$(id -u).lock"
[[ -n "${XDG_RUNTIME_DIR:-}" ]] || echo "economy bots: XDG_RUNTIME_DIR is empty, so the lock is $lock"
{ exec 9>>"$lock"; } 2>/dev/null || refuse "the lock $lock cannot be opened, so nothing is started"
flock -n 9 || refuse "busy: another run of this script goes on ($lock)"

# The gateway is the last service to start: NATS and PostgreSQL tell of a cluster that is on its way up, or whose gateway died.
running="$(timeout 10 docker ps --format '{{.Label "com.docker.compose.service"}} {{.Label "com.docker.compose.project"}}')" \
    || refuse "Docker does not say what runs on this machine, so nothing is started"
running="$(awk '$1 == "nats" || $1 == "postgres" || $1 == "gateway" { print $2 }' <<<"$running" | sort -u | paste -sd' ' -)"
[[ -z "$running" ]] || refuse "busy: a cluster is already running on this machine (project $running); wait until it has stopped"
# The ports are the host's: with one of them taken, the services here would join somebody else's world.
taken="$(ss -Hltun)" || refuse "ss does not say which ports are taken, so nothing is started"
taken="$(awk '$5 ~ /:(4222|55432|7777)$/ { sub(/.*:/, "", $5); print $5 }' <<<"$taken" | sort -un | paste -sd' ' -)"
[[ -z "$taken" ]] || refuse "busy: something on this machine has port $taken, which the cluster needs"

dir="$(cd "$dir" && pwd)"
out="${out:-$dir/economy}"
mkdir -p "$out"
out="$(cd "$out" && pwd)"
diary="$out/diary.jsonl"

cd "$dir"
export COMPOSE_FILE=compose.yml COMPOSE_PROJECT_NAME="gametest-economy-$$" PRESET=expedition
unset LEDGER_TRIAL SHADOWS
if [[ "${TAMPER:-}" == 1 && ! "$COMPOSE_PROJECT_NAME" =~ ^gametest-economy-[0-9]+$ ]]; then
    refuse "TAMPER is for this script's own database, and $COMPOSE_PROJECT_NAME is another's"
fi
began=$SECONDS
# What an evening before left is kept beside the new, under the time it was last written.
for name in diary.jsonl cluster.log page.html page.txt verdict.txt missing.html; do
    [[ -e "$out/$name" ]] || continue
    kept="${name%.*}-$(date -u -r "$out/$name" +%Y-%m-%dT%H-%M-%SZ)"
    while [[ -e "$out/$kept.${name##*.}" ]]; do kept+="-again"; done
    mv "$out/$name" "$out/$kept.${name##*.}"
    echo "economy bots: the earlier $name is kept as $out/$kept.${name##*.}"
done
: >"$diary"

# What takes long runs beside the script, which waits for it, so that a stop signal is heard at once. SIGTERM ends it and not
# SIGINT, which a program started so has been told to ignore; one that does not end is killed. timeout gives it a process group
# of its own, so that Ctrl+C at the terminal comes to the script alone.
job=""
grace="${ECONOMY_GRACE:-15}"
run_within() { # seconds, then the command
    local status=0
    timeout --kill-after="$grace" "$@" &
    job=$!
    wait "$job" || status=$?
    job=""
    return "$status"
}
# Whatever happens, what still goes on is stopped and this script's own cluster is taken down, with its volumes. A second stop
# signal does not break it off.
finish() {
    trap '' HUP INT TERM
    if [[ -n "$job" ]]; then
        kill "$job" 2>/dev/null || true
        wait "$job" 2>/dev/null || true
    fi
    timeout --kill-after=5 20 docker compose logs --no-color >"$out/cluster.log" 2>/dev/null || true
    local attempt
    for attempt in 1 2; do
        if timeout --kill-after=5 120 docker compose down -v >/dev/null 2>&1; then
            return
        fi
        echo "economy bots: the cluster could not be taken down (attempt $attempt)" >&2
    done
    echo "economy bots: it may still run: docker compose -p $COMPOSE_PROJECT_NAME down -v" >&2
}
trap finish EXIT
trap 'exit 129' HUP
trap 'exit 130' INT
trap 'exit 143' TERM

# One bounded read of a service's log; a here-string tests it, so no closed pipe can kill docker and fake a missing line.
log_of() {
    timeout 10 docker compose logs --no-color "$1" 2>/dev/null || true
}
# Every cell server registered with the world module, and the gateway listening, as in tools/bot-check.sh.
ready() {
    local server log
    log="$(log_of servicehost)"
    for server in 1 2; do
        grep -q "cell server $server registered" <<<"$log" || return 1
    done
    log="$(log_of gateway)"
    grep -q "listening on udp" <<<"$log"
}
started=0
if run_within 600 docker compose up -d --quiet-pull; then
    for (( second = 0; second < 90; second++ )); do
        if ready; then
            started=1
            break
        fi
        sleep 1
    done
fi
if [[ "$started" != 1 ]]; then
    echo "economy bots: the servers did not start"
    timeout 10 docker compose logs --no-color --tail 20 || true
    exit 2
fi
echo "economy bots: the servers are up after $((SECONDS - began)) s; $count at the outpost"

# The bots end by themselves, and the bot program has a ceiling of its own (--seconds): the limit here is for one that hangs.
limit="${ECONOMY_LIMIT:-1600}"
status=0
faults=() # what went wrong, for the page
run_within "$limit" dotnet bot/Gametest.Bot.dll --address "${ECONOMY_GATEWAY:-127.0.0.1}" --trade silo --count "$count" \
    --day 1 --diary "$diary" || status=$?
case "$status" in
    0) ;;
    3)
        echo "economy bots: every ending was written, but the bot program found that more was sent than the trades sent; its words are above"
        faults+=(--fault sent-past)
        ;;
    124)
        echo "economy bots: the bot program had not ended after $limit s, and was stopped"
        status=1
        ;;
    137)
        echo "economy bots: the bot program was killed; its limit is $limit s, and $grace s more to stop by itself"
        status=1
        ;;
    *)
        echo "economy bots: the bot program ended with $status, and not as it should; its words are above"
        status=1
        ;;
esac
[[ "$status" != 1 ]] || faults+=(--fault stopped)

ask() { # one question to this run's own database
    timeout 10 docker compose exec -T postgres psql -U gametest -d gametest -h 127.0.0.1 -p 55432 -v ON_ERROR_STOP=1 -qAtc "$1"
}
# What the bots pressed last may still be on its way: the ledger is read once a second until it has been alike for 3 s.
ledger_stands_still() {
    local second before="" now still=0
    for (( second = 0; second < 30; second++ )); do
        now="$(ask 'SELECT count(*) FROM ledger_transfers' 2>/dev/null || true)"
        if [[ -n "$now" && "$now" == "$before" ]]; then
            still=$((still + 1))
        else
            still=0
        fi
        if (( still >= 3 )); then
            echo "economy bots: the ledger stands still at $now transfers"
            return 0
        fi
        before="$now"
        sleep 1
    done
    return 1
}
if ! ledger_stands_still; then
    echo "economy bots: the ledger did not stand still in 30 s, or could not be read"
    faults+=(--fault not-still)
    [[ "$status" != 0 ]] || status=1
fi

echo "economy bots: the diary ($diary)"
cat "$diary"

# The first player's with a cell, or another's when no player has one, as LedgerRows.WithACellTaken takes it for missing.html.
if [[ "${TAMPER:-}" == 1 ]]; then
    robbed="$(ask "UPDATE ledger_balances SET balance = balance - 1000 WHERE asset = 'cells' AND account = (SELECT account FROM ledger_balances WHERE asset = 'cells' AND balance >= 1000 AND account NOT LIKE 'source:%' AND account NOT LIKE 'sink:%' ORDER BY account NOT LIKE 'player:%', account COLLATE \"C\" LIMIT 1) RETURNING account")" || robbed=""
    if [[ -n "$robbed" ]]; then
        echo "economy bots: TAMPER=1: 1000 Wh were taken from the stored balance of $robbed"
        faults+=(--tampered)
    else
        echo "economy bots: TAMPER=1: nothing could be taken from any stored balance, so the run shows nothing"
        faults+=(--fault nothing-taken)
        status=1
    fi
fi

# Here, and not after the end: with the cluster goes its database.
judge=0
judged=(--registry "Host=127.0.0.1;Port=55432;Username=gametest;Database=gametest;GSS Encryption Mode=Disable" --page "$out" --diary "$diary")
[[ "$count" == 2 ]] || judged+=(--alone)
judged+=("${faults[@]}")
run_within 60 dotnet botcheck/Gametest.BotCheck.dll "${judged[@]}" || judge=$?
if [[ "$judge" -le 1 && -s "$out/page.html" && -s "$out/page.txt" ]]; then
    echo "economy bots: the page ($out/page.html), and what it says:"
    cat "$out/page.txt"
else
    echo "economy bots: no page could be made of the evening (the program ended with $judge)"
    rm -f -- "$out/page.html" "$out/page.txt" "$out/verdict.txt" "$out/missing.html"
    judge=1
fi
[[ "$status" != 0 ]] || status="$judge"
echo "economy bots: took $((SECONDS - began)) s, and is $([[ "$status" == 0 ]] && echo green || echo red)"
exit "$status"

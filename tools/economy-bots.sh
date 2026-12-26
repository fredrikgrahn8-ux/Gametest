#!/usr/bin/env bash
# Two bots with a trade play one evening on an unpacked cluster (the cluster-linux artifact, or tools/publish-cluster.sh's
# output), from the order on the board to the pay, through the gateway as people do:
# tools/economy-bots.sh <cluster-dir> [--alone] [--days n] [--out dir]
#   --alone   one bot, which comes to the lift and finds that it takes two
#   --days    how many evenings; more than one needs the daily order, which the game does not have yet
#   --out     where the diary and the servers' log go (<cluster-dir>/economy without it)
# It starts the cluster with Docker Compose in a project of its own, with the untouched preset expedition and no trial
# changes in the ledger, lets the bots play until each has an ending, waits until the ledger has stood still for 3 s (at
# most 30 s), and prints the bots' diary. An evening takes about 10 minutes. Needs dotnet 10 on the host.
#
# It takes its cluster down in every case but its own violent death (SIGKILL), and no other cluster. It does not start while
# another of the game runs or is on its way up or down (a gateway, a NATS or a PostgreSQL of Compose), while one of the ports
# they share is taken (4222, 55432, 7777), or while another run of this script goes on: that one holds a lock in
# $XDG_RUNTIME_DIR, or in /tmp when the variable is empty, where only runs without the variable see each other's. The owner's own
# start takes no such lock: for the few seconds between the look here and the start of NATS the two can still meet.
#
# Exit code: 0 when the bots wrote every ending, however they ended (nothing judges the evening yet); 1 when the bot program
# did not; 2 when nothing was played: bad arguments, another cluster, or servers that did not start; 3 when every ending was
# written, but more went out on the bots' connections than their trades sent.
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
for need in compose.yml presets/expedition.json bot/Gametest.Bot.dll; do
    if [[ ! -f "$dir/$need" ]]; then
        echo "economy bots: $dir has no $need; publish the cluster first with tools/publish-cluster.sh" >&2
        exit 2
    fi
done

refuse() { # why nothing is started
    echo "economy bots: $1" >&2
    exit 2
}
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
began=$SECONDS
# What an evening before left is kept beside the new, under the time it was last written.
for name in diary.jsonl cluster.log; do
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
run_within "$limit" dotnet bot/Gametest.Bot.dll --address "${ECONOMY_GATEWAY:-127.0.0.1}" --trade silo --count "$count" \
    --day 1 --diary "$diary" || status=$?
case "$status" in
    0) ;;
    3) echo "economy bots: every ending was written, but the bot program found that more was sent than the trades sent; its words are above" ;;
    124)
        echo "economy bots: the bot program had not ended after $limit s, and was stopped"
        status=1
        ;;
    137)
        echo "economy bots: the bot program was killed; its limit is $limit s, and $grace s more to stop by itself"
        status=1
        ;;
    *)
        echo "economy bots: the bot program ended with $status before every ending was written; its words are above"
        status=1
        ;;
esac

# What the bots pressed last may still be on its way: the ledger is read once a second until it has been alike for 3 s.
ledger_stands_still() {
    local second before="" now still=0
    for (( second = 0; second < 30; second++ )); do
        now="$(timeout 10 docker compose exec -T postgres psql -U gametest -d gametest -h 127.0.0.1 -p 55432 -Atc 'SELECT count(*) FROM ledger_transfers' 2>/dev/null || true)"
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
fi

echo "economy bots: the diary ($diary)"
cat "$diary"
echo "economy bots: took $((SECONDS - began)) s; nothing judges the evening yet"
exit "$status"

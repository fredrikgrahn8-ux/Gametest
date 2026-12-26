#!/usr/bin/env bash
# Two bots with a trade play one evening on an unpacked cluster (the cluster-linux artifact, or tools/publish-cluster.sh's
# output), from the order on the board to the pay, through the gateway as people do:
# tools/economy-bots.sh <cluster-dir> [--alone] [--days n] [--out dir]
#   --alone   one bot, which comes to the lift and finds that it takes two
#   --days    how many evenings; more than one needs the daily order, which the game does not have yet
#   --out     where the diary and the servers' log go (<cluster-dir>/economy without it)
# It starts the cluster with Docker Compose in a project of its own, with the untouched preset expedition and no trial
# changes in the ledger, lets the bots play until each has an ending, waits until the ledger has stood still for 3 s (at
# most 30 s), and prints the bots' diary. It takes its cluster down in every case, and no other: it refuses to start while
# another cluster of the game runs. An evening takes about 10 minutes. Needs dotnet 10 on the host.
# Exit code: 0 when the bots wrote every ending, however they ended (nothing judges the evening yet); 1 when the bot program
# did not; 2 when nothing was played: bad arguments, another cluster, or servers that did not start.
# The gateway is the published cluster's, unless ECONOMY_GATEWAY says otherwise. tools/economy-bots.test.sh tests it.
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
# Any running cluster of the game has a gateway (the ports are the host's, so two never fit), whoever started it.
if ! running="$(timeout 10 docker ps --filter label=com.docker.compose.service=gateway --format '{{.Label "com.docker.compose.project"}}')"; then
    echo "economy bots: Docker does not say what runs on this machine, so nothing is started" >&2
    exit 2
fi
if [[ -n "$running" ]]; then
    echo "economy bots: busy: a cluster is already running on this machine (project $(sort -u <<<"$running" | paste -sd' ' -)); wait until it has stopped" >&2
    exit 2
fi

dir="$(cd "$dir" && pwd)"
out="${out:-$dir/economy}"
mkdir -p "$out"
out="$(cd "$out" && pwd)"
diary="$out/diary.jsonl"

cd "$dir"
export COMPOSE_FILE=compose.yml COMPOSE_PROJECT_NAME="gametest-economy-$$" PRESET=expedition
unset LEDGER_TRIAL
began=$SECONDS
: >"$diary"
bot=""
# Whatever happens, a bot run still going is stopped and this script's own cluster is taken down, with its volumes.
finish() {
    if [[ -n "$bot" ]] && kill -0 "$bot" 2>/dev/null; then
        kill "$bot" 2>/dev/null || true
    fi
    docker compose logs --no-color >"$out/cluster.log" 2>/dev/null || true
    docker compose down -v >/dev/null 2>&1 || true
}
trap finish EXIT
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
if docker compose up -d --quiet-pull; then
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
    docker compose logs --no-color --tail 20 || true
    exit 2
fi
echo "economy bots: the servers are up after $((SECONDS - began)) s; $count at the outpost"

# The bots end by themselves; the ceiling is the bot program's own (--seconds), and the limit here only ends one that hangs.
status=0
timeout --signal=INT 1600 dotnet bot/Gametest.Bot.dll --address "${ECONOMY_GATEWAY:-127.0.0.1}" --trade silo --count "$count" \
    --day 1 --diary "$diary" &
bot=$!
wait "$bot" || status=$?
bot=""
if [[ "$status" != 0 ]]; then
    echo "economy bots: the bot program ended with $status before every ending was written"
    status=1
fi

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

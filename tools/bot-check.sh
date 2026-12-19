#!/usr/bin/env bash
# The bot check on an unpacked cluster (the cluster-linux artifact, or tools/publish-cluster.sh's output):
# tools/bot-check.sh <cluster-dir>
# Starts the cluster with Docker Compose, sends 30 bots walking for 60 s, freezes cellserver-1 for 8 s from 20 s in so
# that it is replaced, lets the bots end, counts the cell moves in the service host's log, and runs the bot check. It
# prints the cluster's last log lines when red, and takes the cluster down in every case. Needs dotnet 10 on the host.
# FORM=full runs the full form instead (compose.full.yml: three cell servers meeting at a corner, every module a program
# of its own, the bots walking round the corner); the verdict is the same code. The cluster runs the preset bots-crates
# (bots-crates-corner in the full form): a crate at each even bot's place, which the bots pick up, give and put down.
# The gateway's address and the registry's connection string are the published cluster's, unless
# BOT_CHECK_GATEWAY and BOT_CHECK_REGISTRY say otherwise. The floors are read from thresholds/bot-check.json, if there.
set -euo pipefail

if [[ $# -ne 1 ]]; then
    echo "usage: bot-check.sh <cluster-dir>" >&2
    exit 1
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dir="$(cd "$1" && pwd)"
form="${FORM:-small}"
if [[ "$form" != "small" ]] && [[ "$form" != "full" ]]; then
    echo "FORM must be small or full, but it is '$form'" >&2
    exit 1
fi
compose_file="compose.yml"
if [[ "$form" = "full" ]]; then
    compose_file="compose.full.yml"
fi
for need in "$compose_file" bot/Gametest.Bot.dll botcheck/Gametest.BotCheck.dll; do
    if [[ ! -f "$dir/$need" ]]; then
        echo "$dir has no $need; publish the cluster first with tools/publish-cluster.sh" >&2
        exit 1
    fi
done

gateway="${BOT_CHECK_GATEWAY:-127.0.0.1}"
registry="${BOT_CHECK_REGISTRY:-Host=127.0.0.1;Port=55432;Username=gametest;Database=gametest;GSS Encryption Mode=Disable}"
bots=30
seconds=60
freeze_after=20
freeze_for=8

cd "$dir"
# One compose file for every docker compose call below; the service that logs the world module's lines is named here.
export COMPOSE_FILE="$compose_file"
world_service=servicehost
servers=(1 2)
services=()
walk=()
# The world module's preset (the compose files pass PRESET on): the border's, with the bots' crates.
export PRESET=bots-crates
if [[ "$form" = "full" ]]; then
    export PRESET=bots-crates-corner
    world_service=module-world
    servers=(1 2 3)
    services=(npc-strategy economy contracts structures delta social saving accounts shuttles)
    walk=(--walk corner)
    echo "bot check: the full form"
fi
began=$SECONDS
records="$(mktemp)"
bot=""
paused=0
# Whatever happens, the frozen server is woken, a bot run still going is stopped, and the cluster is taken down.
finish() {
    if [[ "$paused" == 1 ]]; then
        docker compose unpause cellserver-1 >/dev/null 2>&1 || true
    fi
    if [[ -n "$bot" ]] && kill -0 "$bot" 2>/dev/null; then
        kill "$bot" 2>/dev/null || true
    fi
    docker compose down >/dev/null 2>&1 || true
    rm -f "$records"
}
trap finish EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

# The cell servers book trial changes for their members (passed on by the compose files).
export LEDGER_TRIAL=1
docker compose up -d --quiet-pull
# As at the smoke run's start: every cell server registered with the world module, and the gateway listening.
# One bounded read of a service's log; a here-string tests it, so no closed pipe can kill docker and fake a missing line.
log_of() {
    timeout 10 docker compose logs --no-color "$1" 2>/dev/null || true
}
ready() {
    local server service log
    log="$(log_of "$world_service")"
    for server in "${servers[@]}"; do
        grep -q "cell server $server registered" <<<"$log" || return 1
    done
    log="$(log_of gateway)"
    grep -q "listening on udp" <<<"$log" || return 1
    # The full form: every service program has answered its one call over NATS.
    for service in ${services[@]+"${services[@]}"}; do
        (( SECONDS - start < 90 )) || return 1
        log="$(log_of "module-$service")"
        grep -q "every service answered: $service" <<<"$log" || return 1
    done
}
start=$SECONDS
until ready; do
    if (( SECONDS - start >= 90 )); then
        echo "bot check: red: the cluster did not start within 90 s"
        for service in ${services[@]+"${services[@]}"}; do
            log="$(log_of "module-$service")"
            if ! grep -q "every service answered: $service" <<<"$log"; then
                echo "bot check: red: module-$service did not log that its service answered"
            fi
        done
        docker compose logs --no-color --tail 20
        exit 1
    fi
    sleep 1
done

# The bots end on their own after their run and write their records then; the limit only ends a run that hangs.
timeout --signal=INT $((seconds + 60)) dotnet "$dir/bot/Gametest.Bot.dll" \
    --address "$gateway" --count "$bots" --seconds "$seconds" --report "$records" --cheat 1 --crates yes ${walk[@]+"${walk[@]}"} &
bot=$!

sleep "$freeze_after"
echo "bot check: freezing cellserver-1 for $freeze_for s"
docker compose pause cellserver-1 >/dev/null
paused=1
sleep "$freeze_for"
docker compose unpause cellserver-1 >/dev/null
paused=0

bot_status=0
wait "$bot" || bot_status=$?
bot=""

status=0
if [[ "$bot_status" != 0 ]]; then
    echo "bot check: red: the bots' run ended with $bot_status"
    status=1
fi
if ! docker compose logs "$world_service" | grep "cell server 1 is silent" >/dev/null; then
    echo "bot check: red: cellserver-1 was not replaced while it was frozen"
    status=1
fi
if [[ "$form" = "full" ]]; then
    # Which survivor took the silent server's cells.
    docker compose logs --no-color "$world_service" | grep "is silent; its cells go to" | sed 's/^[^|]*| */bot check: /' || true
fi

# The cell manager's moves and drifts, as the service host logs them (ManagedChange.Describe).
moves="$(docker compose logs --no-color "$world_service" | grep -cE 'moved cell |drifts back to cell server ' || true)"
check_status=0
dotnet "$dir/botcheck/Gametest.BotCheck.dll" --registry "$registry" --bots "$records" --cell-moves "$moves" \
    --floors "$root/thresholds/bot-check.json" || check_status=$?
if [[ "$check_status" != 0 ]]; then
    status=1
fi

if [[ "$status" != 0 ]]; then
    echo "bot check: the cluster's last log lines"
    docker compose logs --no-color --tail 15
fi
echo "bot check: took $((SECONDS - began)) s"
exit "$status"

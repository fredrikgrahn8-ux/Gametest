#!/usr/bin/env bash
# The bot check on an unpacked cluster (the cluster-linux artifact, or tools/publish-cluster.sh's output):
# tools/bot-check.sh <cluster-dir>
# Starts the cluster with Docker Compose and sends 30 bots walking for 60 s. It freezes cellserver-1 for 8 s from 20 s in
# so that it is replaced, and kills cellserver-2 with SIGKILL at 34 s in, once cellserver-1 has registered again after
# its freeze (not after 38 s), and starts it again 8 s later, so that its cells go to a survivor that loads its players'
# last save. It lets the bots end, counts the cell moves in the service host's log, prints who took the silent servers'
# cells and the load of the killed server's save, and runs the bot check. Woken after it was replaced, cellserver-1 must
# log that it stops, and the bot check reads what it sent after its freeze (measurement 5: nothing booked, no save
# taken, at least one booking sent and refused); red when it did not stop. The stop is read before the bot check runs,
# which is told so with --frozen-stopped: a server that stopped on the world's verdict before it sent a booking is not
# red for sending nothing. It prints the cluster's last log lines when
# red, and takes the cluster down in every case. Needs dotnet 10 on the host.
# RESTART_ECONOMY=1 (full form only) also restarts module-economy at 12 s in, and is red when its ledger kept no
# transfers over the restart.
# FORM=full runs the full form instead (compose.full.yml: three cell servers meeting at a corner, every module a program
# of its own, the bots walking round the corner); the verdict is the same code. The cluster runs the preset bots-crates
# (bots-crates-corner in the full form): a crate at each even bot's place, which the bots pick up, give and put down.
# FORM=town runs the small cluster with the preset bots-town instead: 12 bots in the outpost, most at the counter or the
# bank, which sell ore, hand cells in and take them out before they walk over the border beside it. It is red with
# fewer than 6 deals booked, and has none of the floors in thresholds/.
# FORM=distress is FORM=town with the preset bots-distress and four bots more, out in the free land: two of them shoot the
# other two down. Those who are down call for help and wake in the outpost, while their cell server is killed; the two who
# shot empty the backpacks that lie there. It is also red with fewer than 2 backpacks left, or emptied.
# FORM=logout runs the small cluster with the preset bots-log-out, in which a body outlives its window (step E6): 20 bots in and
# beside the outpost, each with a key of its own, and one that cheats. Each of the 20 breaks its line once without a word, 20 to
# 60 s in, and comes back 2 to 50 s later. It is red when one does not come back, or comes elsewhere than where it was (the two
# that are shot down may come in the outpost), and with fewer than 2 backpacks left, or emptied. No server is killed, and
# cellserver-1 is frozen only with FREEZE=1 (30 s in, while lines are breaking).
# The gateway's address and the registry's connection string are the published cluster's, unless
# BOT_CHECK_GATEWAY and BOT_CHECK_REGISTRY say otherwise. The floors are read from thresholds/bot-check.json, if there.
# When a check of this script is red but the bot check program's own verdict is green, the last verdict line is still
# red: "bot check: red: the script's checks above failed". tools/bot-check.test.sh tests the two helpers below,
# what is said of a cluster that does not start, and that none is started beside another.
set -euo pipefail

# Whether cellserver-1's log since $1 (the freeze) says "it stops". Read up to three times, 2 s apart, each read bounded
# (BOT_CHECK_LOG_READ_SECONDS, 10 s); a log read fine without the line stays red. When red, prints the red line and,
# when the last read itself failed, why.
woken_server_stopped() {
    local since="$1" bound="${BOT_CHECK_LOG_READ_SECONDS:-10}" attempt log read_status reason="" err
    err="$(mktemp)"
    for attempt in 1 2 3; do
        read_status=0
        log="$(timeout "$bound" docker compose logs --no-color --since "$since" cellserver-1 2>"$err")" || read_status=$?
        if grep -q "it stops" <<<"$log"; then
            rm -f "$err"
            return 0
        fi
        if [[ "$read_status" == 124 ]]; then
            reason="it timed out after $bound s"
        elif [[ "$read_status" != 0 ]]; then
            reason="exit $read_status: $(tr '\n' ' ' <"$err" | sed 's/ *$//')"
        else
            reason=""
        fi
        if [[ "$attempt" != 3 ]]; then
            sleep 2
        fi
    done
    rm -f "$err"
    echo "bot check: red: cellserver-1 did not stop after it woke"
    if [[ -n "$reason" ]]; then
        echo "bot check: the log read of cellserver-1 failed: $reason"
    fi
    return 1
}

# The last verdict line when a check of this script failed ($1, the script's status, not 0) but the bot check program
# was green ($2, its exit status, 0): otherwise its "bot check: green" would be the last.
script_checks_verdict() {
    if [[ "$1" != 0 ]] && [[ "$2" == 0 ]]; then
        echo "bot check: red: the script's checks above failed"
    fi
}

# Sourced (by tools/bot-check.test.sh): the helpers only.
if [[ "${BASH_SOURCE[0]}" != "$0" ]]; then
    return 0
fi

if [[ $# -ne 1 ]]; then
    echo "usage: bot-check.sh <cluster-dir>" >&2
    exit 1
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
dir="$(cd "$1" && pwd)"
form="${FORM:-small}"
if [[ "$form" != "small" ]] && [[ "$form" != "full" ]] && [[ "$form" != "town" ]] && [[ "$form" != "distress" ]] && [[ "$form" != "logout" ]]; then
    echo "FORM must be small, full, town, distress or logout, but it is '$form'" >&2
    exit 1
fi
restart_economy="${RESTART_ECONOMY:-0}"
if [[ "$restart_economy" != 0 ]] && [[ "$restart_economy" != 1 ]]; then
    echo "RESTART_ECONOMY must be 0 or 1, but it is '$restart_economy'" >&2
    exit 1
fi
if [[ "$restart_economy" = 1 ]] && [[ "$form" != "full" ]]; then
    echo "RESTART_ECONOMY needs FORM=full" >&2
    exit 1
fi
# Whether cellserver-1 is frozen and whether cellserver-2 is killed: both, in every form but logout.
freezes=1
kills=1
if [[ "$form" = "logout" ]]; then
    freezes="${FREEZE:-0}"
    kills=0
fi
if [[ "$freezes" != 0 ]] && [[ "$freezes" != 1 ]]; then
    echo "FREEZE must be 0 or 1, but it is '$freezes'" >&2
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

# NATS and the database are on the host's own ports. With one of them taken the cell servers here would join the other cluster.
taken="$(ss -Hltn | awk '$4 ~ /:(4222|15432)$/ { sub(/.*:/, "", $4); print $4 }' | sort -u | paste -sd' ')"
if [[ -n "$taken" ]]; then
    echo "bot check: port $taken is taken: another cluster runs on this machine, so none is started" >&2
    exit 1
fi

gateway="${BOT_CHECK_GATEWAY:-127.0.0.1}"
registry="${BOT_CHECK_REGISTRY:-Host=127.0.0.1;Port=15432;Username=gametest;Database=gametest;GSS Encryption Mode=Disable}"
bots=30
seconds=60
freeze_after=20
freeze_for=8
# The kill of cellserver-2: not before 34 s into the bots' run, once cellserver-1 is back, and not after 38 s; it is
# started again 8 s after the kill. The economy's restart, when asked for, comes at 12 s.
kill_after=34
kill_latest=38
kill_for=8
restart_economy_after=12

cd "$dir"
# One compose file and one project of its own (so two bot checks never take each other down) for every docker compose
# call below; the service that logs the world module's lines is named here.
export COMPOSE_FILE="$compose_file"
export COMPOSE_PROJECT_NAME="gametest-botcheck-$$"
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
floors=(--floors "$root/thresholds/bot-check.json")
if [[ "$form" = "town" ]]; then
    export PRESET=bots-town
    bots=12
    walk=(--walk town)
    # The floors are of 30 bots at the border; here it is the deals that must be there, of each kind the bots do.
    floors=(--deals-of-each-at-least 3)
    echo "bot check: in the outpost"
fi
if [[ "$form" = "distress" ]]; then
    export PRESET=bots-distress
    bots=16
    walk=(--walk town)
    floors=(--deals-of-each-at-least 3 --backpacks-at-least 2)
    echo "bot check: in the outpost, with two that fall"
fi
if [[ "$form" = "logout" ]]; then
    export PRESET=bots-log-out
    bots=21
    # The last line breaks after 60 s, and that bot is back within 50.
    seconds=130
    freeze_after=30
    walk=(--walk town --breaks yes)
    floors=(--deals-of-each-at-least 3 --backpacks-at-least 2)
    echo "bot check: in the outpost, with lines that break"
fi
began=$SECONDS
records="$(mktemp)"
bot=""
paused=0
killed=0
# Whatever happens, the frozen server is woken, the killed one started again, a bot run still going is stopped, and the
# cluster is taken down.
finish() {
    if [[ "$paused" == 1 ]]; then
        docker compose unpause cellserver-1 >/dev/null 2>&1 || true
    fi
    if [[ "$killed" == 1 ]]; then
        docker compose start cellserver-2 >/dev/null 2>&1 || true
        killed=0
    fi
    if [[ -n "$bot" ]] && kill -0 "$bot" 2>/dev/null; then
        kill "$bot" 2>/dev/null || true
    fi
    # With its volumes, so a bot check that ends any way leaves no database behind.
    docker compose down -v >/dev/null 2>&1 || true
    rm -f "$records"
}
trap finish EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

# The cell servers book trial changes for their members (passed on by the compose files).
export LEDGER_TRIAL=1
if ! docker compose up -d --quiet-pull; then
    echo "bot check: red: the cluster did not start"
    timeout 30 docker compose logs --no-color --tail 20 || true
    exit 1
fi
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

status=0
# The container of a service, or nothing (and red) when Compose has none, so that an empty answer never reaches docker.
container_of() {
    local id
    id="$(docker compose ps -q "$1")"
    if [[ -z "$id" ]]; then
        echo "bot check: red: Compose has no container for $1" >&2
        return 1
    fi
    echo "$id"
}
# How many times the world module has logged cellserver-1's registration (the start, and again after its freeze).
registrations_of_one() {
    local log
    log="$(log_of "$world_service")"
    grep -c "cell server 1 registered" <<<"$log" || true
}

# The bots end on their own after their run and write their records then; the limit only ends a run that hangs.
timeout --signal=INT $((seconds + 60)) dotnet "$dir/bot/Gametest.Bot.dll" \
    --address "$gateway" --count "$bots" --seconds "$seconds" --report "$records" --cheat 1 --crates yes ${walk[@]+"${walk[@]}"} &
bot=$!
launched=$SECONDS

if [[ "$freezes" = 1 ]]; then
    if [[ "$restart_economy" = 1 ]]; then
        sleep "$restart_economy_after"
        echo "bot check: restarting module-economy"
        docker compose restart module-economy >/dev/null
        rest=$((freeze_after - (SECONDS - launched)))
        if (( rest > 0 )); then
            sleep "$rest"
        fi
    else
        sleep "$freeze_after"
    fi
    echo "bot check: freezing cellserver-1 for $freeze_for s"
    frozen_at="$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)"
    docker compose pause cellserver-1 >/dev/null
    paused=1
    sleep "$freeze_for"
    docker compose unpause cellserver-1 >/dev/null
    paused=0
fi

if [[ "$kills" = 1 ]]; then
    # Wait for cellserver-1 to register again after its freeze and for the kill's time; past the latest, nothing is killed.
    again=0
    while true; do
        if (( $(registrations_of_one) >= 2 )); then
            again=1
            if (( SECONDS - launched >= kill_after )); then
                break
            fi
        elif (( SECONDS - launched >= kill_latest )); then
            break
        fi
        sleep 0.5
    done
    if [[ "$again" != 1 ]]; then
        echo "bot check: red: cellserver-1 did not register again after its freeze, so nothing was killed"
        status=1
    elif cell2="$(container_of cellserver-2)"; then
        # The restart policy is no while it is down, so that only this script starts it again.
        docker update --restart no "$cell2" >/dev/null
        killed_at="$(date -u +%Y-%m-%dT%H:%M:%S.%3NZ)"
        echo "bot check: killing cellserver-2"
        killed=1
        docker compose kill -s KILL cellserver-2 >/dev/null
        sleep "$kill_for"
        echo "bot check: starting cellserver-2 again"
        docker compose start cellserver-2 >/dev/null
        killed=0
        if cell2="$(container_of cellserver-2)"; then
            docker update --restart on-failure "$cell2" >/dev/null
        else
            status=1
        fi
    else
        status=1
    fi
fi

bot_status=0
wait "$bot" || bot_status=$?
bot=""

if [[ "$bot_status" != 0 ]]; then
    echo "bot check: red: the bots' run ended with $bot_status"
    status=1
fi
if [[ "$freezes" = 1 ]] && ! docker compose logs "$world_service" | grep "cell server 1 is silent" >/dev/null; then
    echo "bot check: red: cellserver-1 was not replaced while it was frozen"
    status=1
fi
# Woken after it was replaced, cellserver-1 stops: its log since the freeze says so (woken_server_stopped). The bot
# check is told the stop with --frozen-stopped. The log is read from the freeze, not the unpause: on 20 December 2026
# the stop line was stamped 0.3 s before the unpause time this script had taken, and a read from the unpause missed
# it (why the stamp came first is not known). A frozen server writes nothing, and a server that has not been replaced
# never says "it stops", so reading from the freeze finds the same line and nothing else.
frozen_args=()
if [[ "$freezes" = 1 ]]; then
    frozen_args=(--frozen-server 1 --frozen-at "$frozen_at")
    if woken_server_stopped "$frozen_at"; then
        frozen_args+=(--frozen-stopped)
    else
        status=1
    fi
fi
if [[ -n "${killed_at:-}" ]]; then
    if ! docker compose logs "$world_service" | grep "cell server 2 is silent" >/dev/null; then
        echo "bot check: red: cellserver-2 was not replaced after it was killed"
        status=1
    fi
fi
# Which survivor took each silent server's cells.
docker compose logs --no-color "$world_service" | grep "is silent; its cells go to" | sed 's/^[^|]*| */bot check: /' || true
if [[ -n "${killed_at:-}" ]]; then
    # The cell server given the killed server's cells loads its players' last save.
    # Not cellserver-2 itself: its own load at start-up has no players and is not the taker's load.
    cell_servers=()
    for server in "${servers[@]}"; do
        if [[ "$server" != 2 ]]; then
            cell_servers+=("cellserver-$server")
        fi
    done
    loads="$(docker compose logs --no-color "${cell_servers[@]}" | grep "loads the save of cell server 2: [1-9]" \
        | sed 's/^[^|]*| */bot check: /' || true)"
    if [[ -z "$loads" ]]; then
        echo "bot check: red: the save of cell server 2 was not loaded"
        status=1
    else
        echo "$loads"
    fi
fi
if [[ "$restart_economy" = 1 ]]; then
    # The ledger logs what it kept at each start; the second start is the restart.
    second="$(docker compose logs --no-color module-economy | grep "ledger: in PostgreSQL" | sed -n 2p || true)"
    if [[ -z "$second" ]]; then
        echo "bot check: red: module-economy did not start its ledger again after its restart"
        status=1
    elif grep -q "ledger: in PostgreSQL, 0 transfers kept" <<<"$second"; then
        echo "bot check: red: the economy kept no transfers when it restarted"
        status=1
    fi
fi

# The cell manager's moves and drifts, as the service host logs them (ManagedChange.Describe).
moves="$(docker compose logs --no-color "$world_service" | grep -cE 'moved cell |drifts back to cell server ' || true)"
check_status=0
fault_args=()
if [[ -n "${killed_at:-}" ]]; then
    fault_args=(--fault killed --fault-server 2 --fault-at "$killed_at")
fi
dotnet "$dir/botcheck/Gametest.BotCheck.dll" --registry "$registry" --bots "$records" --cell-moves "$moves" \
    "${floors[@]}" "${fault_args[@]}" "${frozen_args[@]}" || check_status=$?
script_checks_verdict "$status" "$check_status"
if [[ "$check_status" != 0 ]]; then
    status=1
fi

if [[ "$status" != 0 ]]; then
    echo "bot check: the cluster's last log lines"
    docker compose logs --no-color --tail 15
fi
echo "bot check: took $((SECONDS - began)) s"
exit "$status"

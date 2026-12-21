#!/usr/bin/env bash
# The owner's own check of the saving service: kills one cell server of a running cluster with SIGKILL, starts it again,
# and prints what the cluster said about it:
# tools/kill-cell-server.sh <pull-request> <server> [seconds]
# The killed server's cells go to the other, which loads its players' last save and takes them up from it. The server is
# started again, empty, after the seconds (8 when not given). Start the cluster with tools/cluster.sh first; this script
# downloads nothing and touches nothing else.
set -euo pipefail

repo="fredrikgrahn8-ux/Gametest"

if [[ $# -lt 2 ]] || [[ $# -gt 3 ]]; then
    echo "usage: kill-cell-server.sh <pull-request> <server> [seconds]" >&2
    exit 1
fi
pr="$1"
server="$2"
seconds="${3:-8}"
if ! [[ "$server" =~ ^[0-9]+$ ]]; then
    echo "the server is a number (1 or 2, or up to 3 in the full form), not '$server'" >&2
    exit 1
fi
server=$((10#$server))
if ! [[ "$seconds" =~ ^[0-9]+$ ]]; then
    echo "the seconds are a whole number, not '$seconds'" >&2
    exit 1
fi

if ! command -v gh >/dev/null 2>&1; then
    echo "the GitHub command line tool (gh) is not installed; install it and run 'gh auth login'" >&2
    exit 1
fi
if ! gh auth status >/dev/null 2>&1; then
    echo "gh is not logged in; run 'gh auth login' first" >&2
    exit 1
fi

if ! sha="$(gh api "repos/$repo/pulls/$pr" --jq .head.sha 2>/dev/null)" || [[ -z "$sha" ]]; then
    echo "pull request #$pr was not found in $repo" >&2
    exit 1
fi

# A docker call that does not answer must not hang this script: the answer is in ps_out, a timeout ends the script.
ps_out=""
docker_ps() {
    local code=0
    ps_out="$(timeout 10 docker "$@" 2>/dev/null)" || code=$?
    if [[ "$code" == 124 ]]; then
        echo "Docker did not answer within 10 s; is Docker running? (try: docker ps)" >&2
        exit 1
    fi
    return "$code"
}

# The cluster that is running is the one used, even if the pull request has a newer commit by now: the projects docker
# runs are asked for their folder, and only those under the cluster cache count.
cache="$HOME/.cache/gametest/cluster"
# The frames cluster (draw-frames.sh) has a gateway too, in the project gametest-frames; it is not a play cluster.
running=()
docker_ps ps --filter label=com.docker.compose.service=gateway \
    --format '{{.Label "com.docker.compose.project"}} {{.Label "com.docker.compose.project.working_dir"}}' || true
while read -r project folder; do
    [[ "$project" == "gametest-frames" ]] && continue
    [[ "$folder" == "$cache/"* ]] && running+=("$folder")
done < <(sort -u <<<"$ps_out")
if [[ ${#running[@]} -eq 0 ]]; then
    echo "no cluster is running; start it with: tools/cluster.sh $pr" >&2
    exit 1
fi
if [[ ${#running[@]} -gt 1 ]]; then
    echo "more than one cluster is running, so none was touched:" >&2
    for folder in "${running[@]}"; do
        echo "  commit $(basename "$folder" | cut -c1-7) ($folder)" >&2
    done
    echo "stop the ones you do not mean (tools/cluster.sh stops its own), then run this again" >&2
    exit 1
fi
dir="${running[0]}"
running_sha="$(basename "$dir")"
if [[ "$running_sha" != "$sha" ]]; then
    echo "the running cluster is commit ${running_sha:0:7}; the pull request is now at ${sha:0:7}"
fi
if [[ ! -f "$dir/compose.yml" ]]; then
    echo "the running cluster's folder $dir has no compose.yml; stop it and start it again with: tools/cluster.sh $pr" >&2
    exit 1
fi

cd "$dir"
# The two forms of the cluster: the small one has servicehost and cell servers 1 and 2, the full one has the world and
# saving modules and cell servers 1 to 3. The services of the running project say which it is.
# -a: a cell server that is already down is still one of the cluster's services.
docker_ps compose ps -a --services || true
services="$ps_out"
if grep -qx 'module-world' <<<"$services"; then
    log_services="module-world module-saving"
else
    log_services="servicehost"
    if [[ "$server" -gt 2 ]]; then
        echo "the small form has cell servers 1 and 2, not $server; start the full form for cell server 3: FORM=full tools/cluster.sh $pr" >&2
        exit 1
    fi
fi
cell_services="$(grep -E '^cellserver-[0-9]+$' <<<"$services" | sort | tr '\n' ' ')"
[[ -n "$cell_services" ]] || cell_services="cellserver-1 cellserver-2"
if ! grep -qx "cellserver-$server" <<<"${cell_services// /$'\n'}"; then
    echo "the cluster has no cell server $server (it has: ${cell_services% })" >&2
    exit 1
fi
service="cellserver-$server"
# The container of the cell server, in id; an empty answer means the cluster is not running.
id=""
container_of() {
    docker_ps compose ps -q "$service" || true
    id="$ps_out"
    if [[ -z "$id" ]]; then
        echo "the cluster has no container for $service; is it running? start it with: tools/cluster.sh $pr" >&2
        return 1
    fi
}
container_of || exit 1

# Only what the cluster says from here on is printed, not the lines of an earlier kill.
since="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
killed=0
# If the script is stopped during the sleep, the cell server it killed is started again.
revive() {
    if [[ "$killed" == 1 ]]; then
        docker compose start "$service" >/dev/null 2>&1 || true
        docker update --restart on-failure "$id" >/dev/null 2>&1 || true
        killed=0
    fi
}
trap revive EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
# The restart policy is no while it is down, so that Docker does not start it again before this script does.
docker update --restart no "$id" >/dev/null
killed=1
docker compose kill -s KILL "$service"
echo "killed $service; starting it again in $seconds s"
sleep "$seconds"
docker compose start "$service"
killed=0
# What the cluster says after the restart is told apart from what it said after the kill (the save is loaded a few
# seconds after the kill, while the cells drift back and the silo follows only after the restart).
since_restart="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
docker update --restart on-failure "$id" >/dev/null
# Its cells drift back and the silo follows them (asked for 0.5 s after the move); the lines are waited for, up to
# KILL_WAIT_SECONDS (60 when not set) from the restart, not guessed at with a fixed sleep.
wait_seconds="${KILL_WAIT_SECONDS:-60}"
echo "$service started again; waiting up to $wait_seconds s for what the cluster says"

# A preset with a silo also has to load, or find nothing to load of, the silo. PRESET is set on the world container
# (servicehost or module-world), not on a cell server.
silo=0
docker_ps compose ps -q "${log_services%% *}" || true
world_id="$ps_out"
preset=""
if [[ -n "$world_id" ]]; then
    preset="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' "$world_id" 2>/dev/null | sed -n 's/^PRESET=//p' | head -n 1)" || preset=""
fi
preset_file="presets/$(basename "${preset:-none}")"
if [[ -f "$preset_file" ]] && grep -Eq '"silo"[[:space:]]*:[[:space:]]*true' "$preset_file"; then
    silo=1
fi

cluster_logs() {
    docker compose logs --no-color --since "$1" $log_services gateway $cell_services 2>/dev/null || true
}
save_seen=0
drift_seen=0
silo_seen=1
[[ "$silo" == 1 ]] && silo_seen=0
read_logs() {
    logs="$(cluster_logs "$since")"
    after="$(cluster_logs "$since_restart")"
    grep -q "loads the save of cell server $server" <<<"$logs" && save_seen=1
    grep -q "drifts back to cell server $server" <<<"$after" && drift_seen=1
    if [[ "$silo" == 1 ]] && grep -Eq 'loads the silo of cell server|the silo moved here has no save' <<<"$after"; then
        silo_seen=1
    fi
    return 0
}
started="$(date +%s)"
while :; do
    read_logs
    [[ "$save_seen" == 1 && "$drift_seen" == 1 && "$silo_seen" == 1 ]] && break
    (( $(date +%s) - started >= wait_seconds )) && break
    sleep 1
done
# A line that came in the last second, or while a slow docker answered, is read before the verdict.
[[ "$save_seen" == 1 && "$drift_seen" == 1 && "$silo_seen" == 1 ]] || read_logs

grep -E 'silent|asks for the save|loads the save|loads the silo|loads the lock|load the silo|took up|registered|drifts back|forgets the silo|asks for the silo|moved here' <<<"$logs" || true
if [[ "$save_seen" == 1 && "$drift_seen" == 1 && "$silo_seen" == 1 ]]; then
    if [[ "$silo" == 1 ]]; then
        echo "seen: the save was loaded, the cells drifted back and the silo with them"
    else
        echo "seen: the save was loaded and the cells drifted back"
    fi
    exit 0
fi
if [[ "$save_seen" == 0 ]]; then
    echo "NOT seen within $wait_seconds s: nothing loaded the save of cell server $server; the lines above are what the cluster said: paste them into the pull request"
elif [[ "$drift_seen" == 0 ]]; then
    echo "NOT seen within $wait_seconds s: the cells did not drift back to cell server $server; the lines above are what the cluster said: paste them into the pull request"
else
    echo "NOT seen within $wait_seconds s: nothing loaded the silo after cell server $server came back; the lines above are what the cluster said: paste them into the pull request"
fi
exit 1

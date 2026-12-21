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
if [[ "$server" != 1 ]] && [[ "$server" != 2 ]]; then
    echo "the server is 1 or 2, not '$server'" >&2
    exit 1
fi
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

# The cluster that is running is the one used, even if the pull request has a newer commit by now: the projects docker
# runs are asked for their folder, and only those under the cluster cache count.
cache="$HOME/.cache/gametest/cluster"
running=()
while IFS= read -r folder; do
    [[ "$folder" == "$cache/"* ]] && running+=("$folder")
done < <(docker ps --filter label=com.docker.compose.service=gateway \
    --format '{{.Label "com.docker.compose.project.working_dir"}}' 2>/dev/null | sort -u || true)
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
service="cellserver-$server"
# The container of the cell server; an empty answer means the cluster is not running.
container_of() {
    local id
    id="$(docker compose ps -q "$service")"
    if [[ -z "$id" ]]; then
        echo "the cluster has no container for $service; is it running? start it with: tools/cluster.sh $pr" >&2
        return 1
    fi
    echo "$id"
}
id="$(container_of)"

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
docker update --restart on-failure "$id" >/dev/null
# Its cells drift back and the silo follows them (asked for 0.5 s after the move); the lines are waited for, up to
# KILL_WAIT_SECONDS (60 when not set), not guessed at with a fixed sleep.
wait_seconds="${KILL_WAIT_SECONDS:-60}"
echo "$service started again; waiting up to $wait_seconds s for what the cluster says"

# A preset with a silo also has to load, or find nothing to load of, the silo.
silo=0
preset="$(docker inspect -f '{{range .Config.Env}}{{println .}}{{end}}' "$id" 2>/dev/null | sed -n 's/^PRESET=//p' | head -n 1)" || preset=""
preset_file="presets/$(basename "${preset:-none}")"
if [[ -f "$preset_file" ]] && grep -Eq '"silo"[[:space:]]*:[[:space:]]*true' "$preset_file"; then
    silo=1
fi

cluster_logs() {
    docker compose logs --no-color --since "$since" servicehost gateway cellserver-1 cellserver-2 2>/dev/null || true
}
save_seen=0
silo_seen=1
[[ "$silo" == 1 ]] && silo_seen=0
started="$(date +%s)"
while :; do
    logs="$(cluster_logs)"
    grep -q "loads the save of cell server $server" <<<"$logs" && save_seen=1
    if [[ "$silo" == 1 ]] && grep -Eq 'loads the silo of cell server|the silo moved here has no save' <<<"$logs"; then
        silo_seen=1
    fi
    [[ "$save_seen" == 1 && "$silo_seen" == 1 ]] && break
    (( $(date +%s) - started >= wait_seconds )) && break
    sleep 1
done

grep -E 'silent|asks for the save|loads the save|loads the silo|loads the lock|load the silo|took up|registered|drifts back|forgets the silo|asks for the silo|moved here' <<<"$logs" || true
if [[ "$save_seen" == 1 && "$silo_seen" == 1 ]]; then
    if [[ "$silo" == 1 ]]; then
        echo "seen: the save was loaded, and the silo with it"
    else
        echo "seen: the save was loaded"
    fi
    exit 0
fi
if [[ "$save_seen" == 0 ]]; then
    echo "NOT seen within $wait_seconds s: nothing loaded the save of cell server $server"
else
    echo "NOT seen within $wait_seconds s: nothing loaded the silo of cell server"
fi
exit 1

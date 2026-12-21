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

dir="$HOME/.cache/gametest/cluster/$sha"
if [[ ! -f "$dir/compose.yml" ]]; then
    echo "the cluster of pull request #$pr (commit ${sha:0:7}) is not here; start it first with: tools/cluster.sh $pr" >&2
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
# Long enough for its cells to drift back and the silo to follow them (asked for 0.5 s after the move).
echo "$service started again; waiting 20 s"
sleep 20

docker compose logs --no-color --since "$since" servicehost gateway cellserver-1 cellserver-2 \
    | grep -E 'silent|asks for the save|loads the save|loads the silo|loads the lock|load the silo|took up|registered|drifts back|forgets the silo|asks for the silo|moved here' || true

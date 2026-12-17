#!/usr/bin/env bash
# The owner's own check of the fencing number: freezes one cell server of a running cluster, wakes it again,
# and prints what the cluster said about it:
# tools/freeze-cell-server.sh <pull-request> <server> [seconds]
# Start the cluster with tools/cluster.sh first; this script downloads nothing and touches nothing else.
set -euo pipefail

repo="fredrikgrahn8-ux/Gametest"

if [[ $# -lt 2 ]] || [[ $# -gt 3 ]]; then
    echo "usage: freeze-cell-server.sh <pull-request> <server> [seconds]" >&2
    exit 1
fi
pr="$1"
server="$2"
seconds="${3:-10}"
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
# Only what the cluster says from here on is printed, not the lines of an earlier freeze.
since="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
echo "freezing cellserver-$server for $seconds s"
paused=0
# If the script is stopped during the sleep, the cell server it paused is woken again.
wake() {
    if [[ "$paused" == 1 ]]; then
        docker compose unpause "cellserver-$server" >/dev/null 2>&1 || true
        paused=0
    fi
}
trap wake EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
docker compose pause "cellserver-$server"
paused=1
sleep "$seconds"
docker compose unpause "cellserver-$server"
paused=0
echo "cellserver-$server woke up; waiting 5 s"
sleep 5

docker compose logs --no-color --since "$since" servicehost gateway cellserver-1 cellserver-2 \
    | grep -E 'fencing number|silent|moved|took up|replaced' || true

#!/usr/bin/env bash
# Starts the cluster of a pull request from CI's build:
# tools/cluster.sh <pull-request> [preset]
set -euo pipefail

repo="fredrikgrahn8-ux/Gametest"

if [[ $# -lt 1 ]] || [[ $# -gt 2 ]]; then
    echo "usage: cluster.sh <pull-request> [preset]" >&2
    exit 1
fi
pr="$1"
preset="${2:-across-the-border}"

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
    run="$(gh run list --repo "$repo" --workflow ci.yml --commit "$sha" --status success --limit 1 \
        --json databaseId --jq '.[0].databaseId' 2>/dev/null || true)"
    if [[ -z "$run" ]] || [[ "$run" = "null" ]]; then
        echo "pull request #$pr has no successful run of ci.yml for its head commit ${sha:0:7}; wait for CI to pass" >&2
        exit 1
    fi
    mkdir -p "$HOME/.cache/gametest/cluster"
    tmp="$(mktemp -d "$HOME/.cache/gametest/cluster/.download-XXXXXX")"
    trap 'rm -rf "$tmp"' EXIT
    if ! gh run download "$run" --repo "$repo" -n cluster-linux -D "$tmp"; then
        echo "the download of the cluster build of run $run failed" >&2
        exit 1
    fi
    if [[ ! -f "$tmp/compose.yml" ]]; then
        echo "the downloaded build of run $run has no compose.yml, so it is not a cluster build" >&2
        exit 1
    fi
    rm -rf "$dir"
    mv "$tmp" "$dir"
fi

address="$(hostname -I | awk '{print $1}')"
echo "cluster of pull request #$pr, commit ${sha:0:7}, on $address:7777"

cd "$dir"
status=0
# Without --abort-on-container-exit: a replaced cell server exits by design, and Compose brings it back.
# Ctrl+C still stops everything.
PRESET="$preset" docker compose up || status=$?
echo "the cluster has stopped; start it again with: tools/cluster.sh $pr $preset"
exit "$status"

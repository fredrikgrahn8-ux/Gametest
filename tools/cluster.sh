#!/usr/bin/env bash
# Starts the cluster of a pull request from CI's build:
# tools/cluster.sh <pull-request> [preset]
# FORM=full tools/cluster.sh <pull-request> starts the full form (three cell servers, every module a program of its own).
# FETCH_ONLY=1 tools/cluster.sh <pull-request> only fetches the build: it prints its folder and starts nothing.
# SHADOWS=direct tools/cluster.sh <pull-request> sends the cell servers' shadows direct over UDP, for measurement 7.
# WORLD=fjord tools/cluster.sh <pull-request> [preset] starts the kept world "fjord", or makes it (tools/kept-world.sh);
# WORLD_NEW=1 beside it puts the old one aside and begins a new one. Without a name every start is a new world.
set -euo pipefail

repo="fredrikgrahn8-ux/Gametest"

if [[ $# -lt 1 ]] || [[ $# -gt 2 ]]; then
    echo "usage: cluster.sh <pull-request> [preset]" >&2
    exit 1
fi
pr="$1"

form="${FORM:-small}"
if [[ "$form" != "small" ]] && [[ "$form" != "full" ]]; then
    echo "FORM must be small or full, but it is '$form'" >&2
    exit 1
fi

world="${WORLD:-}"
world_new="${WORLD_NEW:-0}"
if [[ "$world_new" != "0" ]] && [[ "$world_new" != "1" ]]; then
    echo "WORLD_NEW must be 0 or 1, but it is '$world_new'" >&2
    exit 1
fi
if [[ -n "$world" ]]; then
    here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
    if [[ ! -f "$here/kept-world.sh" ]]; then
        echo "kept-world.sh is not beside cluster.sh; install it too" >&2
        exit 1
    fi
    # shellcheck source=tools/kept-world.sh
    source "$here/kept-world.sh"
    kept_check_name "$world"
    if [[ "$form" = "full" ]]; then
        echo "a kept world runs only in the small form" >&2
        exit 1
    fi
elif [[ "$world_new" = "1" ]]; then
    echo "WORLD_NEW needs WORLD" >&2
    exit 1
fi

if [[ "$form" = "full" ]]; then
    preset="${2:-three-corner}"
    compose_file="compose.full.yml"
else
    preset="${2:-across-the-border}"
    compose_file="compose.yml"
fi

shadows="${SHADOWS:-nats}"
if [[ "$shadows" != "nats" ]] && [[ "$shadows" != "direct" ]]; then
    echo "SHADOWS must be nats or direct, but it is '$shadows'" >&2
    exit 1
fi

fetch_only="${FETCH_ONLY:-0}"
if [[ "$fetch_only" != "0" ]] && [[ "$fetch_only" != "1" ]]; then
    echo "FETCH_ONLY must be 0 or 1, but it is '$fetch_only'" >&2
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

# What is fetched here is run, with the owner's files and logins. Anybody can open a pull request from a copy of the repository,
# so only one whose commit is in this repository is taken: GitHub says so, and nothing in the pull request can. A copy that has
# been deleted has no repository at all.
if ! sha="$(gh api "repos/$repo/pulls/$pr" \
    --jq "if .head.repo.full_name == \"$repo\" then .head.sha else \"elsewhere\" end" 2>/dev/null)" || [[ -z "$sha" ]]; then
    echo "pull request #$pr was not found in $repo" >&2
    exit 1
fi
if [[ "$sha" = "elsewhere" ]]; then
    echo "pull request #$pr is not from $repo itself: its build is not fetched and not run" >&2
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
    if ! gh run download "$run" --repo "$repo" -n cluster-linux -D "$tmp" >&2; then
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

if [[ "$fetch_only" = "1" ]]; then
    echo "$dir"
    exit 0
fi

if [[ ! -f "$dir/$compose_file" ]]; then
    echo "the build of pull request #$pr has no $compose_file, so it cannot start the $form form" >&2
    exit 1
fi

check_preset() {
    local names f
    if [[ -z "$preset" ]] || [[ "$preset" == */* ]] || [[ "$preset" == *..* ]] || [[ ! -f "$dir/presets/$preset.json" ]]; then
        names=""
        for f in "$dir"/presets/*.json; do
            [[ -f "$f" ]] || continue
            f="${f##*/}"
            names+="${names:+, }${f%.json}"
        done
        echo "there is no preset '$preset'; the presets are: $names" >&2
        exit 1
    fi
}

# Any running cluster (a gateway container of any Compose project) stops a second one from starting.
check_busy() {
    local projects
    projects="$(timeout 10 docker ps --filter label=com.docker.compose.service=gateway \
        --format '{{.Label "com.docker.compose.project"}}' 2>/dev/null | sort -u | paste -sd, - | sed 's/,/, /g' || true)"
    if [[ -n "$projects" ]]; then
        echo "busy: a cluster is already running on this machine (project $projects); wait until it has stopped, then start again"
        exit 1
    fi
}

compose_files=(-f "$compose_file")
if [[ -n "$world" ]]; then
    # The lock comes first: only the one who holds it may read the world, whose file knows its preset.
    kept_check_build "$dir" "$pr"
    kept_lock
    check_busy
    kept_open "$dir" "$pr" "$sha" "${2:-}" "$world_new"
    preset="$kept_preset"
    check_preset
    compose_files+=(-f compose.world.yml)
else
    check_preset
    check_busy
fi

address="$(hostname -I | awk '{print $1}')"
echo "cluster of pull request #$pr, commit ${sha:0:7}, on $address:7777"
echo "shadows travel through $shadows"

cd "$dir"
if [[ -n "$world" ]]; then
    kept_ready
fi
status=0
# Without --abort-on-container-exit: a replaced cell server exits by design, and Compose brings it back.
# Ctrl+C still stops everything.
# Every start of a cluster is a new world: the last run's containers and volumes (its database, with its saves and its
# ledger) are taken down first. A kept world's database is no volume but a folder, which "down -v" leaves alone.
SHADOWS="$shadows" PRESET="$preset" docker compose "${compose_files[@]}" down -v
SHADOWS="$shadows" PRESET="$preset" docker compose "${compose_files[@]}" up --remove-orphans || status=$?
again="tools/cluster.sh $pr $preset"
if [[ -n "$world" ]]; then
    again="WORLD=$world $again"
fi
if [[ "$shadows" = "direct" ]]; then
    again="SHADOWS=direct $again"
fi
if [[ "$form" = "full" ]]; then
    again="FORM=full $again"
fi
echo "the cluster has stopped; start it again with: $again"
exit "$status"

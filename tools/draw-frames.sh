#!/usr/bin/env bash
# Draws a preset's checkpoint frames with Godot's movie writer:
# tools/draw-frames.sh <cluster-dir> <out-dir> [preset]
#
# <cluster-dir> is a published cluster (the cluster-linux artifact, or tools/publish-cluster.sh's output).
# The cluster runs in its own compose project, gametest-frames, which this script starts and stops; it never
# touches another project. The gateway is expected at 127.0.0.1 (the cluster is on the host network);
# GAMETEST_ADDRESS overrides that. GODOT names the Godot executable (default: godot).
# Writes <out-dir>/<checkpoint>.png for each checkpoint of the preset's timeline.
set -euo pipefail

if [[ $# -lt 2 ]] || [[ $# -gt 3 ]]; then
    echo "usage: draw-frames.sh <cluster-dir> <out-dir> [preset]" >&2
    exit 1
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cluster="$(cd "$1" && pwd)"
mkdir -p "$2"
out="$(cd "$2" && pwd)"
preset="${3:-two-close}"
godot="${GODOT:-godot}"
address="${GAMETEST_ADDRESS:-127.0.0.1}"
preset_file="$cluster/presets/$preset.json"
project="gametest-frames"

if [[ ! -f "$cluster/compose.yml" ]]; then
    echo "$cluster has no compose.yml, so it is not a published cluster" >&2
    exit 1
fi
if [[ ! -f "$preset_file" ]]; then
    echo "the preset $preset has no file at $preset_file" >&2
    exit 1
fi

work="$(mktemp -d)"
partner_pid=""
cluster_started=false

compose() { (cd "$cluster" && PRESET="$preset" docker compose -p "$project" "$@"); }

cleanup() {
    local code=$?
    if [[ -n "$partner_pid" ]]; then
        kill "$partner_pid" 2>/dev/null || true
        wait "$partner_pid" 2>/dev/null || true
    fi
    if $cluster_started; then
        compose down >/dev/null 2>&1 || echo "could not stop the compose project $project" >&2
    fi
    rm -rf "$work"
    exit "$code"
}
trap cleanup EXIT

joins() { compose logs cellserver 2>/dev/null | grep -c "client joined" || true; }

echo "building the client"
dotnet build "$root/client/Gametest.Client.csproj" >"$work/build.log" 2>&1 || { cat "$work/build.log" >&2; echo "the client did not build" >&2; exit 1; }
"$godot" --headless --path "$root/client" --import >"$work/import.log" 2>&1 || true

echo "starting the cluster, preset $preset, gateway at $address"
cluster_started=true
compose up -d

# The partner: a smoke client that joins and never moves; 120 s covers the whole drawing.
"$godot" --headless --path "$root/client" -- --smoke --smoke-seconds=120 --address="$address" >"$work/partner.log" 2>&1 &
partner_pid=$!

seconds=0
until [[ "$(joins)" -ge 1 ]]; do
    if ! kill -0 "$partner_pid" 2>/dev/null; then
        cat "$work/partner.log" >&2
        echo "the partner client quit before the cell server logged that it joined" >&2
        exit 1
    fi
    if [[ $seconds -ge 60 ]]; then
        echo "the cell server did not log 'client joined' within 60 seconds" >&2
        exit 1
    fi
    sleep 1
    seconds=$((seconds + 1))
done

movie="$work/movie"
mkdir -p "$movie"
draw=("$godot" --path "$root/client" --write-movie "$movie/f.png" --fixed-fps 30 --resolution 1280x720
    -- --address="$address" --timeline="$preset_file")
if [[ -z "${DISPLAY:-}" ]]; then
    draw=(xvfb-run -a "${draw[@]}")
fi
echo "drawing the timeline of $preset"
status=0
"${draw[@]}" >"$work/draw.log" 2>&1 || status=$?
cat "$work/draw.log"
if [[ $status -ne 0 ]]; then
    echo "the timeline client exited with $status" >&2
    exit 1
fi

missing=0
while read -r name; do
    frame="$(sed -n "s/^frames: checkpoint $name at movie frame \([0-9][0-9]*\)\$/\1/p" "$work/draw.log" | head -n 1)"
    if [[ -z "$frame" ]]; then
        echo "checkpoint $name: the client never printed it, so its frame was never drawn" >&2
        missing=1
        continue
    fi
    file="$movie/$(printf 'f%08d.png' "$frame")"
    if [[ ! -f "$file" ]]; then
        echo "checkpoint $name: the client printed movie frame $frame but the movie has no file $(basename "$file")" >&2
        missing=1
        continue
    fi
    cp "$file" "$out/$name.png"
done < <(jq -r '.checkpoints[].name' "$preset_file")
if [[ $missing -ne 0 ]]; then
    exit 1
fi

count="$(joins)"
if [[ "$count" -ne 2 ]]; then
    echo "the cell server logged $count joins, not 2 (the partner and the timeline client)" >&2
    exit 1
fi
echo "drew $(jq '.checkpoints | length' "$preset_file") checkpoint frames into $out"

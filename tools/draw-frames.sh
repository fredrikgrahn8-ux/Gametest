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
join_wait=60      # seconds the partner may take to join
draw_timeout=300  # seconds the timeline client may take
# The partner stays for the join wait and the whole drawing, with a minute to spare.
partner_seconds=$((join_wait + draw_timeout + 60))

for tool in jq docker timeout dotnet "$godot"; do
    command -v "$tool" >/dev/null 2>&1 || { echo "$tool is not installed (or not on the path)" >&2; exit 1; }
done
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
override=""
cluster_started=false

# Every compose call has a time limit, $compose_timeout seconds unless the call sets it.
compose() { (cd "$cluster" && PRESET="$preset" timeout "${compose_timeout:-300}" docker compose -p "$project" "$@"); }

# Runs a command with a time limit, saying in words which step ran out of time.
limited() {
    local seconds="$1" what="$2" status=0
    shift 2
    timeout "$seconds" "$@" || status=$?
    if [[ $status -eq 124 ]]; then
        echo "$what did not finish within $seconds seconds" >&2
    fi
    return "$status"
}

cleanup() {
    local code=$?
    trap - EXIT INT TERM
    if [[ -n "$partner_pid" ]]; then
        kill "$partner_pid" 2>/dev/null || true
        wait "$partner_pid" 2>/dev/null || true
    fi
    if $cluster_started; then
        compose_timeout=60 compose down >/dev/null 2>&1 \
            || echo "could not stop the compose project $project" >&2
    fi
    [[ -n "$override" ]] && rm -f "$override"
    rm -rf "$work"
    exit "$code"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

joins() { compose_timeout=30 compose logs cellserver 2>/dev/null | grep -c "client joined" || true; }

# Read the checkpoints first, so that a bad preset fails here and not as a silent run of nothing.
names="$(jq -r '.checkpoints[].name' "$preset_file")" || { echo "the preset $preset_file has no readable checkpoints" >&2; exit 1; }
if [[ -z "$names" ]]; then
    echo "the preset $preset has no checkpoints, so there is nothing to draw" >&2
    exit 1
fi

mkdir -p "$out"
rm -f "$out"/*.png

echo "building the client"
limited 300 "the build of the client" dotnet build "$root/client/Gametest.Client.csproj" >"$work/build.log" 2>&1 \
    || { cat "$work/build.log" >&2; echo "the client did not build" >&2; exit 1; }
limited 300 "the import of the client" "$godot" --headless --path "$root/client" --import >"$work/import.log" 2>&1 \
    || { cat "$work/import.log" >&2; echo "the import of the client failed" >&2; exit 1; }

echo "starting the cluster, preset $preset, gateway at $address"
cluster_started=true
compose_timeout=60 compose down >/dev/null 2>&1 || true
compose up -d

# The partner: a smoke client that joins and never moves, and stays through the whole drawing.
"$godot" --headless --path "$root/client" -- --smoke --smoke-seconds="$partner_seconds" --address="$address" >"$work/partner.log" 2>&1 &
partner_pid=$!

seconds=0
until [[ "$(joins)" -ge 1 ]]; do
    if ! kill -0 "$partner_pid" 2>/dev/null; then
        cat "$work/partner.log" >&2
        echo "the partner client quit before the cell server logged that it joined" >&2
        exit 1
    fi
    if [[ $seconds -ge $join_wait ]]; then
        echo "the cell server did not log 'client joined' within $join_wait seconds" >&2
        exit 1
    fi
    sleep 1
    seconds=$((seconds + 1))
done

movie="$work/movie"
mkdir -p "$movie"
draw=(timeout "$draw_timeout" "$godot" --path "$root/client" --write-movie "$movie/f.png" --fixed-fps 30
    -- --address="$address" --timeline="$preset_file")
if [[ -z "${DISPLAY:-}" ]]; then
    draw=(xvfb-run -a "${draw[@]}")
fi
# Godot's --resolution does not reach the movie writer, which takes the project's viewport size; an override.cfg
# beside project.godot sets it for this drawing only (the project and a player's window are not changed).
if [[ -e "$root/client/override.cfg" ]]; then
    echo "$root/client/override.cfg exists already; remove it first" >&2
    exit 1
fi
override="$root/client/override.cfg"
printf '[display]\n\nwindow/size/viewport_width=1280\nwindow/size/viewport_height=720\n' >"$override"
echo "drawing the timeline of $preset"
status=0
"${draw[@]}" 2>&1 | tee "$work/draw.log" || status=${PIPESTATUS[0]}
rm -f "$override"
if [[ $status -eq 124 ]]; then
    echo "the timeline client did not finish within $draw_timeout seconds" >&2
    exit 1
elif [[ $status -ne 0 ]]; then
    echo "the timeline client exited with $status" >&2
    exit 1
fi

if ! kill -0 "$partner_pid" 2>/dev/null; then
    echo "the partner client left before the drawing ended, so later frames would lack it" >&2
    exit 1
fi

missing=0
while read -r name; do
    frame="$(awk -v n="$name" '$1 == "frames:" && $2 == "checkpoint" && $3 == n && $4 == "at" && $5 == "movie" && $6 == "frame" { print $7; exit }' "$work/draw.log")"
    if [[ ! "$frame" =~ ^[0-9]+$ ]]; then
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
    # A PNG's header holds its width and height as two big-endian 32-bit numbers at bytes 16 to 23.
    size="$(od -An -tu1 -j16 -N8 "$file" | awk '{ print $1 * 16777216 + $2 * 65536 + $3 * 256 + $4 "x" $5 * 16777216 + $6 * 65536 + $7 * 256 + $8 }')"
    if [[ "$size" != "1280x720" ]]; then
        echo "checkpoint $name: the frame is $size, not 1280x720" >&2
        missing=1
        continue
    fi
    cp "$file" "$out/$name.png"
done <<<"$names"
if [[ $missing -ne 0 ]]; then
    exit 1
fi

count="$(joins)"
if [[ "$count" -ne 2 ]]; then
    echo "the cell server logged $count joins, not 2 (the partner and the timeline client)" >&2
    exit 1
fi
echo "drew $(wc -l <<<"$names") checkpoint frames into $out"

#!/usr/bin/env bash
# Draws a sheet of generated forms with the client's sheet drawer:
# tools/draw-sheet.sh <out-dir> [kind]
#
# kind is carbine (the default and, for now, the only one). The recipes are read from <repo>/recipes/<kind>.tsv;
# RECIPES overrides that path, for trials. GODOT names the Godot executable (default: godot). No cluster is needed.
# The drawer renders, so it runs under xvfb-run when there is no DISPLAY.
# Writes <out-dir>/<kind>-silhouette.png, <out-dir>/<kind>-lit.png and <out-dir>/<kind>.tsv (the frozen measures).
set -euo pipefail

if [[ $# -lt 1 ]] || [[ $# -gt 2 ]]; then
    echo "usage: draw-sheet.sh <out-dir> [kind]" >&2
    exit 1
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$1"
out="$(cd "$1" && pwd)"
kind="${2:-carbine}"
godot="${GODOT:-godot}"
recipes="${RECIPES:-$root/recipes/$kind.tsv}"
draw_timeout=300  # seconds the drawer may take

if [[ "$kind" != "carbine" ]]; then
    echo "there is no sheet of kind $kind; only carbine is drawn" >&2
    exit 1
fi
for tool in timeout dotnet "$godot"; do
    command -v "$tool" >/dev/null 2>&1 || { echo "$tool is not installed (or not on the path)" >&2; exit 1; }
done
if [[ -z "${DISPLAY:-}" ]] && ! command -v xvfb-run >/dev/null 2>&1; then
    echo "there is no DISPLAY and xvfb-run is not installed, so nothing can be drawn" >&2
    exit 1
fi
if [[ ! -f "$recipes" ]]; then
    echo "the recipe list $recipes does not exist" >&2
    exit 1
fi
recipes="$(cd "$(dirname "$recipes")" && pwd)/$(basename "$recipes")"

work="$(mktemp -d)"
cleanup() {
    local code=$?
    trap - EXIT INT TERM
    rm -rf "$work"
    exit "$code"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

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

outputs=("$kind-silhouette.png" "$kind-lit.png" "$kind.tsv")
for file in "${outputs[@]}"; do
    rm -f "$out/$file"
done

echo "building the client"
limited 300 "the build of the client" dotnet build "$root/client/Gametest.Client.csproj" >"$work/build.log" 2>&1 \
    || { cat "$work/build.log" >&2; echo "the client did not build" >&2; exit 1; }
limited 300 "the import of the client" "$godot" --headless --path "$root/client" --import >"$work/import.log" 2>&1 \
    || { cat "$work/import.log" >&2; echo "the import of the client failed" >&2; exit 1; }

draw=(timeout "$draw_timeout" "$godot" --path "$root/client" -- --sheet="$kind" --recipes="$recipes" --out="$out")
if [[ -z "${DISPLAY:-}" ]]; then
    draw=(xvfb-run -a "${draw[@]}")
fi
echo "drawing the $kind sheet from $recipes"
status=0
"${draw[@]}" >"$work/draw.log" 2>&1 || status=$?
if [[ $status -eq 124 ]]; then
    cat "$work/draw.log" >&2
    echo "the drawer did not finish within $draw_timeout seconds" >&2
    exit 1
elif [[ $status -ne 0 ]]; then
    cat "$work/draw.log" >&2
    echo "the drawer exited with $status" >&2
    exit 1
fi

missing=0
for file in "${outputs[@]}"; do
    if [[ ! -s "$out/$file" ]]; then
        echo "$file: the drawer exited with 0 but wrote no $out/$file" >&2
        missing=1
        continue
    fi
    if ! grep -qxF "sheet: $out/$file" "$work/draw.log"; then
        echo "$file: the drawer never printed 'sheet: $out/$file'" >&2
        missing=1
        continue
    fi
    if [[ "$file" == *.png ]]; then
        # A PNG's header holds its width and height as two big-endian 32-bit numbers at bytes 16 to 23.
        size="$(od -An -tu1 -j16 -N8 "$out/$file" | awk '{ print $1 * 16777216 + $2 * 65536 + $3 * 256 + $4 "x" $5 * 16777216 + $6 * 65536 + $7 * 256 + $8 }')"
        if [[ "$size" != "2000x1200" ]]; then
            echo "$file: the image is $size, not 2000x1200" >&2
            missing=1
        fi
    fi
done
if [[ $missing -ne 0 ]]; then
    cat "$work/draw.log" >&2
    exit 1
fi
echo "drew the $kind sheet into $out"

#!/usr/bin/env bash
# Draws a sheet of generated forms with the client's sheet drawer:
# tools/draw-sheet.sh <out-dir> [kind]
#
# kind is weapons, the family that is played, whose list is <repo>/recipes/weapons.tsv; or carbine (the default), the
# first form, which only the bench still shows, whose list is <repo>/trial/carbine/first-form.tsv.
# RECIPES overrides that path, for trials. GODOT names the Godot executable (default: godot). No cluster is needed.
# The drawer renders, so it runs under xvfb-run when there is no DISPLAY.
# Writes <out-dir>/<kind>-silhouette.png, <out-dir>/<kind>-lit.png and <out-dir>/<kind>.tsv (the frozen measures),
# and the telephone pages <out-dir>/phone/A.png ... and <out-dir>/phone/pages.tsv, then the ground picture <out-dir>/phone/ground.png (800 x 800, with a ground row in pages.tsv). APPROVED names a directory with the
# approved sheets (default: <repo>/baselines/sheets/<kind> when it exists); with them the pages show new beside approved.
# What lay in <out-dir> under these names is taken away first, and when anything goes wrong nothing is left there under
# them: a sheet that is there is whole, and of this drawing. Refuses an <out-dir> in a locked folder, such as baselines/.
# A part of the library that no weapon of the list has is said, as "weapons: not on the list: <keys>".
#
# The trials below are the carbine's alone; the weapons take none of them.
# The trial of the candidate shapes: when <repo>/trial/<kind>/candidates.tsv exists it is given to the drawer, which then
# appends each listed candidate's page to phone/. STYLE=<c1..c6> draws the sheets in that candidate's shape; with
# PAGE_ONLY=1 the drawer writes only <out-dir>/candidate-<STYLE>.png (one 800 x 1200 page of four carbines).
# When <repo>/trial/<kind>/materials.tsv exists it is given to the drawer in the same way, which then appends one close
# page of the recipe barrel-long for each listed material set, after the candidates' pages. The sheets do not change.
# With that file a list given in RECIPES must hold the recipe barrel-long.
# When <repo>/trial/<kind>/target.tsv exists (the header recipe, then the name of one recipe in the list) it is given to
# the drawer too, which then appends four pages of the detailed carbine, last before the ground picture.
# With that file a list given in RECIPES must hold the recipe that it names.
# DRAWER_DISPLAY=wayland draws on the real GPU: the script starts its own headless Weston (stopped on exit, by its pid),
# runs Godot on Wayland without xvfb, and prints the line of Godot's log that names the Vulkan device. It fails when
# that device does not name DRAWER_GPU_MATCH (a fixed string; default "Intel(R) UHD Graphics 630"). Without it the drawer runs under xvfb-run when there is no DISPLAY (llvmpipe).
set -euo pipefail

if [[ $# -lt 1 ]] || [[ $# -gt 2 ]]; then
    echo "usage: draw-sheet.sh <out-dir> [kind]" >&2
    exit 1
fi

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
kind="${2:-carbine}"
case "$kind" in
    carbine) list="$root/trial/carbine/first-form.tsv" ;;
    weapons) list="$root/recipes/weapons.tsv" ;;
    *) echo "there is no sheet of kind $kind; carbine and weapons are drawn" >&2; exit 1 ;;
esac
# Before anything is created or deleted.
source "$root/tools/not-locked.sh"
refuse_locked "$1"
mkdir -p "$1"
out="$(cd "$1" && pwd)"
godot="${GODOT:-godot}"
recipes="${RECIPES:-$list}"
draw_timeout=300  # seconds the drawer may take
style="${STYLE:-}"
page_only="${PAGE_ONLY:-}"
display_mode="${DRAWER_DISPLAY:-}"
weston_pid=""
draw_pid=""
gpu_match="${DRAWER_GPU_MATCH:-Intel(R) UHD Graphics 630}"

# Only the carbine has a candidate's page: with PAGE_ONLY left set in the shell the weapons' old sheets go all the same.
if [[ -n "$page_only" && "$kind" == "carbine" ]]; then
    outputs=("candidate-$style.png")
else
    outputs=("$kind-silhouette.png" "$kind-lit.png" "$kind.tsv")
fi
clear_outputs() {
    local file
    for file in "${outputs[@]}"; do rm -f "$out/$file"; done
    [[ "${outputs[0]}" == candidate-* ]] || rm -rf "$out/phone"
}
# Before anything can fail: yesterday's sheets are never taken for today's.
clear_outputs

if [[ "$kind" != "carbine" && -n "$style$page_only" ]]; then
    echo "STYLE and PAGE_ONLY are the carbine's; $kind is drawn as it is" >&2
    exit 1
fi
for tool in timeout dotnet "$godot"; do
    command -v "$tool" >/dev/null 2>&1 || { echo "$tool is not installed (or not on the path)" >&2; exit 1; }
done
if [[ -n "$page_only" && -z "$style" ]]; then
    echo "PAGE_ONLY needs STYLE=<c1..c6>" >&2
    exit 1
fi
if [[ -n "$display_mode" && "$display_mode" != "wayland" ]]; then
    echo "DRAWER_DISPLAY can only be wayland, not $display_mode" >&2
    exit 1
fi
if [[ "$display_mode" == "wayland" ]]; then
    for tool in weston; do
        command -v "$tool" >/dev/null 2>&1 || { echo "$tool is not installed (or not on the path)" >&2; exit 1; }
    done
    if [[ -z "${XDG_RUNTIME_DIR:-}" || ! -d "$XDG_RUNTIME_DIR" ]]; then
        echo "XDG_RUNTIME_DIR is not set to a directory, so Weston has nowhere to put its socket" >&2
        exit 1
    fi
elif [[ -z "${DISPLAY:-}" ]] && ! command -v xvfb-run >/dev/null 2>&1; then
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
    trap - EXIT INT TERM HUP
    if [[ -n "$draw_pid" ]] && kill -0 "$draw_pid" 2>/dev/null; then
        # The drawer this script started: its timeout wrapper (or xvfb-run) and the Godot under it.
        pkill -TERM -P "$draw_pid" 2>/dev/null || true
        kill "$draw_pid" 2>/dev/null || true
        wait "$draw_pid" 2>/dev/null || true
    fi
    if [[ -n "$weston_pid" ]]; then
        # Only the compositor this script started; it takes its own helper processes with it.
        kill "$weston_pid" 2>/dev/null || true
        wait "$weston_pid" 2>/dev/null || true
    fi
    # The drawer writes one file after another: half a drawing is not left to be looked at.
    [[ $code -eq 0 ]] || clear_outputs
    rm -rf "$work"
    exit "$code"
}
trap cleanup EXIT
trap 'exit 129' HUP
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

approved="${APPROVED:-}"
if [[ -z "$approved" && -d "$root/baselines/sheets/$kind" ]]; then
    approved="$root/baselines/sheets/$kind"
fi
if [[ -n "$approved" && -d "$approved" ]]; then
    approved="$(cd "$approved" && pwd)"
fi

echo "building the client"
limited 300 "the build of the client" dotnet build "$root/client/Gametest.Client.csproj" >"$work/build.log" 2>&1 \
    || { cat "$work/build.log" >&2; echo "the client did not build" >&2; exit 1; }
# An import that hangs is given up. A slow runner needs over 300 seconds for one that does not: the graphics card's form (BC7) of all pictures is made in it.
limited 900 "the import of the client" "$godot" --headless --path "$root/client" --import >"$work/import.log" 2>&1 \
    || { cat "$work/import.log" >&2; echo "the import of the client failed" >&2; exit 1; }

draw=(timeout "$draw_timeout" "$godot" --path "$root/client" -- --sheet="$kind" --recipes="$recipes" --out="$out")
if [[ -n "$approved" ]]; then
    draw+=(--approved="$approved")
fi
if [[ -n "$style" ]]; then
    draw+=(--style="$style")
fi
if [[ -n "$page_only" ]]; then
    draw+=(--page-only)
elif [[ "$kind" == "carbine" ]]; then
    if [[ -f "$root/trial/$kind/candidates.tsv" ]]; then
        draw+=(--trial="$root/trial/$kind/candidates.tsv")
    fi
    if [[ -f "$root/trial/$kind/materials.tsv" ]]; then
        draw+=(--materials="$root/trial/$kind/materials.tsv")
    fi
    if [[ -f "$root/trial/$kind/target.tsv" ]]; then
        draw+=(--target="$root/trial/$kind/target.tsv")
    fi
fi
if [[ "$display_mode" == "wayland" ]]; then
    socket="gametest-weston-$$-$RANDOM"
    weston --backend=headless --renderer=gl --socket="$socket" --width=2000 --height=1200 >"$work/weston.log" 2>&1 &
    weston_pid=$!
    for _ in $(seq 1 100); do
        [[ -S "$XDG_RUNTIME_DIR/$socket" ]] && break
        kill -0 "$weston_pid" 2>/dev/null || break
        sleep 0.2
    done
    if [[ ! -S "$XDG_RUNTIME_DIR/$socket" ]]; then
        cat "$work/weston.log" >&2
        echo "Weston did not open its socket $XDG_RUNTIME_DIR/$socket" >&2
        exit 1
    fi
    # Godot starts at the end of the line, after --; the display driver is an engine argument and goes before it.
    draw=("${draw[@]:0:5}" --display-driver wayland "${draw[@]:5}")
    draw=(env WAYLAND_DISPLAY="$socket" "${draw[@]}")
elif [[ -z "${DISPLAY:-}" ]]; then
    draw=(xvfb-run -a "${draw[@]}")
fi
echo "drawing the $kind sheet from $recipes"
status=0
# In the background and waited for, so a signal runs the trap at once; the trap stops the drawer as well.
"${draw[@]}" >"$work/draw.log" 2>&1 &
draw_pid=$!
wait "$draw_pid" || status=$?
if [[ $status -eq 124 ]]; then
    cat "$work/draw.log" >&2
    echo "the drawer did not finish within $draw_timeout seconds" >&2
    exit 1
elif [[ $status -ne 0 ]]; then
    cat "$work/draw.log" >&2
    echo "the drawer exited with $status" >&2
    exit 1
fi

grep '^weapons: ' "$work/draw.log" || true

if [[ "$display_mode" == "wayland" ]]; then
    device="$(grep -m1 -E 'Vulkan .* - Using Device' "$work/draw.log" || true)"
    if [[ -z "$device" ]] || ! grep -qF -- "$gpu_match" <<<"$device"; then
        cat "$work/draw.log" >&2
        [[ -n "$device" ]] || device="none (no Vulkan device line in Godot's log)"
        echo "the drawer did not draw on $gpu_match; the device found was: $device" >&2
        exit 1
    fi
    echo "device: $device"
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
        want="2000x1200"
        [[ "$file" == candidate-* ]] && want="800x1200"
        if [[ "$size" != "$want" ]]; then
            echo "$file: the image is $size, not $want" >&2
            missing=1
        fi
    fi
done

if [[ -n "$page_only" ]]; then
    if [[ $missing -ne 0 ]]; then
        cat "$work/draw.log" >&2
        exit 1
    fi
    echo "drew the candidate $style page into $out"
    exit 0
fi

# The telephone pages: at least one PNG, each 800 x 1200, and a pages.tsv with something in it.
shopt -s nullglob
pages=()
for page in "$out"/phone/*.png; do
    [[ "${page##*/}" == "ground.png" ]] || pages+=("$page")
done
shopt -u nullglob
if [[ ${#pages[@]} -eq 0 ]]; then
    echo "phone: the drawer exited with 0 but wrote no page in $out/phone" >&2
    missing=1
fi
for page in "${pages[@]}"; do
    size="$(od -An -tu1 -j16 -N8 "$page" | awk '{ print $1 * 16777216 + $2 * 65536 + $3 * 256 + $4 "x" $5 * 16777216 + $6 * 65536 + $7 * 256 + $8 }')"
    if [[ "$size" != "800x1200" ]]; then
        echo "phone: ${page##*/} is $size, not 800x1200" >&2
        missing=1
    fi
done
if [[ ! -s "$out/phone/ground.png" ]]; then
    echo "phone: $out/phone/ground.png is missing or empty" >&2
    missing=1
else
    size="$(od -An -tu1 -j16 -N8 "$out/phone/ground.png" | awk '{ print $1 * 16777216 + $2 * 65536 + $3 * 256 + $4 "x" $5 * 16777216 + $6 * 65536 + $7 * 256 + $8 }')"
    if [[ "$size" != "800x800" ]]; then
        echo "phone: ground.png is $size, not 800x800" >&2
        missing=1
    fi
fi
if [[ ! -s "$out/phone/pages.tsv" ]]; then
    echo "phone: $out/phone/pages.tsv is missing or empty" >&2
    missing=1
fi
if [[ $missing -ne 0 ]]; then
    cat "$work/draw.log" >&2
    exit 1
fi
echo "drew the $kind sheet into $out"

# For the time of the trial only: today's jobs draw the carbine, and with this they draw and keep what is to be locked
# next too, in <out-dir>/trial, five times a run. If that fails, this does.
if [[ "$kind" == "carbine" ]]; then
    env -u STYLE -u APPROVED RECIPES="$root/trial/weapons/weapons.tsv" "$root/tools/draw-locked.sh" "$out/trial" &
    draw_pid=$!
    wait "$draw_pid"
fi

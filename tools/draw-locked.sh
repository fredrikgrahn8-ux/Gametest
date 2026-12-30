#!/usr/bin/env bash
# Draws all that is locked by a picture or a measure, in one go: tools/draw-locked.sh <out-dir>
#
# The weapons' two sheets, their measures and the telephone pages, from <repo>/recipes/weapons.tsv
# (tools/draw-sheet.sh, which says what is written and what RECIPES, GODOT and APPROVED mean).
# The scene: <out-dir>/scene/silo.png, 1280 x 720, the silo as it is played, from the line in tools/scene-silo.txt.
# It is always drawn in software and in the compatibility renderer, as GitHub's machines draw, wherever this is run.
# It is drawn without anisotropic filtering, for with it Mesa's versions differ. Of those tried without it 26.0.3, 26.0.8, 26.2.4 and
# 26.3.2 draw it the same, and 25.2.8 does not; no other was tried. If it is red with nothing changed, compare the lines "drawn on:" of the two drawings first.
# A scene where the silo or a thing lacks its own form and surfaces is refused, and so is one that takes more than 300 seconds.
# What lay in <out-dir>/scene is taken away first, and when anything goes wrong nothing is left there.
# Exit 0 only when all of it is drawn.
set -euo pipefail

if [[ $# -ne 1 ]]; then
    echo "usage: draw-locked.sh <out-dir>" >&2
    exit 1
fi
tools="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$tools/not-locked.sh"
refuse_locked "$1"
refuse_locked "$1/scene"
mkdir -p "$1"
out="$(cd "$1" && pwd)"
scene="$out/scene"
rm -rf "$scene"

work="$(mktemp -d)"
running=""
cleanup() {
    local code=$?
    trap - EXIT INT TERM HUP
    if [[ -n "$running" ]] && kill -0 "$running" 2>/dev/null; then
        # Either draw-sheet.sh, which stops its own, or timeout, which hands the signal on to all that it has started.
        kill "$running" 2>/dev/null || true
        wait "$running" 2>/dev/null || true
    fi
    [[ $code -eq 0 ]] || rm -rf "$scene"
    rm -rf "$work"
    exit "$code"
}
trap cleanup EXIT
trap 'exit 129' HUP
trap 'exit 130' INT
trap 'exit 143' TERM

# In the background and waited for, so a signal runs the trap at once.
"$tools/draw-sheet.sh" "$out" weapons &
running=$!
wait "$running"
running=""

# The client is built and imported by now.
scene_timeout=300  # seconds
echo "drawing the scene from $tools/scene-silo.txt"
began=$SECONDS
status=0
# Without the filter that keeps a surface seen aslant sharp (anisotropic). Mesa 26.0.8 and 26.2.4 do not read the earth and the
# sand alike with it: 976 dots, ten times what is allowed, and GitHub's machines get a new Mesa when it comes. Without it the
# two draw the same to the byte (30 December 2026). Mesa is told that it does not have it; the game itself asks for it as before.
MESA_EXTENSION_OVERRIDE=-GL_EXT_texture_filter_anisotropic \
    timeout "$scene_timeout" xvfb-run -a -s "-screen 0 1280x720x24" "${GODOT:-godot}" --path "$tools/../client" \
    --fixed-fps 30 --rendering-method gl_compatibility --resolution 1280x720 -- --land-album="$scene" --land-list="$tools/scene-silo.txt" \
    >"$work/scene.log" 2>&1 &
running=$!
wait "$running" || status=$?
running=""

# Which machine and which renderer, also when the scene is red: two drawings that differ are to be told apart by it. Mesa's
# version and how broad its vectors are stand in the renderer's own line. That the filter was off is what was asked for: the log does not say what came of it.
echo "drawn on: $(sed -n 's/^model name[[:space:]]*: //p;T;q' /proc/cpuinfo), $(nproc --all) processors, $(grep -m1 '^OpenGL API ' "$work/scene.log" || echo "the renderer did not say its name"); the scene asked for without anisotropic filtering"

red() { cat "$work/scene.log" >&2; echo "scene: $1" >&2; exit 1; }
if [[ $status -eq 124 ]]; then
    red "the drawer did not finish within $scene_timeout seconds"
elif [[ $status -ne 0 ]]; then
    red "the drawer exited with $status"
fi
[[ -s "$scene/silo.png" ]] || red "the drawer exited with 0 but wrote no $scene/silo.png"
# A PNG's header holds its width and height as two big-endian 32-bit numbers at bytes 16 to 23.
size="$(od -An -tu1 -j16 -N8 "$scene/silo.png" | awk '{ print $1 * 16777216 + $2 * 65536 + $3 * 256 + $4 "x" $5 * 16777216 + $6 * 65536 + $7 * 256 + $8 }')"
[[ "$size" == 1280x720 ]] || red "silo.png is $size, not 1280x720"
grep -xF "land: still silo drawn, 4 frames, silo there" "$work/scene.log" || red "the picture was taken without all that is to stand there"
echo "the scene took $((SECONDS - began)) s"

echo "drew all that is locked into $out"

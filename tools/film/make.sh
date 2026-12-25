#!/usr/bin/env bash
# make.sh <script> <film.mp4> [1280x720] [pictures a second, 30] [look, rich]
# A film of the match's land: the client draws the script with the engine's movie writer, and Blender cuts it. The client must be built and imported. The film goes to a place in this repository, in ~/.cache/gametest-work or in the temporary folder (tools/tool_paths.py). It wants a screen; the graphics card does the drawing.
set -euo pipefail
script=$(realpath "$1") out=$(realpath -m "$2") size=${3:-1280x720} rate=${4:-30} look=${5:-rich}
here=$(cd "$(dirname "$0")/../.." && pwd)
work=$(mktemp -d)
override="$here/client/override.cfg"
[ ! -e "$override" ] || { echo "film: $override is there already; is another film being made?"; exit 1; }
trap 'rm -rf "$work" "$override"' EXIT
# The movie writer takes the project's own size and does not ask the window.
printf '[display]\nwindow/size/viewport_width=%s\nwindow/size/viewport_height=%s\n' "${size%x*}" "${size#*x}" > "$override"
begun=$SECONDS
"${GODOT:-godot}" --path "$here/client" --resolution "$size" --fixed-fps "$rate" --write-movie "$work/movie.avi" -- --land-film="$script" --look="$look" > "$work/log" 2>&1 || { tail -20 "$work/log"; exit 1; }
grep -E "^film:|ERROR|sound:" "$work/log" || true
echo "film: drawn in $((SECONDS - begun)) s"
begun=$SECONDS
"${BLENDER:-blender}" --background --factory-startup --python-exit-code 1 --python "$here/tools/film/film.py" -- "$work/movie.avi" "$work/log" "$out" > "$work/cut" 2>&1 || { tail -20 "$work/cut"; exit 1; }
grep "^film:" "$work/cut"
echo "film: cut in $((SECONDS - begun)) s"

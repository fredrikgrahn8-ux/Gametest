#!/usr/bin/env bash
# Measures the interface in the drawn picture against the owner's numbers, and draws its stills:
# tools/gui-check.sh <out-dir> [1/2 | 2/2]
#
# The client's --gui-check draws every moment in every window size that thresholds/gui.json names (the tests' copy until
# that file is on main) and in one of two windows side by side, and what the match brings in three of them. It draws on
# a software renderer (Mesa's lavapipe under xvfb-run), so that it says the same on every machine and needs no graphics
# card. It takes ten to twenty minutes. GODOT names the Godot executable (default: godot);
# GUI_CHECK_TIMEOUT sets the seconds the measuring may take (default 2400).
# Writes <out-dir>/gui-check.log, <out-dir>/pictures/ with every picture, and <out-dir>/stills/ with the ones the owner
# approves: the twelve moments at 1280x720 as one who is new sees them, and the last with Alt.
# With 1/2 or 2/2 it does every other measuring only, in half the time, and writes to <out-dir>/half-1 or half-2. The two
# together measure what one run without it does: the second to be done says so, by the count, when both are green, are of
# the same commit and changes, and have every still. Run them one after the other: both build the same client.
# The last line is the verdict: "gui: green, N measurings within the numbers" or "gui: red, <why>".
# Exit 0 green, 1 red, 2 used wrongly.
set -uo pipefail

half="${2-}"
if [[ $# -lt 1 || $# -gt 2 || ( $# -eq 2 && "$half" != 1/2 && "$half" != 2/2 ) ]]; then
    echo "usage: gui-check.sh <out-dir> [1/2 | 2/2]" >&2
    exit 2
fi
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
want="$(realpath -m "$1")"
if [[ "$want" == "$(realpath -m "$root/baselines")"* ]]; then
    echo "gui-check.sh does not draw into baselines/ (it is locked); give a folder under out/" >&2
    exit 2
fi
out="$want${half:+/half-${half%/2}}"
mkdir -p "$out" || exit 2
godot="${GODOT:-godot}"
measure_timeout="${GUI_CHECK_TIMEOUT:-2400}"

red() { echo "gui: red, $1"; exit 1; }

for tool in timeout dotnet xvfb-run "$godot"; do
    command -v "$tool" >/dev/null 2>&1 || red "$tool is not installed (or not on the path)"
done
driver=""
for dir in ${VULKAN_ICD_DIRS:-/usr/share/vulkan/icd.d /etc/vulkan/icd.d}; do
    for file in "$dir"/lvp_icd*.json; do
        [[ -f "$file" ]] && driver="$file" && break 2
    done
done
[[ -n "$driver" ]] || red "Mesa's software renderer (mesa-vulkan-drivers) is not installed"

rm -rf "$out/pictures" "$out/stills" "$out/gui-check.log" "$out/green"
# What is measured: the commit, what is changed since, and what is new in the code, but for what Godot adds by itself.
of="$(cd "$root" && {
    git rev-parse HEAD
    git diff HEAD
    git ls-files -o --exclude-standard -z -- client src | grep -zv '\.uid$' | xargs -0r sha256sum
} 2>/dev/null | sha256sum)"
timeout 300 dotnet build "$root/client/Gametest.Client.csproj" >"$out/build.log" 2>&1 \
    || { tail -20 "$out/build.log" >&2; red "the client did not build"; }
# An import that hangs is given up. A slow runner needs over 300 seconds for one that does not: the graphics card's form (BC7) of all pictures is made in it.
timeout 900 "$godot" --headless --path "$root/client" --import >"$out/import.log" 2>&1 \
    || { tail -20 "$out/import.log" >&2; red "the import of the client failed"; }

# Godot now and then stays alive after it has said its last line, so the line decides and not the exit code.
log="$out/gui-check.log"
VK_DRIVER_FILES="$driver" VK_ICD_FILENAMES="$driver" timeout -k 10 "$measure_timeout" \
    xvfb-run -a -s "-screen 0 1920x1080x24" \
    "$godot" --path "$root/client" --display-driver x11 --audio-driver Dummy -- --gui-check --gui-out="$out/pictures" ${half:+"--gui-half=$half"} >"$log" 2>&1 &
pid=$!
while kill -0 "$pid" 2>/dev/null; do
    if grep -qE '^gui: (all within the numbers|[0-9]+ break a number|the measuring stopped)' "$log"; then
        sleep "${GUI_CHECK_GRACE:-5}"
        pkill -TERM -P "$pid" 2>/dev/null
        kill "$pid" 2>/dev/null
        break
    fi
    sleep 1
done
wait "$pid" 2>/dev/null
grep -E '^gui: ' "$log"

grep -qE '^SHADER ERROR' "$log" && red "a shader does not compile"
measured="$(grep -cE '^gui: [0-9]+x[0-9]+ .*(: ok|BREAKS )' "$log")"
if grep -q '^gui: all within the numbers$' "$log" && [[ "$measured" -gt 0 ]]; then
    mkdir -p "$out/stills"
    shopt -s nullglob
    stills=("$out"/pictures/1280x720-first-{01,02,03,04,05,06,07,08,09,10,11}-*.png "$out"/pictures/1280x720-alt-12-*.png)
    [[ -z "$half" && ${#stills[@]} -lt 12 ]] && red "a still is missing"
    [[ ${#stills[@]} -eq 0 ]] || cp "${stills[@]}" "$out/stills/" || red "a still is missing"
    if [[ -n "$half" ]]; then
        # The client says how many it was to do and how many there are; what it did is counted above.
        said="$(grep -m1 -oE "^gui: half $half took [0-9]+ of [0-9]+ measurings$" "$log" | grep -oE '[0-9]+ of [0-9]+')"
        [[ "$said" == "$measured of "* ]] || red "half $half measured $measured, and was to do ${said:-nobody knows how many}"
        whole="${said#* of }"
        printf '%s\n' "$measured" "$whole" "${#stills[@]}" "$of" >"$out/green"
        verdict="gui: green, half $half, $measured of $whole measurings within the numbers"
        other="$want/half-$((3 - ${half%/2}))/green"
        if [[ -f "$other" ]]; then
            { read -r others; read -r others_whole; read -r others_stills; read -r others_of; } <"$other"
            if [[ "$others_of" != "$of" ]]; then
                echo "gui: the other half in $want is of another tree, and is to be run again"
            elif [[ "$whole" -ne "$others_whole" || $((measured + others)) -ne "$whole" ]]; then
                red "the halves are not the whole: $measured of $whole and $others of $others_whole"
            elif [[ $((${#stills[@]} + others_stills)) -ne 12 ]]; then
                red "a still is missing"
            else
                verdict="gui: green, both halves, $whole measurings within the numbers"
            fi
        fi
        echo "$verdict"
        exit 0
    fi
    echo "gui: green, $measured measurings within the numbers"
    exit 0
fi
broken="$(grep -m1 -oE '^gui: [0-9]+ break a number' "$log" | grep -oE '[0-9]+')"
[[ -n "$broken" ]] && red "$broken of $measured measurings break a number"
stopped="$(grep -hm1 -E 'the measuring stopped' "$log")"
[[ -n "$stopped" ]] && red "${stopped#gui: }"
red "the measuring did not finish within $measure_timeout seconds"

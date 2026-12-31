#!/usr/bin/env bash
# Tests what tools/gui-check.sh says, against a stub Godot, dotnet and xvfb-run. Needs only bash and coreutils.
# tools/gui-check.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
total=0
passed=0
check() { # name, wanted exit code, wanted last line
    total=$((total + 1))
    if [[ "$status" -eq "$2" && "$last" == "$3" ]]; then
        passed=$((passed + 1))
        echo "ok   $1"
    else
        echo "FAIL $1: exit $status, \"$last\""
    fi
}

mkdir -p "$work/bin" "$work/icd"
echo '{}' >"$work/icd/lvp_icd.x86_64.json"
printf '#!/usr/bin/env bash\nexit "${BUILD:-0}"\n' >"$work/bin/dotnet"
printf '#!/usr/bin/env bash\nshift 3\nexec "$@"\n' >"$work/bin/xvfb-run"
cat >"$work/bin/godot" <<'STUB'
#!/usr/bin/env bash
[[ "$*" == *--import* ]] && exit 0
for arg in "$@"; do [[ "$arg" == --gui-out=* ]] && dir="${arg#--gui-out=}"; done
for arg in "$@"; do [[ "$arg" == --gui-half=* ]] && half="${arg#--gui-half=}"; done
mkdir -p "$dir"
# A half draws every other still, and says how many of all measurings it did: 3 and 2 of 5.
if [[ -n "${half-}" ]]; then
    [[ "$half" == 1/2 ]] && { stills="01 03 05 07 09 11"; lines=3; } || { stills="02 04 06 08 10"; lines=2; : >"$dir/1280x720-alt-12-x.png"; }
    [[ "$SAYS" == nostill ]] && stills="${stills#* }"
    for i in $stills; do : >"$dir/1280x720-first-$i-x.png"; done
    for ((i = 0; i < lines; i++)); do echo "gui: 1280x720 first $i things 0: ok"; done
    [[ "$SAYS" == bad ]] && { echo "gui: 1280x720 known 01 things 9: BREAKS at most 3 things"; echo "gui: 1 break a number"; exit 1; }
    [[ "$SAYS" == silent ]] || echo "gui: half $half took $((lines + ${MORE:-0})) of ${WHOLE:-5} measurings"
    echo "gui: all within the numbers"
    exit
fi
[[ "$SAYS" == nostill ]] || for i in 01 02 03 04 05 06 07 08 09 10 11; do : >"$dir/1280x720-first-$i-x.png"; done
: >"$dir/1280x720-alt-12-x.png"
echo "gui: 1280x720 first 01 empty hands things 0: ok"
case "$SAYS" in
    good | nostill) echo "gui: 1280x720 known 01 empty hands things 0: ok"; echo "gui: all within the numbers" ;;
    hangs) echo "gui: all within the numbers"; exec sleep 60 ;;
    bad) echo "gui: 1280x720 known 01 empty hands things 9: BREAKS at most 3 things"; echo "gui: 1 break a number"; exit 1 ;;
    shader) echo "SHADER ERROR: no"; echo "gui: all within the numbers" ;;
    stops) echo "gui: the measuring stopped: InvalidDataException: no ground"; exit 1 ;;
    slow) exec sleep 60 ;;
esac
STUB
chmod +x "$work/bin/"*
export PATH="$work/bin:$PATH" GODOT=godot VULKAN_ICD_DIRS="$work/icd" GUI_CHECK_GRACE=0

run() { # SAYS [HALF]
    SAYS="$1" bash "$here/gui-check.sh" "$work/out" ${2:+"$2"} >"$work/log" 2>&1
    status=$?
    last="$(tail -n 1 "$work/log")"
}
run good
check "all within" 0 "gui: green, 2 measurings within the numbers"
[[ "$(ls "$work/out/stills" | wc -l)" -eq 12 ]]; status=$?; last=""
check "the twelve stills" 0 ""
run hangs
check "Godot stays after its verdict" 0 "gui: green, 1 measurings within the numbers"
run bad
check "a number is broken" 1 "gui: red, 1 of 2 measurings break a number"
run shader
check "a shader does not compile" 1 "gui: red, a shader does not compile"
run stops
check "the measuring stops" 1 "gui: red, the measuring stopped: InvalidDataException: no ground"
run nostill
check "a still is missing" 1 "gui: red, a still is missing"

# Two halves in two jobs, whichever comes first.
run good 1/2
check "the first half" 0 "gui: green, half 1/2, 3 of 5 measurings within the numbers"
[[ "$(ls "$work/out/half-1/stills" | wc -l)" -eq 6 ]]; status=$?; last=""
check "its stills" 0 ""
run good 2/2
check "both halves, by the count" 0 "gui: green, both halves, 5 measurings within the numbers"
run good 1/2
check "both halves, the other way round" 0 "gui: green, both halves, 5 measurings within the numbers"
WHOLE=6 run good 2/2
check "the halves are of different wholes" 1 "gui: red, the halves are not the whole: 2 of 6 and 3 of 5"
WHOLE=6 run good 1/2
check "the halves are less than the whole" 1 "gui: red, the halves are not the whole: 3 of 6 and 2 of 6"
MORE=1 run good 1/2
check "a half did less than it was to" 1 "gui: red, half 1/2 measured 3, and was to do 4 of 5"
run silent 1/2
check "a half does not say how many" 1 "gui: red, half 1/2 measured 3, and was to do nobody knows how many"
run bad 1/2
check "a half breaks a number" 1 "gui: red, 1 of 4 measurings break a number"
run good 2/2
check "a red half is not half of a green whole" 0 "gui: green, half 2/2, 2 of 5 measurings within the numbers"
run nostill 1/2
check "the halves lack a still" 1 "gui: red, a still is missing"
run good 1/2
sed -i '$s/.*/another tree/' "$work/out/half-1/green"
run good 2/2
check "the other half is of another tree" 0 "gui: green, half 2/2, 2 of 5 measurings within the numbers"
bash "$here/gui-check.sh" "$work/out" 3/2 >/dev/null 2>&1
status=$? last=""
check "there is no third half" 2 ""
GUI_CHECK_TIMEOUT=2 run slow
check "it does not finish" 1 "gui: red, the measuring did not finish within 2 seconds"
BUILD=1 run good
check "the build fails" 1 "gui: red, the client did not build"
VULKAN_ICD_DIRS="$work" run good
check "no software renderer" 1 "gui: red, Mesa's software renderer (mesa-vulkan-drivers) is not installed"
bash "$here/gui-check.sh" >/dev/null 2>&1
status=$? last=""
check "used wrongly" 2 ""
bash "$here/gui-check.sh" "$here/../baselines/gui" >/dev/null 2>&1
status=$? last=""
check "baselines are locked" 2 ""
echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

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
mkdir -p "$dir"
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

run() { # SAYS
    SAYS="$1" bash "$here/gui-check.sh" "$work/out" >"$work/log" 2>&1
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

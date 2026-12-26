#!/usr/bin/env bash
# Tests tools/tool_paths.py, and that the tools that need no Blender ask it before they read, write or fetch. Needs python3 with numpy and the system's libsndfile; nothing goes out on the net.
# tools/tool-paths.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

total=0
passed=0
check() { # name, status of the condition (0 = ok)
    total=$((total + 1))
    if [[ "$2" -eq 0 ]]; then
        passed=$((passed + 1))
        echo "ok   $1"
    else
        echo "FAIL $1"
    fi
}

path() { python3 -I -B -c 'import sys; sys.path.append(sys.argv[1]); import tool_paths; print(tool_paths.allowed(*sys.argv[2:]))' "$here" "$@" 2>"$work/said"; }
refused() { # what must be said, then the command
    local said="$1"
    shift
    ! "$@" >"$work/out" 2>&1 && grep -qF "$said" "$work/out"
}
outside="is not in a folder that the tools are for"

[[ "$(path "$here/person/people.json")" == "$(realpath "$here/person/people.json")" ]]
check "a file in the repository is let through" $?
[[ "$(cd "$here" && path person/../sound new.wav)" == "$(realpath "$here/sound")/new.wav" ]]
check "a path of parts comes out as it really is, also for a file that is not there yet" $?
[[ "$(path "$work/a")" == "$(realpath "$work")/a" ]]
check "the temporary folder is let through" $?
! path /etc/hostname >/dev/null && grep -qF "$outside" "$work/said"
check "a path elsewhere is refused with a word" $?
! path "$here" ../../../../../../../../../etc/hostname >/dev/null && grep -qF "$outside" "$work/said"
check "a path that climbs out is refused" $?
ln -s /etc "$work/link"
! path "$work/link" hostname >/dev/null && grep -qF "$outside" "$work/said"
check "a link that leads out is refused" $?
! path "$HOME/.cache/gametest-work-beside/a" >/dev/null && grep -qF "$outside" "$work/said"
check "a folder whose name only begins as an allowed one's is refused" $?

refused "$outside" python3 -I -B "$here/sound/measure.py" /etc/hostname
check "measure.py refuses what lies elsewhere" $?
refused "$outside" python3 -I -B "$here/suits/finish.py" /etc/hostname "$work/a" "$work/b"
check "finish.py refuses what lies elsewhere" $?
for url in http://files.makehumancommunity.org/a.zip https://example.org/a.zip https://files.makehumancommunity.org@example.org/a.zip https://files.makehumancommunity.org:444/a.zip file:///etc/hostname; do
    refused "is not on a server that this is for" python3 -I -B "$here/person/range_zip.py" list "$url"
    check "range_zip.py refuses $url" $?
done

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

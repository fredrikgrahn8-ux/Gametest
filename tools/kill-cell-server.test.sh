#!/usr/bin/env bash
# Tests tools/kill-cell-server.sh against a stub gh, docker and sleep. Never runs the real ones, never really waits.
# tools/kill-cell-server.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/kill-cell-server.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

dir="$work/home/.cache/gametest/cluster/abc1234deadbeef"
mkdir -p "$work/bin" "$dir/presets"
touch "$dir/compose.yml"

# Stub gh: logged in, pull request 7 has the commit abc1234deadbeef.
cat >"$work/bin/gh" <<'STUB'
#!/usr/bin/env bash
[[ "$1" == "auth" ]] && exit 0
echo abc1234deadbeef
STUB
# Stub sleep: moves the fake clock forward instead of waiting. Stub date: "+%s" is the fake clock.
cat >"$work/bin/sleep" <<STUB
#!/usr/bin/env bash
echo \$(( \$(cat "$work/clock") + \${1%%.*} )) >"$work/clock"
STUB
cat >"$work/bin/date" <<STUB
#!/usr/bin/env bash
if [[ "\$*" == "+%s" ]]; then cat "$work/clock"; else /usr/bin/date "\$@"; fi
STUB
# Stub docker: the logs show each line in "$work/lines" ("<second> <text>") once the fake clock has passed its second.
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
if [[ "\$*" == *"ps -q"* ]]; then echo container1; exit 0; fi
if [[ "\$1" == "inspect" ]]; then echo "PRESET=/app/presets/\$PRESET_NAME.json"; exit 0; fi
if [[ "\$*" == *" logs "* ]]; then
    now=\$(( \$(cat "$work/clock") - \$(cat "$work/clock-start") ))
    while read -r at text; do (( at <= now )) && echo "cellserver-2  | \$text"; done <"$work/lines"
    exit 0
fi
exit 0
STUB
chmod +x "$work/bin/gh" "$work/bin/sleep" "$work/bin/date" "$work/bin/docker"
export PATH="$work/bin:$PATH" HOME="$work/home" PRESET_NAME=plain
echo '{ "silo": false }' >"$dir/presets/plain.json"
echo '{ "silo": true }' >"$dir/presets/silo.json"

total=0
passed=0
# run_case <name> <expected exit> <expected text>; the lines to show are in $work/lines.
run_case() {
    local name="$1" want_code="$2" want_text="$3"
    total=$((total + 1))
    echo 1000 >"$work/clock"
    echo 1000 >"$work/clock-start"
    local code=0
    out="$(bash "$script" 7 1 2>&1)" || code=$?
    if [[ "$code" == "$want_code" && "$out" == *"$want_text"* ]]; then
        passed=$((passed + 1))
        echo "ok   $name"
    else
        echo "FAIL $name (exit $code, wanted $want_code, text '$want_text')"
        echo "$out" | sed 's/^/     /'
    fi
}

# The seconds of a line count from the start of the script; the cell server is down for the first 8 of them.
echo "11 loads the save of cell server 1: 2 players, the newest 0.5 s old" >"$work/lines"
run_case "the lines come and are seen" 0 "seen: the save was loaded"

echo "33 loads the save of cell server 1: 2 players, the newest 0.5 s old" >"$work/lines"
run_case "a line after 25 seconds is seen" 0 "seen: the save was loaded"

echo "90 loads the save of cell server 1: 2 players, the newest 0.5 s old" >"$work/lines"
run_case "no line within 60 seconds is NOT seen" 1 "NOT seen within 60 s: nothing loaded the save of cell server 1"

echo "$passed/$total passed"
[[ "$passed" == "$total" ]]

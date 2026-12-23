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
cat >"$work/bin/gh" <<STUB
#!/usr/bin/env bash
[[ "\$1" == "auth" ]] && exit 0
cat "$work/sha"
STUB
# Stub sleep: moves the fake clock forward instead of waiting. Stub date: "+%s" is the fake clock.
cat >"$work/bin/sleep" <<STUB
#!/usr/bin/env bash
echo \$(( \$(cat "$work/clock") + \${1%%.*} )) >"$work/clock"
STUB
cat >"$work/bin/date" <<STUB
#!/usr/bin/env bash
if [[ "\$*" == "+%s" ]]; then cat "$work/clock"; elif [[ "\$*" == "-u +%Y-%m-%dT%H:%M:%SZ" ]]; then echo "T\$(cat "$work/clock")"; else /usr/bin/date "\$@"; fi
STUB
# Stub docker: the logs show each line in "$work/lines" ("<second> <text>") once the fake clock has passed its second.
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
echo "\$*" >>"$work/docker.log"
# The lookup asks for "<project> <folder>"; a line "frames:<folder>" in the running file is the frames cluster's.
if [[ "\$1" == "ps" ]]; then
    while read -r line; do
        project=gametest-play; [[ "\$line" == frames:* ]] && project=gametest-frames
        if [[ "\$*" == *'Label "com.docker.compose.project"'* ]]; then echo "\$project \${line#frames:}"; else echo "\${line#frames:}"; fi
    done <"$work/running"
    exit 0
fi
# Without -a a stopped service is left out: "services-all" (when it exists) is what -a answers.
if [[ "\$*" == *"--services"* ]]; then
    if [[ "\$*" == *" -a "* && -f "$work/services-all" ]]; then cat "$work/services-all"; else cat "$work/services"; fi
    exit 0
fi
if [[ "\$*" == *"ps -q servicehost"* || "\$*" == *"ps -q module-world"* ]]; then echo worldcontainer; exit 0; fi
if [[ "\$*" == *"ps -q"* ]]; then echo container1; exit 0; fi
# Only the world container has a PRESET, as in the compose files.
if [[ "\$1" == "inspect" ]]; then
    [[ "\$*" == *worldcontainer* ]] && echo "PRESET=/app/presets/\$PRESET_NAME.json"
    exit 0
fi
if [[ "\$*" == *" logs "* ]]; then
    # The fixture lines are written by cellserver-2: they are shown only when it is among the services asked for.
    [[ "\$*" == *cellserver-2* ]] || exit 0
    since=""
    while [[ \$# -gt 0 ]]; do [[ "\$1" == "--since" ]] && since="\${2#T}"; shift; done
    now=\$(( \$(cat "$work/clock") - \$(cat "$work/clock-start") ))
    while read -r at text; do
        (( at <= now )) || continue
        (( \$(cat "$work/clock-start") + at >= since )) && echo "cellserver-2  | \$text"
    done <"$work/lines"
    # A slow docker: when "logs-cost" exists, each logs call takes that many seconds of the fake clock.
    [[ -f "$work/logs-cost" ]] && echo \$(( \$(cat "$work/clock") + \$(cat "$work/logs-cost") )) >"$work/clock"
    exit 0
fi
exit 0
STUB
# Stub timeout: runs the command after its options; when "docker-hangs" exists, a docker call does not answer (exit code in the file, 124 or 137).
cat >"$work/bin/timeout" <<STUB
#!/usr/bin/env bash
while [[ "\$1" != docker ]]; do shift; done
[[ -f "$work/docker-hangs" ]] && exit "\$(cat "$work/docker-hangs")"
exec "\$@"
STUB
chmod +x "$work/bin/gh" "$work/bin/sleep" "$work/bin/date" "$work/bin/docker" "$work/bin/timeout"
export PATH="$work/bin:$PATH" HOME="$work/home" PRESET_NAME=plain
echo '{ "silo": false }' >"$dir/presets/plain.json"
echo '{ "silo": true }' >"$dir/presets/silo.json"

echo abc1234deadbeef >"$work/sha"
echo "$dir" >"$work/running"
: >"$work/docker.log"
printf '%s\n' nats servicehost gateway cellserver-1 cellserver-2 >"$work/services"
total=0
passed=0
# run_case <name> <expected exit> <expected text>; the lines to show are in $work/lines.
run_case() {
    local server="${server:-1}"
    local name="$1" want_code="$2" want_text="$3"
    total=$((total + 1))
    echo 1000 >"$work/clock"
    echo 1000 >"$work/clock-start"
    local code=0
    out="$(bash "$script" 7 "${server:-1}" ${kill_seconds:-} 2>&1)" || code=$?
    if [[ "$code" == "$want_code" && "$out" == *"$want_text"* ]]; then
        passed=$((passed + 1))
        echo "ok   $name"
    else
        echo "FAIL $name (exit $code, wanted $want_code, text '$want_text')"
        echo "$out" | sed 's/^/     /'
    fi
}

# The seconds of a line count from the start of the script; the cell server is down for the first 8 of them.
printf '%s\n' "11 loads the save of cell server 1: 2 players, the newest 0.5 s old" "12 drifts back to cell server 1" >"$work/lines"
run_case "the lines come and are seen" 0 "seen: the save was loaded"

printf '%s\n' "33 loads the save of cell server 1: 2 players, the newest 0.5 s old" "34 drifts back to cell server 1" >"$work/lines"
run_case "a line after 25 seconds is seen" 0 "seen: the save was loaded"

printf '%s\n' "90 loads the save of cell server 1: 2 players, the newest 0.5 s old" "91 drifts back to cell server 1" >"$work/lines"
run_case "no line within 60 seconds is NOT seen" 1 "NOT seen within 60 s: nothing loaded the save of cell server 1"

# The cluster that is running is found by what docker says, not by the pull request's commit.
other="$work/home/.cache/gametest/cluster/aaa1234cafe"
mkdir -p "$other" && touch "$other/compose.yml"
echo bbb1234deadbeef >"$work/sha"
echo "$other" >"$work/running"
printf '%s\n' "11 loads the save of cell server 1: 2 players, the newest 0.5 s old" "12 drifts back to cell server 1" >"$work/lines"
run_case "the running cluster is found after a new commit" 0 "the running cluster is commit aaa1234; the pull request is now at bbb1234"

other2="$work/home/.cache/gametest/cluster/fff1234frames"
mkdir -p "$other2" && touch "$other2/compose.yml"
printf '%s\n%s\n' "$other" "$other2" >"$work/running"
: >"$work/docker.log"
run_case "two running clusters are named, none is touched" 1 "aaa1234"
total=$((total + 1))
if [[ "$out" == *"fff1234"* ]] && ! grep -Eq 'kill|update|start' "$work/docker.log"; then
    passed=$((passed + 1))
    echo "ok   two running clusters: both named, nothing killed"
else
    echo "FAIL two running clusters: both named, nothing killed"
fi

: >"$work/running"
run_case "no running cluster" 1 "no cluster is running; start it with: tools/cluster.sh 7"

echo "$dir" >"$work/running"
echo abc1234deadbeef >"$work/sha"
# The save is loaded a few seconds after the kill, the drift back only after the restart: a long kill still waits for it.
printf '%s\n' "5 loads the save of cell server 1: 2 players, the newest 0.5 s old" "1203 drifts back to cell server 1" >"$work/lines"
kill_seconds=1200 run_case "a long kill still waits for the drift back" 0 "seen: the save was loaded and the cells drifted back"
if [[ "$out" != *"drifts back to cell server 1"* ]]; then
    passed=$((passed - 1))
    echo "FAIL a long kill still waits for the drift back (the drift line is not shown)"
fi

# The preset is read from the world container, and the silo has to be asked for after the restart.
printf '%s\n' "11 loads the save of cell server 1: 2 players, the newest 0.5 s old" "12 drifts back to cell server 1" "14 loads the silo of cell server 1" >"$work/lines"
PRESET_NAME=silo run_case "a silo preset waits for the silo after the restart" 0 "seen: the save was loaded, the cells drifted back and the silo with them"
# The full form has no servicehost: the world and saving modules say what the cluster did, and there are three servers.
echo "$dir" >"$work/running"
echo abc1234deadbeef >"$work/sha"
printf '%s\n' nats module-world module-saving gateway cellserver-1 cellserver-2 cellserver-3 >"$work/services"
printf '%s\n' "11 loads the save of cell server 3: 2 players, the newest 0.5 s old" "12 drifts back to cell server 3" >"$work/lines"
: >"$work/docker.log"
server=3 run_case "the full form reads the world and saving modules" 0 "seen: the save was loaded"
total=$((total + 1))
if grep -E ' logs ' "$work/docker.log" | grep -q 'module-world module-saving' \
    && ! grep -E ' logs ' "$work/docker.log" | grep -q servicehost; then
    passed=$((passed + 1))
    echo "ok   the full form's logs come from module-world and module-saving"
else
    echo "FAIL the full form's logs come from module-world and module-saving"
fi

printf '%s\n' nats servicehost gateway cellserver-1 cellserver-2 >"$work/services"
server=3 run_case "server 3 in the small form is refused" 1 "the small form has cell servers 1 and 2"

# The other cell server (cellserver-2, which writes the save line) is stopped when the script starts: 'ps --services'
# leaves it out and 'ps -a --services' lists it, and its logs must still be read.
printf '%s\n' nats servicehost gateway cellserver-1 >"$work/services"
printf '%s\n' nats servicehost gateway cellserver-1 cellserver-2 >"$work/services-all"
printf '%s\n' "11 loads the save of cell server 1: 2 players, the newest 0.5 s old" "12 drifts back to cell server 1" >"$work/lines"
run_case "a stopped cell server is still read" 0 "seen: the save was loaded"
rm -f "$work/services-all"
printf '%s\n' nats servicehost gateway cellserver-1 cellserver-2 >"$work/services"

# A full-form module that is stopped (listed only by -a) does not make a small cluster full: the running services say
# which form it is.
printf '%s\n' nats servicehost gateway cellserver-1 cellserver-2 >"$work/services"
printf '%s\n' nats servicehost module-world gateway cellserver-1 cellserver-2 >"$work/services-all"
printf '%s\n' "11 loads the save of cell server 1: 2 players, the newest 0.5 s old" "12 drifts back to cell server 1" >"$work/lines"
: >"$work/docker.log"
run_case "a stale full-form module does not make a small cluster full" 0 "seen: the save was loaded and the cells drifted back"
if ! grep -E ' logs ' "$work/docker.log" | grep -q servicehost \
    || grep -E ' logs ' "$work/docker.log" | grep -q module-world; then
    passed=$((passed - 1))
    echo "FAIL a stale full-form module does not make a small cluster full (the logs name module-world)"
fi
rm -f "$work/services-all"

# Docker that does not answer ends the script with a plain message and kills nothing.
: >"$work/docker.log"
echo 124 >"$work/docker-hangs"
run_case "Docker that does not answer is named" 1 "Docker did not answer within 10 s; is Docker running? (try: docker ps)"
if grep -q 'kill' "$work/docker.log"; then
    passed=$((passed - 1))
    echo "FAIL Docker that does not answer is named (a kill was sent)"
fi
rm -f "$work/docker-hangs"

# Docker that ignores the stop is ended by the timeout's -k KILL (exit 137) and is named the same way.
: >"$work/docker.log"
echo 137 >"$work/docker-hangs"
run_case "Docker that ignores the stop is named too" 1 "Docker did not answer within 10 s; is Docker running? (try: docker ps)"
if grep -q 'kill' "$work/docker.log"; then
    passed=$((passed - 1))
    echo "FAIL Docker that ignores the stop is named too (a kill was sent)"
fi
rm -f "$work/docker-hangs"

# Every docker call takes 30 s of the fake clock, so the loop's two reads end exactly at the 60 s deadline; the drift
# line comes at that second and is only in the read after the loop.
printf '%s\n' "5 loads the save of cell server 1: 2 players, the newest 0.5 s old" "68 drifts back to cell server 1" >"$work/lines"
echo 30 >"$work/logs-cost"
run_case "a line in the last second is still read" 0 "seen: the save was loaded and the cells drifted back"
rm -f "$work/logs-cost"

# The frames cluster (draw-frames.sh) has a gateway too; it is not a play cluster.
echo "frames:$other2" >"$work/running"
run_case "a frames cluster alone is not taken for a play cluster" 1 "no cluster is running; start it with: tools/cluster.sh 7"
echo "$dir" >"$work/running"

echo "$passed/$total passed"
[[ "$passed" == "$total" ]]

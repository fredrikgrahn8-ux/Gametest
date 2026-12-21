#!/usr/bin/env bash
# Tests tools/freeze-cell-server.sh against a stub gh, docker and sleep. Never runs the real ones, never really waits.
# tools/freeze-cell-server.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/freeze-cell-server.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

dir="$work/home/.cache/gametest/cluster/abc1234deadbeef"
mkdir -p "$work/bin" "$dir"
touch "$dir/compose.yml"

cat >"$work/bin/gh" <<STUB
#!/usr/bin/env bash
[[ "\$1" == "auth" ]] && exit 0
echo abc1234deadbeef
STUB
cat >"$work/bin/sleep" <<STUB
#!/usr/bin/env bash
exit 0
STUB
# Stub docker: the running project is in "$work/running"; "$work/container" is what 'ps -q' answers.
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
echo "\$*" >>"$work/docker.log"
# "$work/running" (when it exists) lists the folders, one per line.
if [[ "\$1" == "ps" ]]; then
    if [[ -f "$work/running" ]]; then list="\$(cat "$work/running")"; else list="$dir"; fi
    while read -r line; do
        if [[ "\$*" == *'Label "com.docker.compose.project"'* ]]; then echo "gametest-play \$line"; else echo "\$line"; fi
    done <<<"\$list"
    exit 0
fi
if [[ "\$*" == *"--services"* ]]; then printf '%s\n' nats servicehost gateway cellserver-1 cellserver-2; exit 0; fi
if [[ "\$*" == *"ps -q"* ]]; then cat "$work/container"; exit 0; fi
exit 0
STUB
chmod +x "$work/bin/gh" "$work/bin/sleep" "$work/bin/docker"
export PATH="$work/bin:$PATH" HOME="$work/home"

total=0
passed=0
# run_case <name> <expected exit> <expected text>
run_case() {
    local name="$1" want_code="$2" want_text="$3"
    total=$((total + 1))
    local code=0
    out="$(bash "$script" 7 "${server:-1}" 2>&1)" || code=$?
    if [[ "$code" == "$want_code" && "$out" == *"$want_text"* ]]; then
        passed=$((passed + 1))
        echo "ok   $name"
    else
        echo "FAIL $name (exit $code, wanted $want_code, text '$want_text')"
        echo "$out" | sed 's/^/     /'
    fi
}

: >"$work/docker.log"
echo container1 >"$work/container"
run_case "freeze with a container pauses and wakes it" 0 "cellserver-1 woke up"

: >"$work/docker.log"
: >"$work/container"
run_case "freeze with no container says so" 1 "the cluster has no container for cellserver-1; is it running?"
total=$((total + 1))
if ! grep -q 'pause' "$work/docker.log"; then
    passed=$((passed + 1))
    echo "ok   freeze with no container pauses nothing"
else
    echo "FAIL freeze with no container pauses nothing"
fi

# Two clusters running: both are named and nothing is paused.
other="$work/home/.cache/gametest/cluster/aaa1234cafe"
mkdir -p "$other" && touch "$other/compose.yml"
printf '%s\n%s\n' "$dir" "$other" >"$work/running"
: >"$work/docker.log"
echo container1 >"$work/container"
run_case "two running clusters are named, none is paused" 1 "more than one cluster is running"
if [[ "$out" != *"abc1234"* || "$out" != *"aaa1234"* ]] || grep -q 'pause' "$work/docker.log"; then
    passed=$((passed - 1))
    echo "FAIL two running clusters are named, none is paused (not both named, or something was paused)"
fi
rm -f "$work/running"

# Server 3 does not exist in the small form.
: >"$work/docker.log"
server=3 run_case "server 3 in the small form is refused" 1 "the small form has cell servers 1 and 2"

echo "$passed/$total passed"
[[ "$passed" == "$total" ]]

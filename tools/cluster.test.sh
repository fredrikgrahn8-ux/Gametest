#!/usr/bin/env bash
# Tests whose pull requests are taken, the preset check and FETCH_ONLY of tools/cluster.sh against a stub gh and a stub docker. Never runs the real ones.
# tools/cluster.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/cluster.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

sha=abc1234deadbeef
dir="$work/home/.cache/gametest/cluster/$sha"
mkdir -p "$work/bin" "$dir/presets"
touch "$dir/compose.yml" "$dir/compose.full.yml" "$dir/presets/across-the-border.json" "$dir/presets/silo-kill.json"

# Stub gh: what GitHub says of a pull request is in "pull", and the script's own filter is put to it. Each call is noted.
from() { # head.repo, as JSON
    printf '{"head":{"sha":"%s","ref":"fredrikgrahn8-ux/Gametest","label":"fredrikgrahn8-ux:main","repo":%s},"base":{"repo":{"full_name":"fredrikgrahn8-ux/Gametest"}}}\n' "$sha" "$1" >"$work/pull"
}
from '{"full_name":"fredrikgrahn8-ux/Gametest"}'
cat >"$work/bin/gh" <<STUB
#!/usr/bin/env bash
echo "\$1 \$2" >>"$work/gh.log"
if [[ "\$1" == "api" ]]; then
    [[ -e "$work/pull" && "\$3" == --jq ]] || exit 1
    jq -r "\$4" "$work/pull"
fi
if [[ "\$1 \$2" == "run list" ]]; then cat "$work/ci-run" 2>/dev/null; fi
if [[ "\$1 \$2" == "run download" ]]; then touch "\${*: -1}/compose.yml"; echo "downloaded"; fi
exit 0
STUB
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
if [[ "\$1 \$2" == "ps --filter" ]]; then
    [[ -e "$work/gateway-projects" ]] && cat "$work/gateway-projects"
    exit 0
fi
echo "docker \$*" >>"$work/docker.log"
exit 0
STUB
chmod +x "$work/bin/gh" "$work/bin/docker"
export PATH="$work/bin:$PATH" HOME="$work/home"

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

# Only a pull request whose commit is in this repository: anybody can open one from a copy, with a run of CI of their own that
# succeeds, and what is fetched here is run. Whatever is asked for, and with the build there already, nothing is fetched or run.
theirs="pull request #5 is not from fredrikgrahn8-ux/Gametest itself: its build is not fetched and not run"
for other in '{"full_name":"somebody/Gametest"}' '{"full_name":"fredrikgrahn8-ux/Gametest2"}' '{"full_name":null}' '{}' null; do
    from "$other"
    for way in "FETCH_ONLY=1" "FORM=small" "FORM=full"; do
        rm -f "$work/gh.log"
        out="$(env "$way" "$script" 5 2>&1)"
        rc=$?
        [[ $rc -eq 1 && "$out" == "$theirs" && ! -e "$work/docker.log" ]] && ! grep -q "^run " "$work/gh.log"
        check "refused, with $way: a pull request whose repository is $other" $?
    done
done
mv "$dir" "$dir.kept"
rm -f "$work/gh.log"
echo 77 >"$work/ci-run"
out="$(FETCH_ONLY=1 "$script" 5 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == "$theirs" && ! -e "$dir" ]] && ! grep -q "^run " "$work/gh.log"
check "and its build is not downloaded when it is not there" $?
rm -f "$work/ci-run"
mv "$dir.kept" "$dir"
rm "$work/pull"
out="$("$script" 5 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == "pull request #5 was not found in fredrikgrahn8-ux/Gametest" ]]
check "one that is not there is said not to be found" $?
from '{"full_name":"fredrikgrahn8-ux/Gametest"}'

out="$("$script" 5 silo-kil 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == *"there is no preset 'silo-kil'; the presets are: across-the-border, silo-kill" && ! -e "$work/docker.log" ]]
check "an unknown preset is refused and the names are listed" $?

for bad in ../x a/b; do
    out="$("$script" 5 "$bad" 2>&1)"
    rc=$?
    [[ $rc -eq 1 && "$out" == *"there is no preset '$bad'; the presets are: across-the-border, silo-kill" && ! -e "$work/docker.log" ]]
    check "refuses a preset with a slash or dots: $bad" $?
done

out="$("$script" 5 silo-kill 2>&1)"
rc=$?
grep -q "docker compose -f compose.yml up" "$work/docker.log" 2>/dev/null
check "a known preset starts" $?

# FETCH_ONLY=1: the build is there and its folder is printed, and nothing is started or taken down, whatever runs.
rm -f "$work/docker.log"
echo "gametest-frames" >"$work/gateway-projects"
out="$(FETCH_ONLY=1 "$script" 5 2>"$work/err")"
rc=$?
[[ $rc -eq 0 && "$out" == "$dir" && ! -s "$work/err" && ! -e "$work/docker.log" ]]
check "FETCH_ONLY=1 prints the build's folder and starts nothing" $?
rm -f "$work/gateway-projects"
rm -rf "$dir.kept"
mv "$dir" "$dir.kept"
out="$(FETCH_ONLY=1 "$script" 5 2>"$work/err")"
rc=$?
[[ $rc -eq 1 && -z "$out" && "$(cat "$work/err")" == *"has no successful run of ci.yml"* && ! -e "$work/docker.log" ]]
check "FETCH_ONLY=1 without a build says why, and prints no folder" $?
echo 77 >"$work/ci-run"
out="$(FETCH_ONLY=1 "$script" 5 2>"$work/err")"
rc=$?
[[ $rc -eq 0 && "$out" == "$dir" && -f "$dir/compose.yml" && ! -e "$work/docker.log" ]]
check "FETCH_ONLY=1 downloads the build that is not there" $?
rm -rf "$dir" "$work/ci-run"
mv "$dir.kept" "$dir"
out="$(FETCH_ONLY=yes "$script" 5 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == "FETCH_ONLY must be 0 or 1, but it is 'yes'" && ! -e "$work/docker.log" ]]
check "another FETCH_ONLY is refused" $?
out="$(FETCH_ONLY=0 "$script" 5 2>&1)"
grep -q "docker compose -f compose.yml up" "$work/docker.log" 2>/dev/null
check "FETCH_ONLY=0 starts as before" $?

# A gateway of any running cluster makes the start busy; a stopped one does not.
rm -f "$work/docker.log"
echo "gametest-frames" >"$work/gateway-projects"
out="$("$script" 5 silo-kill 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == *"busy: a cluster is already running on this machine (project gametest-frames); wait until it has stopped, then start again" && ! -e "$work/docker.log" ]]
check "a cluster running anywhere makes the start busy" $?

rm -f "$work/gateway-projects"
out="$("$script" 5 silo-kill 2>&1)"
grep -q "docker compose -f compose.yml up" "$work/docker.log" 2>/dev/null
check "a cluster started by play itself is not busy after it stopped" $?

rm -f "$work/docker.log"
out="$("$script" 5 silo-kill 2>&1)"
grep -q "docker compose -f compose.yml up --remove-orphans" "$work/docker.log" 2>/dev/null
check "the start removes the other form's containers" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

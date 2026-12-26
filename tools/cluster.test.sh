#!/usr/bin/env bash
# Tests the preset check of tools/cluster.sh against a stub gh and a stub docker. Never runs the real ones.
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

cat >"$work/bin/gh" <<STUB
#!/usr/bin/env bash
[[ "\$1" == "api" ]] && echo "$sha"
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
export PATH="$work/bin:$PATH" HOME="$work/home" KEPT_WORLDS="$work/worlds" KEPT_FREE_MB=5000
unset WORLD WORLD_NEW FORM SHADOWS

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

# A named world (tools/kept-world.sh, tested in kept-world.test.sh) changes nothing for a start without a name.
rm -f "$work/docker.log"
out="$("$script" 5 2>&1)"
rc=$?
[[ $rc -eq 0 && ! -e "$KEPT_WORLDS" && "$(cat "$work/docker.log")" == "docker compose -f compose.yml down -v
docker compose -f compose.yml up --remove-orphans" ]]
check "without a name the calls to docker are as before" $?

# The database that the stub docker is asked to make.
touch "$dir/compose.world.yml"
echo 1 >"$dir/world-form"
cat >"$work/bin/docker.world" <<STUB
#!/usr/bin/env bash
[[ "\$*" == *docker-ensure-initdb.sh* ]] && echo 17 >"\$WORLD_DATA/PG_VERSION"
exec "$work/bin/docker.plain" "\$@"
STUB
chmod +x "$work/bin/docker.world"
mv "$work/bin/docker" "$work/bin/docker.plain"
mv "$work/bin/docker.world" "$work/bin/docker"
rm -f "$work/docker.log"
out="$(WORLD=fjord WORLD_NEW=1 "$script" 5 silo-kill 2>&1)"
rc=$?
files="-f compose.yml -f compose.world.yml"
[[ $rc -eq 0 && "$(grep -v "docker ps" "$work/docker.log")" == "docker compose $files config --images postgres
docker compose $files run --rm --no-deps --entrypoint docker-ensure-initdb.sh postgres
docker compose $files down -v
docker compose $files up --remove-orphans" ]]
check "with a name both files are read" $?
[[ "$(tail -n 1 <<<"$out")" == "the cluster has stopped; start it again with: WORLD=fjord tools/cluster.sh 5 silo-kill" ]]
check "the line that says how to start again names the world, without WORLD_NEW" $?

mkdir -p "$work/installed"
cp "$script" "$work/installed/cluster.sh"
rm -f "$work/docker.log"
out="$(WORLD=fjord "$work/installed/cluster.sh" 5 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == "kept-world.sh is not beside cluster.sh; install it too" && ! -e "$work/docker.log" ]]
check "without kept-world.sh beside it, a named world is refused" $?
"$work/installed/cluster.sh" 5 >/dev/null 2>&1
grep -q "docker compose -f compose.yml up" "$work/docker.log" 2>/dev/null
check "without kept-world.sh beside it, a start without a name is as before" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

#!/usr/bin/env bash
# Tests tools/publish-cluster.sh in a fake repo with a stub dotnet. Never runs the real dotnet.
# tools/publish-cluster.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

repo="$work/repo"
mkdir -p "$work/bin" "$repo/tools" "$repo/cluster/presets"
cp "$here/publish-cluster.sh" "$repo/tools/publish-cluster.sh"
echo bots >"$repo/tools/economy-bots.sh"
chmod +x "$repo/tools/economy-bots.sh"
echo compose >"$repo/cluster/compose.yml"
echo full >"$repo/cluster/compose.full.yml"
echo world >"$repo/cluster/compose.world.yml"
echo 1 >"$repo/cluster/world-form"
echo one >"$repo/cluster/presets/one.json"
echo two >"$repo/cluster/presets/two.json"

cat >"$work/bin/dotnet" <<STUB
#!/usr/bin/env bash
echo "dotnet \$*" >>"$work/dotnet.log"
out=""
while [[ \$# -gt 0 ]]; do
    [[ "\$1" == "-o" ]] && out="\$2"
    shift
done
[[ -n "\$out" ]] && mkdir -p "\$out"
exit 0
STUB
chmod +x "$work/bin/dotnet"
export PATH="$work/bin:$PATH"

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

out="$work/out"
mkdir -p "$out/presets"
echo stale >"$out/presets/old.json"
"$repo/tools/publish-cluster.sh" "$out" >"$work/run.log" 2>&1
status=$?

[[ $status -eq 0 && "$(grep -c '^dotnet publish ' "$work/dotnet.log")" -eq 5 ]]
check "publishes five programs" $?
[[ -d "$out/gateway" && -d "$out/cellserver" && -d "$out/servicehost" && -d "$out/bot" && -d "$out/botcheck" ]]
check "each program lands in its own folder" $?
[[ -f "$out/compose.yml" && -f "$out/compose.full.yml" ]]
check "copies the compose files" $?
[[ "$(cat "$out/compose.world.yml" 2>/dev/null)" == world && "$(cat "$out/world-form" 2>/dev/null)" == 1 ]]
check "the world's compose file and form are published" $?
[[ -f "$out/presets/one.json" && -f "$out/presets/two.json" ]]
check "copies the presets" $?
[[ ! -e "$out/presets/old.json" ]]
check "an old preset is removed" $?

[[ -x "$out/economy-bots.sh" && "$(cat "$out/economy-bots.sh")" == bots ]]
check "copies the evening's bots' script, which can be run from there" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

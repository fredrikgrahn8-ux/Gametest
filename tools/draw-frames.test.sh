#!/usr/bin/env bash
# Tests tools/draw-frames.sh against stub docker, godot, dotnet and timeout. Never runs the real ones.
set -u
script="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/draw-frames.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$work/bin" "$work/cluster/presets"

# Stub docker: logs its arguments; "compose config --services" names one cell server; the gateway listens at once.
# The stub godot (the partner) quits at once, so the script ends early ("partner quit"), and its cleanup runs the
# last down.
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
echo "docker \$*" >>"$work/docker.log"
[[ "\$*" == *"config --services"* ]] && printf 'gateway\ncellserver-1\n'
[[ "\$*" == *"logs"* ]] && echo "listening on udp"
exit 0
STUB
for tool in godot dotnet; do
    printf '#!/usr/bin/env bash\nexit 0\n' >"$work/bin/$tool"
done
chmod +x "$work"/bin/*
: >"$work/cluster/compose.yml"
echo '{"checkpoints":[{"name":"start"}]}' >"$work/cluster/presets/two-close.json"

passed=0
total=0
check() { # name, status of the condition (0 = ok)
    total=$((total + 1))
    if [[ $2 -eq 0 ]]; then passed=$((passed + 1)); echo "ok   $1"; else echo "FAIL $1"; fi
}

# Case: both down calls (the one before up and the cleanup one) remove the project's volumes.
: >"$work/docker.log"
PATH="$work/bin:$PATH" GODOT="$work/bin/godot" bash "$script" "$work/cluster" "$work/out" two-close >"$work/out1" 2>&1 </dev/null
downs="$(grep -c "^docker compose -p gametest-frames down -v$" "$work/docker.log")"
[[ "$downs" -eq 2 ]]
check "both down calls carry -v and -p gametest-frames" $?
! grep " down" "$work/docker.log" | grep -qv -e " -p gametest-frames " -e " -v$"
check "no down call lacks the project or -v" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

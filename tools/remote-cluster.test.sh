#!/usr/bin/env bash
# Tests tools/remote-cluster.sh against a stub cluster.sh and a stub docker. Never runs the real ones.
# tools/remote-cluster.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/remote-cluster.sh"
work="$(mktemp -d)"
cleanup() {
    pkill -f "$work/" 2>/dev/null || true
    rm -rf "$work"
}
trap cleanup EXIT

dir="$work/home/.cache/gametest/cluster/abc1234deadbeef"
mkdir -p "$work/bin" "$dir" "$work/run"
touch "$dir/compose.yml" "$dir/compose.full.yml"

# Stub docker: records its arguments and directory; "compose logs" says the gateway listens unless told not to.
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
echo "\$PWD docker \$*" >>"$work/docker.log"
if [[ "\$*" == *" logs "* ]]; then
    [[ -e "$work/never-ready" ]] || echo "gateway-1  | listening on udp 0.0.0.0:7777"
fi
exit 0
STUB
# Stub cluster.sh: prints cluster.sh's lines, then sleeps; SIGINT stops it, as Compose's up does.
cat >"$work/cluster-stub.sh" <<STUB
#!/usr/bin/env bash
trap 'echo "the cluster has stopped"; echo "interrupted \$*" >>"$work/interrupted.log"; exit 0' INT
echo "\$FORM \$*" >>"$work/started.log"
echo "cluster of pull request #\$1, commit abc1234, on 10.0.0.1:7777"
echo "shadows travel through nats"
while true; do sleep 0.2; done
STUB
chmod +x "$work/bin/docker" "$work/cluster-stub.sh"

export PATH="$work/bin:$PATH" HOME="$work/home" CLUSTER_SH="$work/cluster-stub.sh" XDG_RUNTIME_DIR="$work/run"
unset SSH_ORIGINAL_COMMAND
export CLUSTER_READY_SECONDS=4 CLUSTER_STOP_SECONDS=5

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
# A background job of a script without job control starts with SIGINT ignored; sshd does not do that.
left_running() { pgrep -f "$work/cluster-stub.sh" >/dev/null; }

# Refused lines: one line "refused", exit 1, nothing runs.
refused=(
    'cluster 28; rm -rf ~'
    'cluster $(id)'
    'cluster 28 small ../x'
    'cluster 28 full a b'
    'ls'
    'cluster 1234567'
    'cluster 28 medium'
    $'cluster 28\nrm -rf ~'
    'cluster 28 small -x'
    ''
)
for line in "${refused[@]}"; do
    out="$("$script" "$line" </dev/null 2>&1)"
    rc=$?
    [[ "$out" == "refused" && $rc -eq 1 && ! -e "$work/started.log" ]]
    check "refused: ${line//$'\n'/\\n}" $?
done
out="$(SSH_ORIGINAL_COMMAND='cluster $(id)' "$script" </dev/null 2>&1)"
[[ "$out" == "refused" ]]
check "refused through SSH_ORIGINAL_COMMAND" $?

# A good line: ready, then closed input: stopped, down recorded for that directory only.
fifo="$work/in1"
mkfifo "$fifo"
set -m
"$script" "cluster 28 full three-corner" <"$fifo" >"$work/out1" 2>&1 &
set +m
pid1=$!
exec 7>"$fifo"
for _ in $(seq 40); do grep -qx ready "$work/out1" 2>/dev/null && break; sleep 0.2; done
grep -qx ready "$work/out1"
check "good line prints ready" $?
grep -q "commit abc1234" "$work/out1"
check "the cluster's lines are passed on" $?
[[ "$(cat "$work/started.log")" == "full 28 three-corner" ]]
check "cluster.sh started with FORM, pull request and preset" $?

# A second start while the first holds the lock.
out="$("$script" "cluster 29" </dev/null 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == *busy* && $(wc -l <"$work/started.log") -eq 1 ]]
check "second start refused as busy" $?
left_running
check "the first cluster keeps running after the refusal" $?

exec 7>&-
wait "$pid1"
rc=$?
[[ $rc -eq 0 ]] && grep -qx stopped "$work/out1"
check "closed input prints stopped" $?
grep -q "abc1234deadbeef docker compose -f compose.full.yml down" "$work/docker.log"
check "docker compose down in the cluster's directory with the form's file" $?
[[ -e "$work/interrupted.log" ]]
check "SIGINT reached cluster.sh" $?
! left_running
check "nothing left running after stopped" $?
! grep -v -e " logs " -e " down" "$work/docker.log" | grep -q .
check "docker was only used for logs and down" $?

# Never ready (input kept open): not ready, exit 1, nothing left.
touch "$work/never-ready"
fifo3="$work/in3"
mkfifo "$fifo3"
exec 6<>"$fifo3"
out="$("$script" "cluster 30" <"$fifo3" 2>&1)"
rc=$?
exec 6>&-
[[ $rc -eq 1 && "$out" == *"not ready"* && "$out" != *$'\nready'* ]]
check "never ready: not ready and exit 1" $?
! left_running
check "never ready: nothing left running" $?

# Input closed before ready: nothing left.
out="$("$script" "cluster 31" </dev/null 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" != *$'\nready'* ]] && ! left_running
check "input closed before ready: nothing left" $?
rm -f "$work/never-ready"

# The lock is free again after a stop.
fifo2="$work/in2"
mkfifo "$fifo2"
set -m
"$script" "cluster 32" <"$fifo2" >"$work/out2" 2>&1 &
set +m
pid2=$!
exec 8>"$fifo2"
for _ in $(seq 40); do grep -qx ready "$work/out2" 2>/dev/null && break; sleep 0.2; done
grep -qx ready "$work/out2"
check "a new cluster starts after the old one stopped" $?
exec 8>&-
wait "$pid2"

echo "ok $passed of $total"
[[ $passed -eq $total ]]

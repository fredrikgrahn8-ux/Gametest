#!/usr/bin/env bash
# Tests tools/remote-cluster.sh against a stub cluster.sh, stub economy bots and a stub docker. Never runs the real ones.
# tools/remote-cluster.test.sh
set -uo pipefail
trap "" PIPE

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
if [[ "\$1 \$2" == "ps --filter" ]]; then
    [[ -e "$work/gateway-projects" ]] && cat "$work/gateway-projects"
    exit 0
fi
echo "\$PWD docker \$*" >>"$work/docker.log"
if [[ "\$1 \$2" == "ps -aq" ]]; then
    [[ -e "$work/left-behind" ]] && echo c0ffee
    exit 0
fi
if [[ "\$1 \$2" == "ps --format" ]]; then
    [[ -e "$work/ps-output" ]] && cat "$work/ps-output"
    exit 0
fi
if [[ "\$*" == *" logs "* ]]; then
    [[ -e "$work/never-ready" || "\$*" != *" --since "* ]] || echo "gateway-1  | listening on udp 0.0.0.0:7777"
fi
exit 0
STUB
# Stub cluster.sh: prints cluster.sh's lines, then sleeps; SIGINT stops it, as Compose's up does.
cat >"$work/cluster-stub.sh" <<STUB
#!/usr/bin/env bash
# Knows worlds, as a cluster.sh that names kept-world.sh does.
trap 'echo "the cluster has stopped"; echo "interrupted \$*" >>"$work/interrupted.log"; exit 0' INT
echo "\$FORM \$*" >>"$work/started.log"
echo "world=\${WORLD-} new=\${WORLD_NEW-}" >"$work/world"
echo "cluster of pull request #\$1, commit abc1234, on 10.0.0.1:7777"
echo "shadows travel through nats"
if [[ -n "\${WORLD-}" ]]; then echo "a new world, \"\$WORLD\""; fi
if [[ -e "$work/flood" ]]; then
    while [[ ! -e "$work/ready-was-read" ]]; do sleep 0.1; done
    yes flood-line | head -n 20000
fi
while true; do sleep 0.2; done
STUB
chmod +x "$work/bin/docker" "$work/cluster-stub.sh"

export PATH="$work/bin:$PATH" HOME="$work/home" CLUSTER_SH="$work/cluster-stub.sh" XDG_RUNTIME_DIR="$work/run"
unset SSH_ORIGINAL_COMMAND
export CLUSTER_READY_SECONDS=15 CLUSTER_STOP_SECONDS=5 CLUSTER_HEARTBEAT_SECONDS=60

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
    'cluster 28 '
    ' cluster 28'
    'cluster 28 '$'\t'
    'cluster 28 three-corner'
    'cluster 28 world'
    'cluster 28 world '
    'cluster 28 world Fjord'
    'cluster 28 world -a'
    'cluster 28 world a/b'
    'cluster 28 world fjord;id'
    $'cluster 28 world fjord\nid'
    'cluster 28 world fjord old'
    'cluster 28 world fjord new new'
    'cluster 28 world fjord small'
    "cluster 28 world $(printf 'a%.0s' {1..33})"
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
# In a locale where a letter such as å lies between a and z. On a machine without it these pass as plain C does.
for line in 'cluster 28 world å' 'cluster 28 small å' 'cluster ٣'; do
    out="$(LC_ALL=en_US.UTF-8 "$script" "$line" </dev/null 2>&1)"
    rc=$?
    [[ "${out##*$'\n'}" == "refused" && $rc -eq 1 && ! -e "$work/started.log" ]]
    check "refused in en_US.UTF-8: $line" $?
done

# A good line: ready, then closed input: stopped, down recorded for that directory only.
fifo="$work/in1"
mkfifo "$fifo"
set -m
"$script" "cluster 28 full three-corner" <"$fifo" >"$work/out1" 2>&1 &
set +m
pid1=$!
exec 7>"$fifo"
for _ in $(seq 75); do grep -qx ready "$work/out1" 2>/dev/null && break; sleep 0.2; done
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
grep -q "abc1234deadbeef docker compose -f compose.full.yml down -v --remove-orphans$" "$work/docker.log"
check "stopping removes the cluster's volumes" $?
[[ -e "$work/interrupted.log" ]]
check "SIGINT reached cluster.sh" $?
! left_running
check "nothing left running after stopped" $?
! grep -v -e " logs " -e " down" -e "ps --format" "$work/docker.log" | grep -q .
check "docker was only used for logs and down" $?

# Never ready (input kept open): not ready, exit 1, nothing left.
touch "$work/never-ready"
fifo3="$work/in3"
mkfifo "$fifo3"
exec 6<>"$fifo3"
out="$(CLUSTER_READY_SECONDS=4 "$script" "cluster 30" <"$fifo3" 2>&1)"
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
for _ in $(seq 75); do grep -qx ready "$work/out2" 2>/dev/null && break; sleep 0.2; done
grep -qx ready "$work/out2"
check "a new cluster starts after the old one stopped" $?
exec 8>&-
wait "$pid2"

# Heartbeat: "alive" lines keep it up, other lines do not count, then silence stops it.
export CLUSTER_HEARTBEAT_SECONDS=3
fifo4="$work/in4"
mkfifo "$fifo4"
set -m
"$script" "cluster 33" <"$fifo4" >"$work/out4" 2>&1 &
pid4=$!
set +m
exec 5>"$fifo4"
for _ in $(seq 75); do grep -qx ready "$work/out4" 2>/dev/null && break; sleep 0.2; done
for _ in 1 2 3 4 5; do echo alive >&5; sleep 1; done
left_running
check "heartbeat: alive lines keep the cluster up past the timeout" $?
for _ in 1 2 3 4 5 6; do echo "noise" >&5 2>/dev/null; sleep 1; done
for _ in $(seq 20); do kill -0 "$pid4" 2>/dev/null || break; sleep 0.5; done
! kill -0 "$pid4" 2>/dev/null && grep -qx stopped "$work/out4" && ! left_running
check "heartbeat: no alive line for the timeout stops the cluster (input still open)" $?
exec 5>&-
wait "$pid4" 2>/dev/null

# A Windows client ends its lines with CR LF: "alive\r" still counts as a heartbeat.
fifo8="$work/in8"
mkfifo "$fifo8"
set -m
"$script" "cluster 37" <"$fifo8" >"$work/out8" 2>&1 &
pid8=$!
set +m
exec 7>"$fifo8"
for _ in $(seq 75); do grep -qx ready "$work/out8" 2>/dev/null && break; sleep 0.2; done
for _ in 1 2 3 4 5; do printf 'alive\r\n' >&7; sleep 1; done
left_running
check "heartbeat: alive with a CR keeps the cluster up past the timeout" $?
exec 7>&-
wait "$pid8" 2>/dev/null
grep -qx stopped "$work/out8"
check "heartbeat with CR: the cluster is stopped at the end" $?

# The 8 hour limit (shortened).
export CLUSTER_HEARTBEAT_SECONDS=60
fifo5="$work/in5"
mkfifo "$fifo5"
set -m
CLUSTER_LIMIT_SECONDS=3 "$script" "cluster 34" <"$fifo5" >"$work/out5" 2>&1 &
pid5=$!
set +m
exec 4>"$fifo5"
for _ in $(seq 40); do kill -0 "$pid5" 2>/dev/null || break; sleep 0.5; done
! kill -0 "$pid5" 2>/dev/null && grep -qx stopped "$work/out5" && ! left_running
check "the limit stops the cluster" $?
exec 4>&-

# The client's output is closed (a reader that is already gone) while the input stays open: stopped, nothing left.
fifo6="$work/in6"
mkfifo "$fifo6"
set -m
( "$script" "cluster 35" <"$fifo6" 2>&1; echo "exit $?" >"$work/exit6" ) | { :; } &
set +m
exec 3>"$fifo6"
for _ in $(seq 40); do [[ -e "$work/exit6" ]] && break; sleep 0.5; done
[[ -e "$work/exit6" ]] && ! left_running
check "closed output: the cluster is stopped and nothing is left" $?
exec 3>&-

# Two cached builds with the same short sha: refused, and no down is guessed.
mkdir -p "$work/home/.cache/gametest/cluster/abc1234cafe"
touch "$work/home/.cache/gametest/cluster/abc1234cafe/compose.yml"
: >"$work/docker.log"
fifo7="$work/in7"
mkfifo "$fifo7"
exec 6<>"$fifo7"
out="$("$script" "cluster 36" <"$fifo7" 2>&1)"
rc=$?
exec 6>&-
[[ $rc -eq 1 && "$out" == *"more than one"* ]] && ! grep -q " down" "$work/docker.log" && ! left_running
check "ambiguous directory: refused, no down, nothing left" $?
rm -rf "$work/home/.cache/gametest/cluster/abc1234cafe"

# A cluster started by hand (a running Compose project under the cluster cache): refused, nothing started.
echo "$HOME/.cache/gametest/cluster/abc1234deadbeef" >"$work/ps-output"
rm -f "$work/started.log"
out="$("$script" "cluster 37" </dev/null 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == busy:* && ! -e "$work/started.log" ]] && ! left_running
check "a cluster started by hand: busy, nothing started" $?
echo "/home/other/project" >"$work/ps-output"
fifo9="$work/in9"
mkfifo "$fifo9"
set -m
"$script" "cluster 38" <"$fifo9" >"$work/out9" 2>&1 &
pid9=$!
set +m
exec 3>"$fifo9"
for _ in $(seq 75); do grep -qx ready "$work/out9" 2>/dev/null && break; sleep 0.2; done
grep -qx ready "$work/out9"
check "other Compose projects do not make it busy" $?
exec 3>&-
wait "$pid9"
rm -f "$work/ps-output"

# "economy": the bots of the pull request's own build play an evening, and the pages come back. The stub of cluster.sh fetches
# when FETCH_ONLY=1 asks it to, and the stub of the build's economy-bots.sh notes what it was given and writes the pages. In
# $work, "plays-on" makes it play until it is stopped, "clings" also then, "red" and "no-page" make it end so, "no-build" that
# there is no build, and "fetches-on" that it is never down.
cat >"$work/fetch-stub.sh" <<STUB
#!/usr/bin/env bash
[[ "\${FETCH_ONLY-}" == 1 ]] || { echo "a cluster was started" >>"$work/started.log"; exit 1; }
echo "\$*" >>"$work/fetched.log"
if [[ -e "$work/no-build" ]]; then echo "pull request #\$1 has no successful run of ci.yml" >&2; exit 1; fi
while [[ -e "$work/fetches-on" ]]; do sleep 0.2; done
echo "$dir"
STUB
cat >"$work/economy-stub.sh" <<STUB
echo "\$\$ \$*" >>"$work/bots.log"
echo "tamper=\${TAMPER-} gateway=\${ECONOMY_GATEWAY-}" >"$work/bots.env"
echo "economy bots: the servers are up"
out="\$3"
trap 'echo "the bots let go" >>"$work/let-go.log"; exit 143' TERM
[[ ! -e "$work/clings" ]] || trap '' TERM
while [[ -e "$work/plays-on" || -e "$work/clings" ]]; do sleep 0.2; done
[[ ! -e "$work/no-page" ]] || { echo "economy bots: the servers did not start"; exit 2; }
echo "<p>the page of \$*</p>" >"\$out/page.html"
echo "<p>a cell is missing</p>" >"\$out/missing.html"
printf 'THE SUM HOLDS.\n' >"\$out/verdict.txt"
[[ ! -e "$work/red" ]] || { printf 'THE SUM DOES NOT HOLD.\n1.000 cell is missing.\n' >"\$out/verdict.txt"; exit 1; }
STUB
chmod +x "$work/fetch-stub.sh" # the build's own script has lost that mark on its way through CI, and is run without it
cp "$work/economy-stub.sh" "$dir/economy-bots.sh"
pages="$HOME/.cache/gametest/economy"

wait_for() { # seconds, then a command: until it is so
    local until=$((SECONDS + $1))
    shift
    until "$@"; do
        ((SECONDS < until)) || return 1
        sleep 0.2
    done
}
has() { grep -q -- "$2" "$1" 2>/dev/null; }
gone() { ! kill -0 "$1" 2>/dev/null; }
no_bots() { ! pgrep -f "$dir/economy-bots.sh" >/dev/null && ! pgrep -f "$work/fetch-stub.sh" >/dev/null; }
economy() { # line: begins it with its input open as fd 5, and its output in $work/out-economy; sets $pid
    rm -f "$work/bots.log" "$work/fetched.log" "$work/let-go.log" "$work/in-economy" "$work/started.log"
    : >"$work/docker.log"
    mkfifo "$work/in-economy"
    set -m
    TAMPER=1 ECONOMY_GATEWAY=elsewhere CLUSTER_SH="$work/fetch-stub.sh" "$script" "$1" <"$work/in-economy" >"$work/out-economy" 2>&1 &
    pid=$!
    set +m
    exec 5>"$work/in-economy"
}
economy_to_its_end() { # line: sets rc
    economy "$1"
    wait_for 20 gone "$pid" || kill -KILL "$pid"
    wait "$pid"
    rc=$?
    exec 5>&-
}
page_of() { sed -n "/^$1-begin\$/,/^$1-end\$/p" "$work/out-economy" | sed '1d;$d' | base64 -d 2>/dev/null; } # name

rm -f "$work/started.log"
for line in 'economy' 'economy ' 'economy 151 29' 'economy 151 0' 'economy 151 07' 'economy 151; ls' 'economy 151 alone extra' \
    'economy 151 7 alone' 'economy 151 alone 7 7' 'economy 1234567' 'economy x' ' economy 151' 'economy 151 ' 'economy  151' \
    'Economy 151' 'economy 151 --alone' 'economy 151 $(id)' $'economy 151\nls' $'economy 151 7\n' 'economy ٣' 'economy 151 alone٣'; do
    out="$(LC_ALL=en_US.UTF-8 CLUSTER_SH="$work/fetch-stub.sh" "$script" "$line" </dev/null 2>/dev/null)"
    rc=$?
    [[ "$out" == "refused" && $rc -eq 1 && ! -e "$work/fetched.log" && ! -e "$work/started.log" ]]
    check "refused: ${line//$'\n'/\\n}" $?
done

for asked in '151|' '151 alone| --alone' '151 7| --days 7' '151 28| --days 28' '151 alone 1| --alone --days 1'; do
    economy_to_its_end "economy ${asked%%|*}"
    [[ $rc -eq 0 && "$(cat "$work/fetched.log")" == 151 && "$(sed 's/^[0-9]* //' "$work/bots.log")" == "$dir --out $pages${asked#*|}" && ! -e "$work/started.log" ]]
    check "economy ${asked%%|*} plays the bots of the build of 151:${asked#*|}" $?
done
[[ "$(cat "$work/bots.env")" == "tamper= gateway=" ]]
check "nothing but the line says how they play" $?
grep -qx "economy bots: the servers are up" "$work/out-economy" && grep -qx "verdict: THE SUM HOLDS." "$work/out-economy"
check "the run's lines and the verdict are passed on" $?
[[ "$(page_of page)" == "$(cat "$pages/page.html")" && "$(page_of page)" == "<p>the page of"* && "$(page_of missing)" == "<p>a cell is missing</p>" ]]
check "both pages come, each between its two lines" $?
! grep -q " down" "$work/docker.log" && no_bots
check "a run that let go of its own servers is not taken down again" $?

touch "$work/red"
economy_to_its_end "economy 151"
[[ $rc -eq 1 && "$(page_of page)" == "<p>the page of"* ]] && grep -qx "verdict: 1.000 cell is missing." "$work/out-economy"
check "a red run is red, and its page comes too" $?
rm "$work/red"
touch "$work/no-page"
economy_to_its_end "economy 151"
[[ $rc -eq 2 ]] && has "$work/out-economy" "the servers did not start" && ! has "$work/out-economy" "page-begin" && ! has "$work/out-economy" "verdict"
check "with no page the reason comes, and not the page of an earlier run" $?
rm "$work/no-page"
touch "$work/no-build"
economy_to_its_end "economy 151"
[[ $rc -eq 2 && ! -e "$work/bots.log" ]] && has "$work/out-economy" "pull request #151 has no successful run of ci.yml"
check "a build that is not there is told, and nothing is played" $?
rm "$work/no-build"
rm "$dir/economy-bots.sh"
economy_to_its_end "economy 151"
[[ $rc -eq 2 ]] && has "$work/out-economy" "the build of pull request #151 has no economy bots"
check "a build from before the bots is told" $?
cp "$work/economy-stub.sh" "$dir/economy-bots.sh"
rm -f "$work/started.log"
out="$("$script" "economy 151" </dev/null 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == "refused" && ! -e "$work/started.log" ]]
check "a cluster.sh that cannot only fetch is not asked: it would start a cluster" $?

# One thing at a time: a cluster that runs, a start by play, and the bots themselves.
echo "gametest-frames" >"$work/gateway-projects"
economy_to_its_end "economy 151"
[[ $rc -eq 1 && ! -e "$work/fetched.log" ]] && has "$work/out-economy" "^busy: a cluster is already running on this machine (project gametest-frames)"
check "busy while a cluster runs" $?
rm "$work/gateway-projects"
touch "$work/plays-on"
economy "economy 151"
wait_for 10 has "$work/out-economy" "the servers are up"
for line in "cluster 29" "economy 152"; do
    out="$(CLUSTER_SH="$work/fetch-stub.sh" "$script" "$line" </dev/null 2>&1)"
    rc=$?
    [[ $rc -eq 1 && "$out" == busy:* && ! -e "$work/started.log" && "$(wc -l <"$work/bots.log")" == 1 ]]
    check "busy while the bots play: $line" $?
done

# The closed connection: the bots are asked to let go, and what they do then is waited for.
exec 5>&-
wait_for 10 gone "$pid" && grep -qx stopped "$work/out-economy" && [[ "$(cat "$work/let-go.log")" == "the bots let go" ]] && no_bots
check "a closed connection stops the run" $?
! grep -q " down" "$work/docker.log" && ! has "$work/out-economy" "page-begin"
check "and what let go of its own is left at that" $?
flock -n "$work/run/gametest-remote/lock" true
check "the lock is free after it" $?

# Bots that do not let go are killed, and then their project, and no other, is taken down.
touch "$work/clings" "$work/left-behind"
export ECONOMY_STOP_SECONDS=1
economy "economy 151"
wait_for 10 has "$work/out-economy" "the servers are up"
exec 5>&-
wait_for 15 gone "$pid" && no_bots
check "bots that do not let go are killed" $?
own="gametest-economy-$(cut -d' ' -f1 "$work/bots.log")"
[[ "$(grep " down" "$work/docker.log")" == *" docker compose -p $own down -v --remove-orphans" && "$(grep -c " down" "$work/docker.log")" == 1 ]] &&
    grep -q "docker ps -aq --filter label=com.docker.compose.project=$own$" "$work/docker.log"
check "and their own project is taken down, and no other" $?
rm -f "$work/clings" "$work/left-behind"
unset ECONOMY_STOP_SECONDS

export CLUSTER_HEARTBEAT_SECONDS=3
economy "economy 151"
for _ in 1 2 3 4 5; do printf 'alive\r\n' >&5; sleep 1; done
! gone "$pid"
check "alive lines keep the bots playing" $?
wait_for 15 gone "$pid" && no_bots && grep -qx stopped "$work/out-economy"
check "without them the run is stopped, with its input still open" $?
exec 5>&-
export CLUSTER_HEARTBEAT_SECONDS=60
CLUSTER_LIMIT_SECONDS=2 economy "economy 151"
wait_for 15 gone "$pid" && no_bots
check "so is a run that takes too long" $?
exec 5>&-
touch "$work/fetches-on"
economy "economy 151"
wait_for 10 has "$work/fetched.log" 151
exec 5>&-
wait_for 15 gone "$pid" && no_bots && [[ ! -e "$work/bots.log" ]]
check "a connection closed during the download stops that" $?
rm -f "$work/fetches-on" "$work/plays-on"

# A client that has gone, or takes nothing more: the bots' lines go on to the end, so they must not hold the lock for ever.
export CLUSTER_HEARTBEAT_SECONDS=2
rm -f "$work/in-economy" "$work/exit-economy"
mkfifo "$work/in-economy"
head -c 300000 /dev/zero | tr '\0' x >"$work/long"
sed -i "s|^echo \"economy bots: the servers are up\"|cat \"$work/long\"; echo|" "$dir/economy-bots.sh"
set -m
( CLUSTER_SH="$work/fetch-stub.sh" "$script" "economy 151" <"$work/in-economy" 2>&1; echo "exit $?" >"$work/exit-economy" ) | {
    exec -a "$work/reads-nothing" sleep 60
} &
set +m
exec 5>"$work/in-economy"
wait_for 20 has "$work/exit-economy" exit && no_bots
check "a client that takes nothing does not hold it" $?
exec 5>&-
pkill -f "$work/reads-nothing" 2>/dev/null
export CLUSTER_HEARTBEAT_SECONDS=60
rm -f "$dir/economy-bots.sh" "$work/started.log"

# A cluster of another project (a frames run) with a gateway: refused, nothing started.
echo "gametest-frames" >"$work/gateway-projects"
rm -f "$work/started.log"
out="$("$script" "cluster 42" </dev/null 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == "busy: a cluster is already running on this machine (project gametest-frames); wait until it has stopped, then start again" && ! -e "$work/started.log" ]] && ! left_running
check "a frames cluster running makes play busy" $?
rm -f "$work/gateway-projects"

# After ready the cluster's output goes to the log only: a client that reads nothing more and sends no alive cannot block it.
# The flood begins when the client has read "ready", however long the machine took to get there.
touch "$work/flood"
export CLUSTER_HEARTBEAT_SECONDS=3
fifo10="$work/in10"
mkfifo "$fifo10"
rm -f "$work/exit10"
set -m
( "$script" "cluster 39" <"$fifo10" 2>&1; echo "exit $?" >"$work/exit10" ) | {
    while read -r said && [[ "$said" != ready ]]; do :; done
    touch "$work/ready-was-read"
    exec -a "$work/reads-nothing" sleep 60
} &
set +m
exec 3>"$fifo10"
for _ in $(seq 90); do [[ -e "$work/exit10" ]] && break; sleep 0.5; done
[[ -e "$work/exit10" ]] && ! left_running
check "a client that reads nothing and sends no alive: stopped within the heartbeat time" $?
exec 3>&-
pkill -f "$work/reads-nothing" 2>/dev/null
rm -f "$work/flood" "$work/ready-was-read"
export CLUSTER_HEARTBEAT_SECONDS=60

# An unknown preset: cluster.sh refuses it, so the client sees the message, "not ready", exit 1, and the lock is free.
cat >"$work/cluster-refuse.sh" <<STUB
#!/usr/bin/env bash
echo "there is no preset '\$2'; the presets are: across-the-border, silo-kill"
exit 1
STUB
chmod +x "$work/cluster-refuse.sh"
out="$(CLUSTER_SH="$work/cluster-refuse.sh" "$script" "cluster 41 small silo-kil" </dev/null 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == *"there is no preset 'silo-kil'; the presets are: across-the-border, silo-kill"* ]]
check "an unknown preset ends in exit 1 with the cluster's message" $?
flock -n "$work/run/gametest-remote/lock" true
check "the lock is free after an unknown preset" $?

# A world to keep: cluster.sh hears of it in its environment, and what it says of it comes before "ready".
rm -f "$work/started.log"
to_ready() { # line, name of the output file: started, seen ready and stopped again
    rm -f "$work/in-world"
    mkfifo "$work/in-world"
    set -m
    "$script" "$1" <"$work/in-world" >"$work/$2" 2>&1 &
    set +m
    exec 3>"$work/in-world"
    for _ in $(seq 75); do grep -qx ready "$work/$2" 2>/dev/null && break; sleep 0.2; done
    exec 3>&-
    wait "$!"
    grep -qx ready "$work/$2"
}
to_ready "cluster 43 world fjord" out-world && [[ "$(cat "$work/world")" == "world=fjord new=" && "$(tail -n 1 "$work/started.log")" == "small 43" ]]
check "a world is passed on" $?
[[ "$(grep -n -x 'a new world, "fjord"' "$work/out-world" | cut -d: -f1)" -lt "$(grep -n -x ready "$work/out-world" | cut -d: -f1)" ]] &&
    grep -q -x 'a new world, "fjord"' "$work/out-world"
check "what the world says is shown before ready" $?
longest="$(printf 'a%.0s' {1..32})"
to_ready "cluster 44 small three-corner world $longest new" out-world && [[ "$(cat "$work/world")" == "world=$longest new=1" && "$(tail -n 1 "$work/started.log")" == "small 44 three-corner" ]]
check "a new world is passed on" $?
WORLD=other WORLD_NEW=1 to_ready "cluster 45 small three-corner" out-world && [[ "$(cat "$work/world")" == "world= new=" && "$(tail -n 1 "$work/started.log")" == "small 45 three-corner" ]]
check "a line without a world passes none on" $?
WORLD=other WORLD_NEW=1 to_ready "cluster 46 world fjord" out-world && [[ "$(cat "$work/world")" == "world=fjord new=" ]]
check "a world that is not to be new passes only its name on" $?

cat >"$work/cluster-world-refuse.sh" <<'STUB'
#!/usr/bin/env bash
# Names kept-world.sh.
echo "\"$WORLD\" was last played with pull request #160: use that or a later one, or -New" >&2
exit 1
STUB
chmod +x "$work/cluster-world-refuse.sh"
rm -f "$work/in-world"
mkfifo "$work/in-world"
exec 6<>"$work/in-world"
out="$(CLUSTER_SH="$work/cluster-world-refuse.sh" "$script" "cluster 47 world fjord" <"$work/in-world" 2>&1)"
rc=$?
exec 6>&-
[[ $rc -eq 1 && "$out" == '"fjord" was last played with pull request #160: use that or a later one, or -New
not ready
stopped' ]]
check "a refusal of the world ends with not ready, and its line is shown" $?

# A cluster.sh from before worlds could be kept: refused before anything is started, since it would keep nothing.
cat >"$work/cluster-old.sh" <<STUB
#!/usr/bin/env bash
echo "\$FORM \$*" >>"$work/started.log"
STUB
chmod +x "$work/cluster-old.sh"
rm -f "$work/started.log"
out="$(CLUSTER_SH="$work/cluster-old.sh" "$script" "cluster 48 world fjord" </dev/null 2>&1)"
rc=$?
[[ $rc -eq 1 && "$out" == "refused" && ! -e "$work/started.log" ]]
check "a world with a cluster.sh that knows none: refused, nothing started" $?
exec 6<>"$work/in-world"
CLUSTER_SH="$work/cluster-old.sh" "$script" "cluster 49" <"$work/in-world" >/dev/null 2>&1
exec 6>&-
[[ "$(cat "$work/started.log" 2>/dev/null)" == "small 49" ]]
check "without a world such a cluster.sh is started as before" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

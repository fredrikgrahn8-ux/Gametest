#!/usr/bin/env bash
# The SSH forced command of the target machine's play key: starts one cluster, and stops it when its input closes.
# In authorized_keys: restrict,command="<path>/tools/remote-cluster.sh" ssh-ed25519 ...
# The line the client sent (SSH_ORIGINAL_COMMAND, or the first argument when testing):
#   cluster <pull request, 1-6 digits> [small|full [preset of a-z, 0-9 and -]]
# Prints cluster.sh's lines, then "ready" when the gateway listens; then blocks on its input. At end of input, on a
# signal, or after 8 hours it stops the cluster and prints "stopped". Anything else: "refused", exit 1.
set -uo pipefail

line="${SSH_ORIGINAL_COMMAND-${1-}}"
re='^cluster ([0-9]{1,6})( (small|full)( ([a-z0-9][a-z0-9-]*))?)?$'
if ! [[ "$line" =~ $re ]]; then
    echo "refused"
    exit 1
fi
pr="${BASH_REMATCH[1]}"
form="${BASH_REMATCH[3]:-small}"
preset="${BASH_REMATCH[5]:-}"

ready_seconds="${CLUSTER_READY_SECONDS:-180}"
stop_seconds="${CLUSTER_STOP_SECONDS:-30}"
limit_seconds="${CLUSTER_LIMIT_SECONDS:-28800}"
cluster_sh="${CLUSTER_SH:-$HOME/.local/bin/cluster.sh}"
if [[ "$form" = "full" ]]; then compose_file="compose.full.yml"; else compose_file="compose.yml"; fi

state="${XDG_RUNTIME_DIR:-/tmp}/gametest-remote"
mkdir -p "$state"
chmod 700 "$state"
exec 9>"$state/lock"
if ! flock -n 9; then
    echo "busy: a cluster started by play is already running"
    exit 1
fi

log="$state/cluster.log"
: >"$log"
args=("$pr")
[[ -n "$preset" ]] && args+=("$preset")

# Job control gives the cluster a process group of its own (and keeps SIGINT from being ignored in it).
# The lock (fd 9) is inherited, so it is held until the cluster has really exited.
set -m
FORM="$form" "$cluster_sh" "${args[@]}" </dev/null >"$log" 2>&1 &
pgid=$!
set +m

cdir=""
shown=0
stopped=0

show_new() {
    local total
    total="$(wc -l <"$log")"
    if ((total > shown)); then
        tail -n +"$((shown + 1))" "$log" | head -n "$((total - shown))"
        shown="$total"
    fi
}

# The cluster's directory: cluster.sh's first line names the short commit; its directory is
# ~/.cache/gametest/cluster/<sha>, so the short sha is a prefix of exactly one directory name.
find_dir() {
    [[ -n "$cdir" ]] && return 0
    local short d
    short="$(sed -n 's/^cluster of pull request #[0-9]*, commit \([0-9a-f]\{7,40\}\),.*/\1/p' "$log" | head -n 1)"
    [[ -n "$short" ]] || return 1
    for d in "$HOME/.cache/gametest/cluster/$short"*/; do
        if [[ -f "${d}$compose_file" ]]; then
            cdir="${d%/}"
            return 0
        fi
    done
    return 1
}

stop_cluster() {
    ((stopped)) && return
    stopped=1
    trap '' HUP INT TERM PIPE
    local i
    kill -INT -- "-$pgid" 2>/dev/null
    for ((i = 0; i < stop_seconds * 2; i++)); do
        kill -0 -- "-$pgid" 2>/dev/null || break
        sleep 0.5
    done
    find_dir
    if [[ -n "$cdir" ]]; then
        (cd "$cdir" && timeout 120 docker compose -f "$compose_file" down) >>"$log" 2>&1
    fi
    kill -KILL -- "-$pgid" 2>/dev/null
    show_new
    echo "stopped"
}
trap 'stop_cluster; exit 1' HUP INT TERM

# Waits up to $1 seconds for a line of input; 0 = got a line, 1 = input closed, 2 = timed out.
wait_input() {
    local rc
    IFS= read -r -t "$1" _ 2>/dev/null
    rc=$?
    ((rc == 0)) && return 0
    ((rc > 128)) && return 2
    return 1
}

is_ready() {
    local out
    find_dir || return 1
    out="$(cd "$cdir" && timeout 10 docker compose -f "$compose_file" logs --no-color gateway 2>/dev/null)" || true
    grep -q "listening on udp" <<<"$out"
}

# Until ready: poll every 2 seconds, and give up when the input closes, the cluster dies, or the time is up.
start=$SECONDS
ready=0
while ((SECONDS - start < ready_seconds)); do
    show_new
    if ! kill -0 -- "-$pgid" 2>/dev/null; then break; fi
    if is_ready; then
        ready=1
        break
    fi
    wait_input 2
    rc=$?
    if ((rc == 1)); then
        stop_cluster
        exit 1
    fi
done
show_new
if ((!ready)); then
    echo "not ready"
    stop_cluster
    exit 1
fi
echo "ready"

# Blocks on the input; the end of it, or the limit, stops the cluster.
start=$SECONDS
while true; do
    left=$((limit_seconds - (SECONDS - start)))
    ((left > 0)) || break
    wait_input "$((left < 5 ? left : 5))"
    rc=$?
    show_new
    ((rc == 1)) && break
    if ! kill -0 -- "-$pgid" 2>/dev/null; then break; fi
done
stop_cluster
exit 0

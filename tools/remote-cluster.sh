#!/usr/bin/env bash
# The SSH forced command of the target machine's play key: starts one cluster, and stops it when its input closes.
# In authorized_keys: restrict,command="<path>/tools/remote-cluster.sh" ssh-ed25519 ...
# The line the client sent (SSH_ORIGINAL_COMMAND, or the first argument when testing):
#   cluster <pull request, 1-6 digits> [small|full [preset of a-z, 0-9 and -]] [world <a-z, 0-9 and -, at most 32> [new]]
# Prints cluster.sh's lines, then "ready" when the gateway listens; then reads its input, where the client writes a
# line "alive" every 15 seconds. The cluster is stopped ("stopped" is printed) at end of input, when no "alive" has come
# for 60 seconds (other lines are ignored), on a signal or a closed output, or after 8 hours. Anything else: "refused", exit 1.
set -uo pipefail
trap '' PIPE

line="${SSH_ORIGINAL_COMMAND-${1-}}"
re='^cluster ([0-9]{1,6})( (small|full)( ([a-z0-9][a-z0-9-]*))?)?( world ([a-z0-9][a-z0-9-]{0,31})( new)?)?$'
# In plain C: elsewhere a letter such as å lies between a and z, and a digit of another script between 0 and 9.
matches() {
    local LC_ALL=C
    [[ "$line" =~ $re ]]
}
if ! matches; then
    echo "refused"
    exit 1
fi
pr="${BASH_REMATCH[1]}"
form="${BASH_REMATCH[3]:-small}"
preset="${BASH_REMATCH[5]:-}"
# The world to keep is cluster.sh's, in its environment; only the line may name one.
unset WORLD WORLD_NEW
if [[ -n "${BASH_REMATCH[7]:-}" ]]; then
    export WORLD="${BASH_REMATCH[7]}"
    if [[ -n "${BASH_REMATCH[8]:-}" ]]; then export WORLD_NEW=1; fi
fi

ready_seconds="${CLUSTER_READY_SECONDS:-180}"
stop_seconds="${CLUSTER_STOP_SECONDS:-30}"
limit_seconds="${CLUSTER_LIMIT_SECONDS:-28800}"
heartbeat_seconds="${CLUSTER_HEARTBEAT_SECONDS:-60}"
cluster_sh="${CLUSTER_SH:-$HOME/.local/bin/cluster.sh}"
# A cluster.sh from before worlds could be kept does not know WORLD: it would start a world that is not kept, silently.
if [[ -n "${WORLD:-}" ]] && ! grep -q -F kept-world.sh "$cluster_sh"; then
    echo "refused"
    exit 1
fi
if [[ "$form" = "full" ]]; then compose_file="compose.full.yml"; else compose_file="compose.yml"; fi

state="${XDG_RUNTIME_DIR:-/tmp}/gametest-remote"
mkdir -p "$state"
chmod 700 "$state"
exec 9>"$state/lock"
if ! flock -n 9; then
    echo "busy: a cluster started by play is already running"
    exit 1
fi

# A cluster started by hand (any running Compose project from a cached cluster build) is never attached to or torn down.
running="$(timeout 10 docker ps --format '{{.Label "com.docker.compose.project.working_dir"}}' 2>/dev/null || true)"
if grep -q -F "$HOME/.cache/gametest/cluster/" <<<"$running"; then
    echo "busy: a cluster is already running on this machine"
    exit 1
fi
# Any running cluster, from any project, is just as busy (the cached-folder check above is kept as it is).
projects="$(timeout 10 docker ps --filter label=com.docker.compose.service=gateway \
    --format '{{.Label "com.docker.compose.project"}}' 2>/dev/null | sort -u | paste -sd, - | sed 's/,/, /g' || true)"
if [[ -n "$projects" ]]; then
    echo "busy: a cluster is already running on this machine (project $projects); wait until it has stopped, then start again"
    exit 1
fi

since="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
log="$state/cluster.log"
: >"$log"
args=("$pr")
[[ -n "$preset" ]] && args+=("$preset")

pgid=""
cdir=""
ambiguous=0
shown=0
stopped=0
forward=1 # until "ready"; after it the cluster's lines go to the log only, so a dead connection cannot block a write

# A closed output (the client is gone) stops the cluster.
say() {
    printf '%s\n' "$1" || { stop_cluster; exit 1; }
}

show_new() {
    local total
    total="$(wc -l <"$log")"
    if ((total > shown)); then
        local text
        text="$(tail -n +"$((shown + 1))" "$log" | head -n "$((total - shown))")"
        shown="$total"
        ((forward)) && say "$text"
    fi
}

# The cluster's directory: cluster.sh's first line names the short commit; its directory is
# ~/.cache/gametest/cluster/<sha>, so the short sha is a prefix of exactly one directory name.
find_dir() {
    [[ -n "$cdir" ]] && return 0
    local short d found=()
    short="$(sed -n 's/^cluster of pull request #[0-9]*, commit \([0-9a-f]\{7,40\}\),.*/\1/p' "$log" | head -n 1)"
    [[ -n "$short" ]] || return 1
    for d in "$HOME/.cache/gametest/cluster/$short"*/; do
        [[ -f "${d}$compose_file" ]] && found+=("${d%/}")
    done
    if ((${#found[@]} > 1)); then
        ambiguous=1
        return 1
    fi
    if ((${#found[@]} == 1)); then
        cdir="${found[0]}"
        return 0
    fi
    return 1
}

stop_cluster() {
    ((stopped)) && return
    stopped=1
    trap '' HUP INT TERM PIPE
    local i
    if [[ -n "$pgid" ]]; then kill -INT -- "-$pgid" 2>/dev/null; fi
    for ((i = 0; i < stop_seconds * 2 && ${#pgid} > 0; i++)); do
        kill -0 -- "-$pgid" 2>/dev/null || break
        sleep 0.5
    done
    find_dir
    if [[ -n "$cdir" ]]; then
        (cd "$cdir" && timeout 120 docker compose -f "$compose_file" down -v --remove-orphans) >>"$log" 2>&1
    fi
    if [[ -n "$pgid" ]]; then kill -KILL -- "-$pgid" 2>/dev/null; fi
    show_new
    echo "stopped" || true
}
# Every way out after the start goes through the stop.
trap 'stop_cluster; exit 1' HUP INT TERM
trap 'stop_cluster' EXIT

# Job control gives the cluster a process group of its own (and keeps SIGINT from being ignored in it).
# The lock (fd 9) is inherited, so it is held until the cluster has really exited.
set -m
FORM="$form" "$cluster_sh" "${args[@]}" </dev/null >"$log" 2>&1 &
pgid=$!
set +m

# Waits up to $1 seconds for a line of input; 0 = got a line, 1 = input closed, 2 = timed out.
wait_input() {
    local rc
    line_read=""
    IFS= read -r -t "$1" line_read 2>/dev/null
    rc=$?
    ((rc == 0)) && return 0
    ((rc > 128)) && return 2
    return 1
}

is_ready() {
    local out
    find_dir || return 1
    out="$(cd "$cdir" && timeout 10 docker compose -f "$compose_file" logs --no-color --since "$since" gateway 2>/dev/null)" || true
    grep -q "listening on udp" <<<"$out"
}

# Until ready: poll every 2 seconds, and give up when the input closes, the cluster dies, or the time is up.
start=$SECONDS
ready=0
while ((SECONDS - start < ready_seconds)); do
    show_new
    if ! kill -0 -- "-$pgid" 2>/dev/null; then break; fi
    if ((ambiguous)); then
        say "more than one cached build matches the cluster's commit"
        break
    fi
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
    say "not ready"
    stop_cluster
    exit 1
fi
say "ready"
forward=0

# Reads the heartbeat: "alive" lines keep the cluster up; the end of input, 60 seconds without one, or the limit stops it.
start=$SECONDS
last_alive=$SECONDS
while true; do
    left=$((limit_seconds - (SECONDS - start)))
    quiet=$((heartbeat_seconds - (SECONDS - last_alive)))
    ((left > 0 && quiet > 0)) || break
    wait_for=$((left < quiet ? left : quiet))
    wait_input "$((wait_for < 5 ? wait_for : 5))"
    rc=$?
    show_new
    ((rc == 1)) && break
    line_read="${line_read%$'\r'}"
    [[ "${line_read-}" == "alive" ]] && last_alive=$SECONDS
    if ! kill -0 -- "-$pgid" 2>/dev/null; then break; fi
done
stop_cluster
exit 0

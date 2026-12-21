# Sourced by kill-cell-server.sh and freeze-cell-server.sh, never run: finds the running cluster and the cell server.
# The caller has set pr, sha and server, and has set -euo pipefail. Every function exits the caller with 1 and a plain
# message when it cannot go on.

# A docker call that does not answer must not hang the script: the answer is in ps_out, a timeout ends the script.
ps_out=""
docker_ps() {
    local code=0
    ps_out="$(timeout -k 5 10 docker "$@" 2>/dev/null)" || code=$?
    if [[ "$code" == 124 || "$code" == 137 ]]; then
        echo "Docker did not answer within 10 s; is Docker running? (try: docker ps)" >&2
        exit 1
    fi
    return "$code"
}

# The cluster that is running is the one used, even if the pull request has a newer commit by now: the projects docker
# runs are asked for their folder, and only those under the cluster cache count. Sets dir.
find_running_cluster() {
    local cache="$HOME/.cache/gametest/cluster"
    local running=() project folder running_sha
    # The frames cluster (draw-frames.sh) has a gateway too, in the project gametest-frames; it is not a play cluster.
    docker_ps ps --filter label=com.docker.compose.service=gateway \
        --format '{{.Label "com.docker.compose.project"}} {{.Label "com.docker.compose.project.working_dir"}}' || true
    while read -r project folder; do
        [[ "$project" == "gametest-frames" ]] && continue
        [[ "$folder" == "$cache/"* ]] && running+=("$folder")
    done < <(sort -u <<<"$ps_out")
    if [[ ${#running[@]} -eq 0 ]]; then
        echo "no cluster is running; start it with: tools/cluster.sh $1" >&2
        exit 1
    fi
    if [[ ${#running[@]} -gt 1 ]]; then
        echo "more than one cluster is running, so none was touched:" >&2
        for folder in "${running[@]}"; do
            echo "  commit $(basename "$folder" | cut -c1-7) ($folder)" >&2
        done
        echo "stop the ones you do not mean (tools/cluster.sh stops its own), then run this again" >&2
        exit 1
    fi
    dir="${running[0]}"
    running_sha="$(basename "$dir")"
    if [[ "$running_sha" != "$sha" ]]; then
        echo "the running cluster is commit ${running_sha:0:7}; the pull request is now at ${sha:0:7}"
    fi
    if [[ ! -f "$dir/compose.yml" ]]; then
        echo "the running cluster's folder $dir has no compose.yml; stop it and start it again with: tools/cluster.sh $1" >&2
        exit 1
    fi
}

# The two forms of the cluster: the small one has servicehost and cell servers 1 and 2, the full one has the world and
# saving modules and cell servers 1 to 3. The services of the running project say which it is. Run in the cluster's
# folder. Sets form (small or full), log_services and cell_services.
# The form is told by the running services (a stopped full-form module does not make a small cluster full); the cell
# servers come from all of them (-a), as a cell server that is already down is still one of the cluster's services.
read_form() {
    docker_ps compose ps --services || true
    local running_services="$ps_out"
    docker_ps compose ps -a --services || true
    local services="$ps_out"
    if grep -qx 'module-world' <<<"$running_services"; then
        form="full"
        log_services="module-world module-saving"
    else
        form="small"
        log_services="servicehost"
    fi
    cell_services="$(grep -E '^cellserver-[0-9]+$' <<<"$services" | sort | tr '\n' ' ')"
    [[ -n "$cell_services" ]] || cell_services="cellserver-1 cellserver-2"
}

# The server asked for must be one of the form's cell servers.
check_server() {
    if [[ "$form" == "small" && "$1" -gt 2 ]]; then
        echo "the small form has cell servers 1 and 2, not $1; start the full form for cell server 3: FORM=full tools/cluster.sh $pr" >&2
        exit 1
    fi
    if ! grep -qx "cellserver-$1" <<<"${cell_services// /$'\n'}"; then
        echo "the cluster has no cell server $1 (it has: ${cell_services% })" >&2
        exit 1
    fi
}

# The container of a cell server, in id; an empty answer means the cluster is not running.
id=""
container_of() {
    docker_ps compose ps -q "$1" || true
    id="$ps_out"
    if [[ -z "$id" ]]; then
        echo "the cluster has no container for $1; is it running? start it with: tools/cluster.sh $pr" >&2
        return 1
    fi
}

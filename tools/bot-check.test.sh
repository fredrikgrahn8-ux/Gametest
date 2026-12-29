#!/usr/bin/env bash
# Tests the two verdict helpers of tools/bot-check.sh (sourced, so the cluster is never started) and what it says of a
# cluster that does not start, against a stub docker and a stub sleep, and the port of PostgreSQL. Needs only bash and coreutils.
# tools/bot-check.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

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

# Stub docker: each call takes the next of the answers in $work/answers (one per line: "stops", "quiet", "fail" or
# "hang"), the last one again once they run out, and counts its calls.
mkdir -p "$work/bin"
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
n=\$(( \$(cat "$work/calls" 2>/dev/null || echo 0) + 1 ))
echo "\$n" >"$work/calls"
echo "\$*" >>"$work/docker.log"
answer="\$(sed -n "\${n}p" "$work/answers")"
[[ -n "\$answer" ]] || answer="\$(tail -n 1 "$work/answers")"
case "\$answer" in
    stops) echo "cellserver-1  | cell server 1 was replaced (fencing number 4 is old); it stops" ;;
    quiet) echo "cellserver-1  | cell server 1 turns" ;;
    fail) echo "Cannot connect to the Docker daemon" >&2; exit 1 ;;
    hang) exec sleep 30 ;;
esac
exit 0
STUB
# Stub sleep for the waits between reads only (the hanging docker execs the real one by its full path below).
cat >"$work/bin/sleep" <<STUB
#!/usr/bin/env bash
echo "\$*" >>"$work/sleeps"
STUB
real_sleep="$(command -v sleep)"
sed -i "s|exec sleep 30|exec $real_sleep 30|" "$work/bin/docker"
chmod +x "$work/bin/docker" "$work/bin/sleep"
export PATH="$work/bin:$PATH"

# shellcheck source=bot-check.sh
source "$here/bot-check.sh"
set +e

run() { # answers..., then runs the read; output in $work/out, status in $work/status
    rm -f "$work/calls" "$work/sleeps" "$work/docker.log"
    printf '%s\n' "$@" >"$work/answers"
    woken_server_stopped "2026-12-20T08:54:12.150Z" >"$work/out" 2>&1
    echo $? >"$work/status"
}

run stops
check "a log with the stop is found at once" "$([[ "$(cat "$work/status")" == 0 && "$(cat "$work/calls")" == 1 && ! -s "$work/out" ]]; echo $?)"
grep -q -- "--since 2026-12-20T08:54:12.150Z cellserver-1" "$work/docker.log"
check "the read is of cellserver-1 since the unpause" $?

run fail stops
check "a failed read is read again and the stop found" "$([[ "$(cat "$work/status")" == 0 && "$(cat "$work/calls")" == 2 && ! -s "$work/out" ]]; echo $?)"
grep -qx "2" "$work/sleeps"
check "it waits 2 s between reads" $?

run quiet quiet stops
check "a stop logged late is found by the third read" "$([[ "$(cat "$work/status")" == 0 && "$(cat "$work/calls")" == 3 ]]; echo $?)"

run quiet
check "a log read fine without the stop is red after three reads" "$([[ "$(cat "$work/status")" == 1 && "$(cat "$work/calls")" == 3 ]]; echo $?)"
check "its red line is the existing text, alone" "$([[ "$(cat "$work/out")" == "bot check: red: cellserver-1 did not stop after it woke" ]]; echo $?)"

run fail
check "three failed reads are red" "$([[ "$(cat "$work/status")" == 1 && "$(cat "$work/calls")" == 3 ]]; echo $?)"
check "the red line comes first" "$([[ "$(sed -n 1p "$work/out")" == "bot check: red: cellserver-1 did not stop after it woke" ]]; echo $?)"
check "then why the read failed" "$([[ "$(sed -n 2p "$work/out")" == "bot check: the log read of cellserver-1 failed: exit 1: Cannot connect to the Docker daemon" ]]; echo $?)"

BOT_CHECK_LOG_READ_SECONDS=1 run hang
check "a read that hangs is red, named a time-out" "$([[ "$(cat "$work/status")" == 1 && "$(sed -n 2p "$work/out")" == "bot check: the log read of cellserver-1 failed: it timed out after 1 s" ]]; echo $?)"

out="$(script_checks_verdict 1 0)"
check "a failed script check with a green program ends red" "$([[ "$out" == "bot check: red: the script's checks above failed" ]]; echo $?)"
out="$(script_checks_verdict 0 0)"
check "nothing more when all is green" "$([[ -z "$out" ]]; echo $?)"
out="$(script_checks_verdict 1 1)"
check "nothing more when the program is red itself" "$([[ -z "$out" ]]; echo $?)"
out="$(script_checks_verdict 1 2)"
check "nothing more when the program could not read" "$([[ -z "$out" ]]; echo $?)"

# Below 32768, for Linux gives the ports from there to 60999 to whoever connects out, and the cluster is on the host's own network.
port="$(grep -oP 'BOT_CHECK_REGISTRY:-[^}]*Port=\K[0-9]+' "$here/bot-check.sh")"
check "PostgreSQL's port is not one that Linux hands out" "$([[ -n "$port" && "$port" -lt 32768 ]]; echo $?)"
for file in compose.yml compose.full.yml; do
    ports="$(grep -oP '(PGPORT: "|"-p", "|Port=)\K[0-9]+(?=[";])' "$here/../cluster/$file" | grep -vx 4222 | sort -u)"
    check "$file has the same port everywhere" "$([[ "$ports" == "$port" ]]; echo $?)"
done

# Two runs of the whole script on a stub cluster folder, with a stub docker first on PATH that records the Compose project
# name of its first call and exits 1 so that the script stops early (its exit trap only reaches the stub too).
cluster="$work/cluster"
mkdir -p "$cluster/bot" "$cluster/botcheck" "$work/bin2" "$work/ports"
# Stub ss: nobody listens, whatever runs on this machine, but in the case of a cluster that is up already.
printf '#!/usr/bin/env bash\nexit 0\n' >"$work/ports/ss"
chmod +x "$work/ports/ss"
export PATH="$work/ports:$PATH"
touch "$cluster/compose.yml" "$cluster/bot/Gametest.Bot.dll" "$cluster/botcheck/Gametest.BotCheck.dll"
cat >"$work/bin2/docker" <<STUB
#!/usr/bin/env bash
if [[ ! -e "\$PROJECT_OUT" ]]; then
    echo "\${COMPOSE_PROJECT_NAME:-}" >"\$PROJECT_OUT"
fi
exit 1
STUB
chmod +x "$work/bin2/docker"
for i in 1 2; do
    PATH="$work/bin2:$PATH" PROJECT_OUT="$work/project$i" bash "$here/bot-check.sh" "$cluster" >/dev/null 2>&1
done
p1="$(cat "$work/project1" 2>/dev/null)"
p2="$(cat "$work/project2" 2>/dev/null)"
check "two bot checks get two projects" "$([[ "$p1" == gametest-botcheck-* && "$p2" == gametest-botcheck-* && "$p1" != "$p2" ]]; echo $?)"

# A cluster that does not start says why: what its containers logged, before it is taken down.
mkdir -p "$work/bin3"
cat >"$work/bin3/docker" <<STUB
#!/usr/bin/env bash
echo "\$*" >>"$work/docker3.log"
case "\$*" in
    *" up "*) echo "dependency failed to start: container postgres-1 exited (1)" >&2; exit 1 ;;
    *" logs "*) echo 'postgres-1  | could not bind IPv4 address "127.0.0.1": Address already in use' ;;
esac
exit 0
STUB
chmod +x "$work/bin3/docker"
PATH="$work/bin3:$PATH" bash "$here/bot-check.sh" "$cluster" >"$work/out3" 2>&1
status=$?
check "a cluster that does not start is red" "$([[ "$status" == 1 ]] && grep -qx "bot check: red: the cluster did not start" "$work/out3"; echo $?)"
grep -q "could not bind IPv4 address" "$work/out3"
check "why it did not start is in what the containers logged" $?
asked="$(grep -n " logs " "$work/docker3.log" | head -1 | cut -d: -f1)"
down="$(grep -n " down " "$work/docker3.log" | tail -1 | cut -d: -f1)"
[[ -n "$asked" && -n "$down" && "$asked" -lt "$down" ]]
check "it is asked before they are taken down" $?

# A cluster that is up already on this machine: the new one's cell servers would join its NATS.
cp -r "$work/bin3" "$work/bin4"
for taken in 4222 "$port"; do
    printf '#!/usr/bin/env bash\necho "LISTEN 0 4096 127.0.0.1:%s 0.0.0.0:*"\n' "$taken" >"$work/bin4/ss"
    chmod +x "$work/bin4/ss"
    : >"$work/docker3.log"
    PATH="$work/bin4:$PATH" bash "$here/bot-check.sh" "$cluster" >"$work/out4" 2>&1
    status=$?
    [[ "$status" == 1 && ! -s "$work/docker3.log" ]] && grep -qx "bot check: port $taken is taken: another cluster runs on this machine, so none is started" "$work/out4"
    check "nothing is started when something listens on $taken" $?
done

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

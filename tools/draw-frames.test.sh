#!/usr/bin/env bash
# Tests tools/draw-frames.sh against stub docker, godot, dotnet and df. Never runs the real ones.
set -u
# The stubs run on whatever disk this is; the free-space case sets its own limit.
export DRAW_MIN_FREE_MB=0
script="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/draw-frames.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$work/bin" "$work/cluster/presets" "$work/ports"
# Stub ss: nobody listens, whatever runs on this machine, but in the case of a cluster that is up already.
printf '#!/usr/bin/env bash\nexit 0\n' >"$work/ports/ss"
chmod +x "$work/ports/ss"
export PATH="$work/ports:$PATH"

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

# The cases below reach the drawing: the docker stub also logs a join, the partner godot stays alive, and the drawing
# godot records its --write-movie path and prints nothing.
mkdir -p "$work/bin2"
cp "$work/bin/dotnet" "$work/bin2/dotnet"
cat >"$work/bin2/docker" <<STUB
#!/usr/bin/env bash
echo "docker \$*" >>"$work/docker2.log"
[[ "\$*" == *"config --services"* ]] && printf 'gateway\ncellserver-1\n'
[[ "\$*" == *"logs"* ]] && printf 'listening on udp\nclient joined\n'
exit 0
STUB
cat >"$work/bin2/godot" <<STUB
#!/usr/bin/env bash
echo "godot \$*" >>"$work/godot2.log"
if [[ "\$*" == *"--smoke"* ]]; then sleep 30; fi
if [[ "\$*" == *"--write-movie"* ]]; then
    while [[ \$# -gt 0 ]]; do [[ "\$1" == "--write-movie" ]] && echo "\$2" >"$work/movie-path"; shift; done
fi
exit 0
STUB
chmod +x "$work"/bin2/*
run2() { : >"$work/docker2.log"; : >"$work/godot2.log"; rm -f "$work/movie-path"; DISPLAY=:0 PATH="$work/bin2:$PATH" GODOT="$work/bin2/godot" bash "$script" "$work/cluster" "$work/out2" two-close >"$work/out2.txt" 2>&1 </dev/null; }

# Case: the movie is written under the output folder, never /tmp, and the folder is gone afterwards.
run2
movie_path="$(cat "$work/movie-path" 2>/dev/null)"
[[ "$movie_path" == "$work/out2/.draw-"* ]]
check "the movie is written under the output folder" $?
[[ -z "$(ls -A "$work/out2" 2>/dev/null | grep '^\.draw-')" ]]
check "the work folder is gone after the run" $?

# Case: too little free space is refused before drawing.
printf '#!/usr/bin/env bash\necho "Filesystem 1048576-blocks Used Available Capacity Mounted on"\necho "/dev/x 5000 4900 100 98%% /"\n' >"$work/bin2/df"
chmod +x "$work/bin2/df"
DRAW_MIN_FREE_MB=3000 run2
status=$?
[[ $status -eq 1 ]] && grep -q "there is too little free space under $work/out2 (100 MB); the drawing needs about 3 GB" "$work/out2.txt"
check "too little free space is refused before drawing" $?
! grep -q -e "--write-movie" -e "--smoke" "$work/godot2.log"
check "no godot call after the space refusal" $?
rm -f "$work/bin2/df"

# Case: a drawing whose log is empty names the log (often a full disk), not the client.
run2
grep -q "the drawing's log could not be written" "$work/out2.txt" && ! grep -q "the client never printed it" "$work/out2.txt"
check "a full disk is named, not the client" $?

# Case: the gateway wait is measured by the clock. Stub date reads a clock file, stub sleep moves it, and a slow
# docker logs call moves it by 10 seconds without ever printing the listening line.
mkdir -p "$work/bin3"
cp "$work/bin/dotnet" "$work/bin3/dotnet"
cp "$work/bin2/godot" "$work/bin3/godot"
echo 1000 >"$work/clock"
cat >"$work/bin3/date" <<STUB
#!/usr/bin/env bash
if [[ "\$*" == "+%s" ]]; then cat "$work/clock"; else exec /bin/date "\$@"; fi
STUB
cat >"$work/bin3/sleep" <<STUB
#!/usr/bin/env bash
echo \$((\$(cat "$work/clock") + \${1%.*})) >"$work/clock"
STUB
cat >"$work/bin3/docker" <<STUB
#!/usr/bin/env bash
echo "docker \$*" >>"$work/docker3.log"
[[ "\$*" == *"config --services"* ]] && printf 'gateway\ncellserver-1\n'
if [[ "\$*" == *"logs"* && "\$*" == *"gateway"* ]]; then echo \$((\$(cat "$work/clock") + 10)) >"$work/clock"; fi
exit 0
STUB
chmod +x "$work"/bin3/*
: >"$work/docker3.log"
PATH="$work/bin3:$PATH" GODOT="$work/bin3/godot" bash "$script" "$work/cluster" "$work/out3" two-close >"$work/out3.txt" 2>&1 </dev/null
status=$?
[[ $status -eq 1 ]] && grep -q "the gateway did not log 'listening on udp' within 90 seconds" "$work/out3.txt" \
    && [[ "$(grep -c "logs.*gateway" "$work/docker3.log")" -le 10 ]]
check "the gateway wait counts seconds, not turns" $?

# Case: an out folder under baselines/ (locked) is refused before anything is created or called. The folder name does
# not exist in the real repo, and must still not exist afterwards.
repo_root="$(cd "$(dirname "$script")/.." && pwd)"
ghost="$repo_root/baselines/draw-frames-test-$$"
: >"$work/docker2.log"
PATH="$work/bin2:$PATH" GODOT="$work/bin2/godot" bash "$script" "$work/cluster" "$ghost" two-close >"$work/out4.txt" 2>&1 </dev/null
status=$?
[[ $status -eq 1 ]] && grep -q "draw-frames.sh does not draw into baselines/ (it is locked); give a folder under out/" "$work/out4.txt" \
    && [[ ! -e "$ghost" && ! -s "$work/docker2.log" ]]
check "an out folder under baselines is refused" $?
rmdir "$ghost" 2>/dev/null || true

# Case: free space that cannot be read is named.
printf '#!/usr/bin/env bash\nexit 1\n' >"$work/bin2/df"
chmod +x "$work/bin2/df"
run2
status=$?
[[ $status -eq 1 ]] && grep -q "could not read the free space of $work/out2; is the folder on a disk that is mounted?" "$work/out2.txt"
check "free space that cannot be read is named" $?
rm -f "$work/bin2/df"

# Case: a leftover drawing folder from a hard-killed run is removed.
mkdir -p "$work/out2/.draw-old123"
: >"$work/out2/.draw-old123/x.png"
run2
[[ ! -e "$work/out2/.draw-old123" ]]
check "a leftover drawing folder is removed" $?

# Case: a cluster that does not start says why: what its containers logged, before it is taken down.
mkdir -p "$work/bin4"
cp "$work/bin2/dotnet" "$work/bin2/godot" "$work/bin4/"
cat >"$work/bin4/docker" <<STUB
#!/usr/bin/env bash
echo "docker \$*" >>"$work/docker4.log"
[[ "\$*" == *"config --services"* ]] && printf 'gateway\ncellserver-1\n'
[[ "\$*" == *" up "* ]] && { echo "dependency failed to start: container gametest-frames-postgres-1 exited (1)" >&2; exit 1; }
[[ "\$*" == *" logs "* ]] && echo 'postgres-1  | could not bind IPv4 address "127.0.0.1": Address already in use'
exit 0
STUB
chmod +x "$work/bin4/docker"
: >"$work/docker4.log"
PATH="$work/bin4:$PATH" GODOT="$work/bin4/godot" bash "$script" "$work/cluster" "$work/out5" two-close >"$work/out5.txt" 2>&1 </dev/null
status=$?
[[ $status -eq 1 ]] && grep -q "the cluster did not start" "$work/out5.txt"
check "a cluster that does not start is said, and is red" $?
grep -q "could not bind IPv4 address" "$work/out5.txt"
check "why it did not start is in what the containers logged" $?
asked="$(grep -n " logs " "$work/docker4.log" | head -1 | cut -d: -f1)"
down="$(grep -n " down " "$work/docker4.log" | tail -1 | cut -d: -f1)"
[[ -n "$asked" && -n "$down" && "$asked" -lt "$down" ]]
check "it is asked before they are taken down" $?

# Case: a cluster that is up already on this machine: the new one's cell servers would join its NATS. The port of the database is the compose file's.
base="$(grep -oP 'PGPORT: "\K[0-9]+' "$(dirname "$script")/../cluster/compose.yml")"
cp -r "$work/bin2" "$work/bin5"
for port in 4222 "$base"; do
    printf '#!/usr/bin/env bash\necho "LISTEN 0 4096 127.0.0.1:%s 0.0.0.0:*"\n' "$port" >"$work/bin5/ss"
    chmod +x "$work/bin5/ss"
    : >"$work/docker2.log"
    PATH="$work/bin5:$PATH" GODOT="$work/bin5/godot" DISPLAY=:0 bash "$script" "$work/cluster" "$work/out6" two-close >"$work/out6.txt" 2>&1 </dev/null
    status=$?
    [[ $status -eq 1 ]] && grep -qx "port $port is taken: another cluster runs on this machine, so none is started" "$work/out6.txt" && ! grep -q " up " "$work/docker2.log"
    check "nothing is started when something listens on $port" $?
done

echo "ok $passed of $total"
[[ $passed -eq $total ]]

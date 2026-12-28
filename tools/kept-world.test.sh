#!/usr/bin/env bash
# Tests the kept worlds of tools/cluster.sh and tools/kept-world.sh against a stub gh and a stub docker, in a folder of
# its own. Never runs the real ones, and never touches the real worlds.
# tools/kept-world.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/cluster.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
unset WORLD WORLD_NEW FORM SHADOWS LEDGER_TRIAL

mkdir -p "$work/bin" "$work/failing-cp" "$work/dying-mv"

# Three builds: of pull request 5 (form 1), 160 (form 2) and 150, which is from before worlds could be kept.
sha_of() { printf '%07ddeadbeef' "$1"; }
build() { # pull request, form or empty
    local dir
    dir="$work/home/.cache/gametest/cluster/$(sha_of "$1")"
    mkdir -p "$dir/presets"
    touch "$dir/compose.yml" "$dir/compose.full.yml" "$dir/presets/evening.json" "$dir/presets/outpost-sell.json"
    if [[ -n "$2" ]]; then
        touch "$dir/compose.world.yml"
        echo "$2" >"$dir/world-form"
    fi
}
build 5 1
build 160 2
build 150 ""

cat >"$work/bin/gh" <<'STUB'
#!/usr/bin/env bash
[[ "$1" == "api" ]] && printf '%07ddeadbeef\n' "${2##*/}"
exit 0
STUB
# Stub docker: makes the database's files as docker-ensure-initdb.sh does, unless it is told to fail once.
cat >"$work/bin/docker" <<STUB
#!/usr/bin/env bash
if [[ "\$1 \$2" == "ps -q" ]]; then
    [[ -e "$work/docker-is-down" ]] && exit 1
    [[ -e "$work/holds" && "\$4" == "volume=\$(cat "$work/holds")" ]] && echo c0ffee123456
    exit 0
fi
[[ "\$1" == "ps" ]] && exit 0
if [[ "\$*" == *" config --images"* ]]; then echo "postgres:17"; exit 0; fi
if [[ "\$1 \$2" == "image inspect" ]]; then
    [[ "\$3" == "postgres:17" && ! -e "$work/no-image" ]]
    exit
fi
echo "docker \$*" >>"$work/docker.log"
if [[ "\$*" == *docker-ensure-initdb.sh* ]]; then
    echo "the noise of a database being made"
    if [[ -e "$work/fail-once" ]]; then
        rm "$work/fail-once"
        touch "\$WORLD_DATA/half-made"
        exit 1
    fi
    echo "\$WORLD_DATA" >"$work/made-in"
    [[ -e "$work/makes-nothing" ]] && exit 0
    echo 17 >"\$WORLD_DATA/PG_VERSION"
fi
if [[ "\$*" == *" up "* ]]; then
    echo "\$WORLD|\$WORLD_DATA|\$WORLD_USER|\$LEDGER_TRIAL" >"$work/up-environment"
    if flock -n "\$KEPT_WORLDS/.lock" true; then echo free; else echo held; fi >"$work/up-lock"
    if [[ -e "$work/stays" ]]; then
        echo \$\$ >"$work/stays"
        exec sleep 60
    fi
fi
exit 0
STUB
printf '#!/usr/bin/env bash\nexit 1\n' >"$work/failing-cp/cp"
# The script is killed just as the new world is to be moved in.
cat >"$work/dying-mv/mv" <<'STUB'
#!/usr/bin/env bash
if [[ "${*: -1}" == */kept/fjord ]]; then
    kill -KILL "$PPID"
    exit 1
fi
PATH="${PATH#*:}" exec mv "$@"
STUB
chmod +x "$work"/bin/* "$work/failing-cp/cp" "$work/dying-mv/mv"
export PATH="$work/bin:$PATH" HOME="$work/home" KEPT_FREE_MB=5000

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

fresh() { # an empty folder of worlds, with a space in its path
    export KEPT_WORLDS="$work/case $((++cases))/worlds"
    kept="$KEPT_WORLDS/kept"
    aside="$KEPT_WORLDS/aside"
    copies="$KEPT_WORLDS/copies"
}
cases=0

start() { # date, NAME=value..., cluster.sh's arguments: sets rc, and out and err
    local values=("KEPT_TODAY=$1")
    shift
    while [[ "${1-}" == *=* ]]; do
        values+=("$1")
        shift
    done
    rm -f "$work/docker.log" "$work/up-environment" "$work/up-lock"
    { env "${values[@]}" "$script" "$@" >"$work/out" 2>"$work/err" </dev/null; } 2>/dev/null # not "Killed", when it is
    rc=$?
}
said() { grep -q -x -F -- "$1" "$work/out"; }
has() { grep -q -x -F -- "$2" "$1/world" 2>/dev/null; } # folder of a world, line
picture() { find "$KEPT_WORLDS" -mindepth 1 ! -name .lock -printf '%P %s %T@\n' 2>/dev/null | sort; }

stopped_with() { # stream, line, date and the rest as start: exit 1, only that line, and the folder as it was
    local stream="$1" line="$2" before other=out
    shift 2
    [[ "$stream" == out ]] && other=err
    before="$(picture)"
    start "$@"
    [[ $rc -eq 1 && "$(cat "$work/$stream")" == "$line" && ! -s "$work/$other" && "$(picture)" == "$before" ]] &&
        ! grep -q "docker compose" "$work/docker.log" 2>/dev/null
}
refused() { stopped_with err "$@"; }
goods() { # something that must not be lost
    mkdir -p "$kept/fjord/data"
    echo goods >"$kept/fjord/data/goods"
}

# The first start, and the evenings after it.
fresh
start 2026-12-27 WORLD=fjord 5
[[ $rc -eq 0 && -f "$kept/fjord/data/PG_VERSION" ]] && said 'a new world, "fjord"' &&
    has "$kept/fjord" "form 1" && has "$kept/fjord" "preset evening" && has "$kept/fjord" "evenings 1" &&
    has "$kept/fjord" "pull-request 5"
check "a first start says a new world, and makes it" $?
[[ "$(cat "$work/made-in" 2>/dev/null)" == "$KEPT_WORLDS/making/"*/data ]] && ! grep -q noise "$work/out" "$work/err"
check "the database is made in making/, and its noise is not shown" $?
! grep -q "is fetched first" "$work/out"
check "nothing is said of an image that is there" $?
[[ "$(cat "$work/up-environment" 2>/dev/null)" == "fjord|$kept/fjord/data|$(id -u):$(id -g)|" ]]
check "the cluster gets the world's name, folder and user" $?
[[ "$(cat "$work/up-lock" 2>/dev/null)" == held ]] && flock -n "$KEPT_WORLDS/.lock" true
check "the lock is held while the cluster runs, and free after it" $?
[[ "$(stat -c %a "$KEPT_WORLDS" 2>/dev/null)" == 700 ]]
check "the folder of the worlds is the user's alone" $?
[[ "$(sed 's/ .*//' "$kept/fjord/world" 2>/dev/null | paste -sd' ')" == "name form preset begun last evenings pull-request commit" &&
    "$(cd "$kept/fjord" 2>/dev/null && echo *)" == "data world" ]] &&
    has "$kept/fjord" "name fjord" && has "$kept/fjord" "begun 2026-12-27" && has "$kept/fjord" "last 2026-12-27" &&
    has "$kept/fjord" "commit $(sha_of 5)"
check "the file of the world holds only its eight keys" $?

start 2026-12-28 WORLD=fjord 5
said '"fjord", day 2, 1 evening, last played 27 December 2026'
check "the second day says 1 evening" $?
start 2026-12-29 WORLD=fjord 5
start 2026-12-30 WORLD=fjord 5
[[ $rc -eq 0 ]] && said '"fjord", day 4, 3 evenings, last played 29 December 2026' && has "$kept/fjord" "evenings 4" &&
    has "$kept/fjord" "begun 2026-12-27" && has "$kept/fjord" "last 2026-12-30" && ! grep -q initdb "$work/docker.log"
check "the fourth day says day 4, 3 evenings, last played 29 December 2026" $?
start 2026-12-30 WORLD=fjord 5
said '"fjord", day 4, 4 evenings, last played 30 December 2026' && has "$kept/fjord" "evenings 4"
check "two starts on one day are one evening" $?
start 2026-12-30 WORLD=fjord 5 evening
[[ $rc -eq 0 ]] && has "$kept/fjord" "preset evening"
check "the world's own preset may be named" $?
start 2026-12-30 WORLD=fjord LEDGER_TRIAL=1000 5
[[ "$(cat "$work/up-environment" 2>/dev/null)" == *"|" ]]
check "the ledger's trial is not run in a named world" $?

fresh
touch "$work/no-image"
start 2026-12-27 WORLD=fjord 5
rm "$work/no-image"
[[ $rc -eq 0 && "$(grep -v "^cluster of \|^shadows " "$work/out" | head -n 2)" == 'postgres:17 is not on this machine and is fetched first; that can take some minutes
a new world, "fjord"' ]]
check "an image that must be fetched is said before the world is made" $?

# WORLD_NEW.
fresh
start 2026-12-27 WORLD=fjord 5 outpost-sell
goods
start 2026-12-30 WORLD=fjord WORLD_NEW=1 5
[[ $rc -eq 0 && "$(cat "$aside/fjord-2026-12-30/data/goods" 2>/dev/null)" == goods && ! -e "$kept/fjord/data/goods" ]] &&
    said '"fjord" is put aside as fjord-2026-12-30, and a new one begins' && ! said 'a new world, "fjord"' &&
    has "$aside/fjord-2026-12-30" "begun 2026-12-27" && has "$kept/fjord" "begun 2026-12-30" &&
    has "$kept/fjord" "preset outpost-sell" && has "$kept/fjord" "evenings 1"
check "-New puts the old one aside whole, and the new one has the old one's preset" $?
start 2026-12-30 WORLD=fjord WORLD_NEW=1 5 evening
[[ $rc -eq 0 && "$(cat "$aside/fjord-2026-12-30/data/goods" 2>/dev/null)" == goods ]] &&
    said '"fjord" is put aside as fjord-2026-12-30-2, and a new one begins' &&
    has "$aside/fjord-2026-12-30-2" "begun 2026-12-30" && has "$kept/fjord" "preset evening"
check "a second on the same day is put aside as -2" $?
start 2026-12-31 WORLD=fjord WORLD_NEW=1 5
! grep -q "worlds are put aside" "$work/out" && [[ -d "$aside/fjord-2026-12-31" ]]
check "three put aside are not spoken of" $?
start 2027-01-01 WORLD=fjord WORLD_NEW=1 5
[[ "$(cd "$aside" 2>/dev/null && echo *)" == "fjord-2026-12-30 fjord-2026-12-30-2 fjord-2026-12-31 fjord-2027-01-01" &&
    "$(grep -c -x '4 worlds are put aside, [0-9]* MB in all; ask to have old ones cleared away' "$work/out")" -eq 1 ]]
check "four put aside are all there, and one line says so" $?
fresh
start 2026-12-30 WORLD=fjord WORLD_NEW=1 5
[[ $rc -eq 0 ]] && said 'a new world, "fjord"'
check "-New where there is no world begins one" $?

# Refusals: each says its line, exits 1 and leaves the folder as it was.
fresh
start 2026-12-27 WORLD=fjord 5
kept_as_it_was="each refusal says its line, exits 1 and leaves the folder as it was"
for bad in Fjord a/b .. -a 'a b' "$(printf 'a%.0s' {1..33})"; do
    refused "a world's name is a-z, 0-9 and -, at most 32 signs, such as fjord; '$bad' is not" 2026-12-28 "WORLD=$bad" 5
    check "$kept_as_it_was: the name $bad" $?
done
refused "WORLD_NEW needs WORLD" 2026-12-28 WORLD_NEW=1 5
check "$kept_as_it_was: WORLD_NEW without WORLD" $?
refused "WORLD_NEW must be 0 or 1, but it is 'yes'" 2026-12-28 WORLD=fjord WORLD_NEW=yes 5
check "$kept_as_it_was: WORLD_NEW is something else" $?
refused "a kept world runs only in the small form" 2026-12-28 WORLD=fjord FORM=full 5
check "$kept_as_it_was: the full form" $?
refused "the build of pull request #150 is from before worlds could be kept: use a later one, or play without -World" \
    2026-12-28 WORLD=fjord 150
check "$kept_as_it_was: a build from before" $?
refused '"fjord" is a world of the preset evening: play it without -Preset, or begin a new one with -New' \
    2026-12-28 WORLD=fjord 5 outpost-sell
check "$kept_as_it_was: another preset" $?
refused "there is no preset 'silo-kil'; the presets are: evening, outpost-sell" \
    2026-12-28 WORLD=fjord WORLD_NEW=1 5 silo-kil && has "$kept/fjord" "preset evening"
check "$kept_as_it_was: a preset that the build does not have" $?
refused 'too little room for "fjord": 640 MB free, 1024 needed' 2026-12-28 WORLD=fjord KEPT_FREE_MB=640 5
check "$kept_as_it_was: too little room" $?
refused 'too little room for "fjord": 640 MB free, 1024 needed' 2026-12-28 WORLD=fjord WORLD_NEW=1 KEPT_FREE_MB=640 5
check "$kept_as_it_was: too little room for a new one" $?
start 2026-12-28 WORLD=fjord KEPT_FREE_MB=1024 5
[[ $rc -eq 0 ]] && has "$kept/fjord" "evenings 2"
check "just enough room is enough" $?
free="$(df --output=avail -BM "$KEPT_WORLDS" | tail -n 1 | tr -dc 0-9)"
if ((free >= 1100)); then # more than is needed: the machine may be writing
    start 2026-12-28 KEPT_FREE_MB= WORLD=fjord 5
    [[ $rc -eq 0 ]] && has "$kept/fjord" "evenings 2"
    check "the room is asked of the machine itself" $?
fi
goods
head -c 3000000 /dev/zero >"$kept/fjord/data/much"
needed=$((1024 + $(du -sm "$kept/fjord/data" | cut -f1)))
refused "too little room for \"fjord\": 1026 MB free, $needed needed" 2026-12-28 WORLD=fjord KEPT_FREE_MB=1026 160
check "$kept_as_it_was: too little room for a copy" $?

fresh
start 2026-12-27 WORLD=fjord 160 outpost-sell
refused '"fjord" was last played with pull request #160: use that or a later one, or -New' 2026-12-28 WORLD=fjord 5
check "$kept_as_it_was: a world of a newer form" $?
start 2026-12-28 WORLD=fjord WORLD_NEW=1 5
[[ $rc -eq 0 ]] && has "$aside/fjord-2026-12-28" "form 2" && has "$kept/fjord" "form 1" &&
    has "$kept/fjord" "preset outpost-sell"
check "-New puts aside a world of a newer form" $?
start 2026-12-29 WORLD=fjord WORLD_NEW=1 5 evening
[[ $rc -eq 0 ]] && has "$aside/fjord-2026-12-29" "preset outpost-sell" && has "$kept/fjord" "preset evening"
check "-New puts aside a world of another preset" $?

unreadable() { # what is wrong, a command that does it in the world's folder
    fresh
    start 2026-12-27 WORLD=fjord 5 outpost-sell
    (cd "$kept/fjord" 2>/dev/null && eval "$2")
    refused "the world \"fjord\" cannot be read ($kept/fjord): it is left as it is" 2026-12-28 WORLD=fjord 5
    check "$kept_as_it_was: $1" $?
}
unreadable "no file of the world" 'rm world'
unreadable "an empty file of the world" ': >world'
unreadable "no form in the file" 'sed -i /^form/d world'
unreadable "a form that is no number" 'sed -i "s/^form.*/form one/" world'
unreadable "a date that is none" 'sed -i "s/^last.*/last 2026-13-45/" world'
unreadable "no data" 'mv data elsewhere'
unreadable "data without a database" 'rm data/PG_VERSION'
unreadable "a file of the world that may not be read" 'chmod 000 world'
start 2026-12-28 WORLD=fjord WORLD_NEW=1 5
[[ $rc -eq 0 && -e "$aside/fjord-2026-12-28/world" ]] && has "$kept/fjord" "preset evening"
check "-New puts aside one that cannot be read, and the new one is of the preset evening" $?

# Two at once.
fresh
start 2026-12-27 WORLD=fjord 5
mkdir -p "$KEPT_WORLDS"
exec 7>>"$KEPT_WORLDS/.lock"
flock -n 7
for new in 0 1; do
    stopped_with out "busy: a kept world is open on this machine; wait until it has stopped, then start again" \
        2026-12-28 WORLD=fjord "WORLD_NEW=$new" 5
    check "a held lock is busy (WORLD_NEW=$new)" $?
done
exec 7>&-
echo "$kept/fjord/data" >"$work/holds"
for new in 0 1; do
    stopped_with out "busy: the database of \"fjord\" is still running (c0ffee123456); wait until it has stopped, then start again" \
        2026-12-28 WORLD=fjord "WORLD_NEW=$new" 5
    check "a container with the folder is busy (WORLD_NEW=$new)" $?
done
start 2026-12-28 WORLD=dal 5
[[ $rc -eq 0 ]] && has "$kept/dal" "name dal"
check "a container with another world's folder does not make this one busy" $?
rm "$work/holds"
touch "$work/docker-is-down"
refused 'docker does not answer, so it cannot be seen whether the database of "fjord" is running; try again' \
    2026-12-28 WORLD=fjord 5
check "a docker that does not answer is not taken for a free folder" $?
rm "$work/docker-is-down"

# The folder of the worlds by another name is the same folder, so its running database is seen.
fresh
start 2026-12-27 WORLD=fjord 5
echo "$kept/fjord/data" >"$work/holds"
real="$KEPT_WORLDS"
KEPT_WORLDS="$work/case $cases/another-name"
ln -s worlds "$KEPT_WORLDS"
stopped_with out "busy: the database of \"fjord\" is still running (c0ffee123456); wait until it has stopped, then start again" \
    2026-12-28 WORLD=fjord 5
check "a running database is seen also through a link to the folder of the worlds" $?
rm "$work/holds" "$KEPT_WORLDS"
KEPT_WORLDS="$real"

# The script is killed, and what it started lives on and has the lock.
touch "$work/stays"
{ KEPT_TODAY=2026-12-28 WORLD=fjord "$script" 5 >"$work/first" 2>&1 </dev/null & } 2>/dev/null
first=$!
for _ in $(seq 300); do [[ -s "$work/stays" ]] && break; sleep 0.1; done
living="$(cat "$work/stays")"
rm "$work/stays"
{ kill -KILL "$first" && wait "$first"; } 2>/dev/null
kill -0 "$living" 2>/dev/null &&
    stopped_with out "busy: a kept world is open on this machine; wait until it has stopped, then start again" 2026-12-28 WORLD=fjord 5
check "a killed script whose cluster lives on is busy" $?
kill "$living" 2>/dev/null
for _ in $(seq 100); do kill -0 "$living" 2>/dev/null || break; sleep 0.1; done
start 2026-12-28 WORLD=fjord 5
[[ $rc -eq 0 ]] && has "$kept/fjord" "evenings 2"
check "and it is free when that has ended" $?

# A start that dies on the way.
fresh
touch "$work/fail-once"
start 2026-12-27 WORLD=fjord 5
[[ $rc -eq 1 && ! -e "$kept/fjord" && -n "$(ls "$KEPT_WORLDS/making" 2>/dev/null)" ]] &&
    grep -q -x -F 'the world "fjord" could not be made: nothing is changed' "$work/err" && grep -q noise "$work/err" &&
    ! grep -q " up " "$work/docker.log"
died=$?
start 2026-12-27 WORLD=fjord 5
[[ $died -eq 0 && $rc -eq 0 && -f "$kept/fjord/data/PG_VERSION" && ! -e "$kept/fjord/data/half-made" &&
    -z "$(ls -A "$KEPT_WORLDS/making")" ]] && said 'a new world, "fjord"'
check "a start that dies while the world is made leaves no world, and the next start makes it" $?
goods
touch "$work/makes-nothing"
start 2026-12-28 WORLD=fjord WORLD_NEW=1 5
rm "$work/makes-nothing"
[[ $rc -eq 1 && "$(cat "$kept/fjord/data/goods" 2>/dev/null)" == goods && -z "$(ls -A "$aside" 2>/dev/null)" ]] &&
    grep -q -x -F 'the world "fjord" could not be made: nothing is changed' "$work/err" && grep -q noise "$work/err" &&
    ! grep -q " up " "$work/docker.log"
check "a making that says it went well and left no database is not trusted" $?
touch "$work/fail-once"
start 2026-12-28 WORLD=fjord WORLD_NEW=1 5
[[ $rc -eq 1 && "$(cat "$kept/fjord/data/goods" 2>/dev/null)" == goods && -z "$(ls -A "$aside" 2>/dev/null)" ]] &&
    has "$kept/fjord" "last 2026-12-27"
check "a new one that cannot be made leaves the old one in its place" $?
rm -f "$work/fail-once"
start 2026-12-28 PATH="$work/dying-mv:$PATH" WORLD=fjord WORLD_NEW=1 5
[[ $rc -eq 137 && ! -e "$kept/fjord" && "$(cat "$aside/fjord-2026-12-28/data/goods" 2>/dev/null)" == goods ]]
died=$?
start 2026-12-28 WORLD=fjord 5
[[ $died -eq 0 && $rc -eq 0 && "$(cat "$aside/fjord-2026-12-28/data/goods" 2>/dev/null)" == goods ]] &&
    said 'a new world, "fjord"' && has "$kept/fjord" "evenings 1"
check "a start that dies between putting aside and moving in loses nothing" $?

# Before a build that writes things in another way.
fresh
start 2026-12-27 WORLD=fjord 5
goods
start 2026-12-30 PATH="$work/failing-cp:$PATH" WORLD=fjord 160
[[ $rc -eq 1 && -z "$(ls -A "$copies" 2>/dev/null)" ]] && has "$kept/fjord" "form 1" && has "$kept/fjord" "last 2026-12-27" &&
    grep -q -x -F 'the world "fjord" could not be copied: it is left as it is' "$work/err" && ! grep -q " up " "$work/docker.log" 2>/dev/null
check "a copy that fails leaves the world with its old form" $?
start 2026-12-30 WORLD=fjord 160
[[ $rc -eq 0 && "$(cat "$copies/fjord-form1-2026-12-30/data/goods" 2>/dev/null)" == goods &&
    "$(cat "$kept/fjord/data/goods" 2>/dev/null)" == goods ]] &&
    said '"fjord" is copied first, as fjord-form1-2026-12-30: this build writes things in another way' &&
    said '"fjord", day 4, 1 evening, last played 27 December 2026' &&
    has "$copies/fjord-form1-2026-12-30" "form 1" && has "$copies/fjord-form1-2026-12-30" "last 2026-12-27" &&
    has "$kept/fjord" "form 2" && has "$kept/fjord" "pull-request 160"
check "a higher form copies first and then writes the new number" $?
start 2026-12-30 WORLD=fjord 160
[[ $rc -eq 0 && "$(cd "$copies" 2>/dev/null && echo *)" == fjord-form1-2026-12-30 ]]
check "the same form is not copied again" $?

# Only what is in the script's own making/ is ever removed.
fresh
start 2026-12-27 WORLD=fjord 5
mkdir -p "$KEPT_WORLDS/making"
rmdir "$KEPT_WORLDS/making"
ln -s kept "$KEPT_WORLDS/making"
before="$(picture)"
start 2026-12-28 WORLD=fjord WORLD_NEW=1 5
[[ $rc -eq 1 && "$(cat "$work/err")" == "$KEPT_WORLDS/making is not a folder of its own: nothing is changed" &&
    "$(picture)" == "$before" && -f "$kept/fjord/data/PG_VERSION" ]]
check "a making/ that leads somewhere else is not emptied" $?
rm -f "$KEPT_WORLDS/making"
mkdir -p "$KEPT_WORLDS/making/old" "$KEPT_WORLDS/making/.hidden" "$kept/fjord"
ln -s ../kept/fjord "$KEPT_WORLDS/making/link"
start 2026-12-28 WORLD=fjord 5
[[ $rc -eq 0 && -z "$(ls -A "$KEPT_WORLDS/making")" && -f "$kept/fjord/data/PG_VERSION" ]]
check "a link in making/ is removed, and not what it leads to" $?

mkdir -p "$KEPT_WORLDS/making/stuck"
touch "$KEPT_WORLDS/making/stuck/thing"
chmod 555 "$KEPT_WORLDS/making/stuck"
goods
for new in 0 1; do
    before="$(picture)"
    start 2026-12-29 WORLD=fjord "WORLD_NEW=$new" 5
    [[ $rc -eq 1 && "$(tail -n 1 "$work/err")" == "$KEPT_WORLDS/making cannot be emptied: the world \"fjord\" is left as it is" &&
        "$(picture)" == "$before" ]] && ! grep -q "docker compose" "$work/docker.log" 2>/dev/null
    check "a making/ that cannot be emptied is said, and the world is left as it is (WORLD_NEW=$new)" $?
done
chmod 755 "$KEPT_WORLDS/making/stuck"

echo "ok $passed of $total"
[[ $passed -eq $total ]]

# The folder of a kept world. Sourced by tools/cluster.sh, from its own folder, and only when WORLD is given.
# Under ~/.local/share/gametest/worlds (mode 700):
#   kept/<name>/world        name, form, preset, begun, last, evenings, pull-request, commit; one "key value" a line
#   kept/<name>/data/        PostgreSQL's files, owned by the user
#   aside/<name>-<date>[-2]  put aside with WORLD_NEW
#   copies/<name>-form<N>-<date>[-2]  taken before a build that writes things in another way
#   making/                  half-made; emptied by the next start
#   .lock                    held for as long as a kept world is open
# No world, none put aside and no copy is ever erased here: the one removal is kept_empty_making's.
# KEPT_WORLDS (the folder), KEPT_TODAY (YYYY-MM-DD) and KEPT_FREE_MB are for the tests.
#
# Every name here begins with kept_, or is local: cluster.sh removes "$tmp" when it ends, so no function here may have
# a variable called that.
# shellcheck shell=bash

kept_root="${KEPT_WORLDS:-$HOME/.local/share/gametest/worlds}"

kept_refuse() {
    printf '%s\n' "$1" >&2
    exit 1
}

kept_busy() { # to standard output, as cluster.sh's own
    printf '%s\n' "$1"
    exit 1
}

kept_check_name() { # name
    local LC_ALL=C
    [[ "$1" =~ ^[a-z0-9][a-z0-9-]{0,31}$ ]] ||
        kept_refuse "a world's name is a-z, 0-9 and -, at most 32 signs, such as fjord; '$1' is not"
    kept_name="$1"
}

kept_check_build() { # build's folder, pull request
    [[ -f "$1/compose.world.yml" ]] && [[ -f "$1/world-form" ]] && [[ "$(<"$1/world-form")" =~ ^[1-9][0-9]{0,5}$ ]] ||
        kept_refuse "the build of pull request #$2 is from before worlds could be kept: use a later one, or play without -World"
}

# One kept world at a time on the machine. The descriptor is never closed, and everything that cluster.sh starts inherits
# it, so the lock is free only when all of it has ended. Not 9: that is remote-cluster.sh's, inherited in the same way.
kept_lock() {
    mkdir -p "$kept_root"
    chmod 700 "$kept_root"
    # Docker knows a container's folder by the name it was given, so the worlds have one name whichever way one came here.
    kept_root="$(realpath -e -- "$kept_root")"
    exec 8>>"$kept_root/.lock"
    flock -n 8 ||
        kept_busy "busy: a kept world is open on this machine; wait until it has stopped, then start again"
}

kept_is_date() { [[ "$1" =~ ^[0-9]{4}-[0-9]{2}-[0-9]{2}$ ]] && date -u -d "$1" +%F >/dev/null 2>&1; }

kept_days() { echo $(($(date -u -d "$1" +%s) / 86400)); }

# Reads the world into kept_form, kept_old_preset, kept_begun, kept_last, kept_evenings and kept_last_pr; 1 when it, or
# its database, is not there or cannot be understood.
kept_read() { # the world's folder
    local key value
    local -A read_keys=()
    [[ -f "$1/world" ]] && [[ -r "$1/world" ]] && [[ -f "$1/data/PG_VERSION" ]] || return 1
    while read -r key value || [[ -n "$key" ]]; do
        [[ -n "$key" ]] && read_keys["$key"]="$value"
    done <"$1/world"
    for key in name form preset begun last evenings pull-request commit; do
        [[ -n "${read_keys[$key]:-}" ]] || return 1
    done
    [[ "${read_keys[form]}" =~ ^[1-9][0-9]{0,5}$ ]] || return 1
    [[ "${read_keys[evenings]}" =~ ^[1-9][0-9]{0,5}$ ]] || return 1
    kept_is_date "${read_keys[begun]}" || return 1
    kept_is_date "${read_keys[last]}" || return 1
    kept_form="${read_keys[form]}"
    kept_old_preset="${read_keys[preset]}"
    kept_begun="${read_keys[begun]}"
    kept_last="${read_keys[last]}"
    kept_evenings="${read_keys[evenings]}"
    kept_last_pr="${read_keys[pull-request]}"
}

# After kept_check_build and kept_lock: looks at the rest that may refuse the start, and changes nothing. Sets kept_preset, the preset to start with.
kept_open() { # build's folder, pull request, commit, preset or empty, new (0 or 1)
    local asked="$4" holders free needed=1024
    kept_build_form="$(<"$1/world-form")"
    kept_pr="$2"
    kept_sha="$3"
    kept_new="$5"
    kept_here="$kept_root/kept/$kept_name"
    kept_today="${KEPT_TODAY:-$(date +%F)}"
    kept_exists=0
    kept_copies=0
    kept_old_preset=""

    # PostgreSQL does not protect a folder that two containers share, so a Docker that does not answer is no "no".
    holders="$(timeout 10 docker ps -q --filter "volume=$kept_here/data" 2>/dev/null)" ||
        kept_refuse "docker does not answer, so it cannot be seen whether the database of \"$kept_name\" is running; try again"
    [[ -z "$holders" ]] ||
        kept_busy "busy: the database of \"$kept_name\" is still running (${holders//$'\n'/, }); wait until it has stopped, then start again"

    if [[ -e "$kept_here" ]] || [[ -L "$kept_here" ]]; then
        kept_exists=1
        # One that is put aside is moved as it is, whatever is in it: a new one is always a way on.
        if ! kept_read "$kept_here"; then
            ((kept_new)) || kept_refuse "the world \"$kept_name\" cannot be read ($kept_here): it is left as it is"
        elif ! ((kept_new)); then
            ((kept_form <= kept_build_form)) ||
                kept_refuse "\"$kept_name\" was last played with pull request #$kept_last_pr: use that or a later one, or -New"
            [[ -z "$asked" ]] || [[ "$asked" == "$kept_old_preset" ]] ||
                kept_refuse "\"$kept_name\" is a world of the preset $kept_old_preset: play it without -Preset, or begin a new one with -New"
            if ((kept_form < kept_build_form)); then
                kept_copies=1
                needed=$((needed + $(du -sm "$kept_here/data" | cut -f1)))
            fi
        fi
    fi
    kept_preset="${asked:-${kept_old_preset:-evening}}"

    free="${KEPT_FREE_MB:-$(df --output=avail -BM "$kept_root" | tail -n 1 | tr -dc 0-9)}"
    ((free >= needed)) || kept_refuse "too little room for \"$kept_name\": $free MB free, $needed needed"
}

# The only removal. making/ must be a folder of its own, and each thing is removed only when it lies right in it.
kept_empty_making() {
    local real thing
    kept_making="$kept_root/making"
    [[ -e "$kept_making" ]] || [[ -L "$kept_making" ]] || mkdir "$kept_making"
    real="$kept_root/making"
    [[ -d "$kept_making" ]] && [[ "$(realpath -e -- "$kept_making")" == "$real" ]] ||
        kept_refuse "$kept_making is not a folder of its own: nothing is changed"
    while IFS= read -r -d '' thing; do
        [[ "$(realpath -e -- "$(dirname -- "$thing")")" == "$real" ]] ||
            kept_refuse "$thing is not in $kept_making: it is left as it is"
        rm -rf --one-file-system -- "$thing" || true # seen below
    done < <(find "$kept_making" -mindepth 1 -maxdepth 1 -print0)
    thing="$(ls -A -- "$kept_making")" && [[ -z "$thing" ]] ||
        kept_refuse "$kept_making cannot be emptied: the world \"$kept_name\" is left as it is"
}

kept_free_name() { # folder, name: the name, or the name with -2, -3 and so on, that is not taken there
    local name="$2" number=1
    while [[ -e "$1/$name" ]] || [[ -L "$1/$name" ]]; do
        number=$((number + 1))
        name="$2-$number"
    done
    echo "$name"
}

# Written beside, synced and moved in, so that the file is the old one or the new one and never half.
kept_write() { # the world's folder, begun, evenings
    local beside
    beside="$(mktemp "$kept_making/file-XXXXXX")"
    printf '%s\n' "name $kept_name" "form $kept_build_form" "preset $kept_preset" "begun $2" "last $kept_today" \
        "evenings $3" "pull-request $kept_pr" "commit $kept_sha" >"$beside"
    sync -- "$beside"
    mv -T -- "$beside" "$1/world"
    sync -- "$1"
}

# The making hides what Docker says, and so also that it fetches the image. When it cannot be told, nothing is said.
kept_say_fetch() {
    local image
    image="$(docker compose -f compose.yml -f compose.world.yml config --images postgres 2>/dev/null)" || return 0
    if [[ -n "$image" ]] && [[ "$image" != *$'\n'* ]] && ! docker image inspect "$image" >/dev/null 2>&1; then
        echo "$image is not on this machine and is fetched first; that can take some minutes"
    fi
}

# Makes a new world whole in making/, then moves the old one aside and the new one in. PostgreSQL refuses a half-made
# database for ever ("exists but is not empty"), so none is ever made in its final place.
kept_make() {
    local new noise name=""
    new="$(mktemp -d "$kept_making/world-XXXXXX")"
    mkdir "$new/data"
    export WORLD_DATA="$new/data"
    kept_say_fetch
    if ! noise="$(docker compose -f compose.yml -f compose.world.yml run --rm --no-deps \
        --entrypoint docker-ensure-initdb.sh postgres </dev/null 2>&1)" || [[ ! -f "$new/data/PG_VERSION" ]]; then
        printf '%s\n' "$noise" >&2
        kept_refuse "the world \"$kept_name\" could not be made: nothing is changed"
    fi
    kept_write "$new" "$kept_today" 1
    sync -f -- "$new"
    if ((kept_exists)); then
        name="$(kept_free_name "$kept_root/aside" "$kept_name-$kept_today")"
        mv -T -- "$kept_here" "$kept_root/aside/$name"
    fi
    mv -T -- "$new" "$kept_here"
    if [[ -n "$name" ]]; then
        echo "\"$kept_name\" is put aside as $name, and a new one begins"
    else
        echo "a new world, \"$kept_name\""
    fi
}

# A copy is whole before it gets its name, and the world gets its new number only after that.
kept_copy() {
    local copy name
    copy="$(mktemp -d "$kept_making/copy-XXXXXX")"
    cp -a -- "$kept_here/." "$copy/" && sync -f -- "$copy" ||
        kept_refuse "the world \"$kept_name\" could not be copied: it is left as it is"
    name="$(kept_free_name "$kept_root/copies" "$kept_name-form$kept_form-$kept_today")"
    mv -T -- "$copy" "$kept_root/copies/$name"
    echo "\"$kept_name\" is copied first, as $name: this build writes things in another way"
}

# Makes the world ready for the start, in the build's folder, after kept_open. Exports what compose.world.yml reads.
kept_ready() {
    local day word=evenings evenings count
    kept_empty_making
    mkdir -p "$kept_root/kept" "$kept_root/aside" "$kept_root/copies"
    export WORLD="$kept_name" WORLD_USER
    WORLD_USER="$(id -u):$(id -g)"
    # The trial of the ledger books its own things, and they are not to stay in a world that is kept.
    export LEDGER_TRIAL=""

    if ((kept_new)) || ! ((kept_exists)); then
        kept_make
    else
        if ((kept_copies)); then
            kept_copy
        fi
        day=$(($(kept_days "$kept_today") - $(kept_days "$kept_begun") + 1))
        if ((kept_evenings == 1)); then
            word=evening
        fi
        evenings="$kept_evenings"
        if [[ "$kept_last" != "$kept_today" ]]; then
            evenings=$((evenings + 1))
        fi
        kept_write "$kept_here" "$kept_begun" "$evenings"
        echo "\"$kept_name\", day $day, $kept_evenings $word, last played $(LC_ALL=C date -u -d "$kept_last" '+%-d %B %Y')"
    fi
    export WORLD_DATA="$kept_here/data"

    count="$(find "$kept_root/aside" -mindepth 1 -maxdepth 1 -printf 'x\n' | wc -l)"
    if ((count > 3)); then
        echo "$count worlds are put aside, $(du -sm "$kept_root/aside" | cut -f1) MB in all; ask to have old ones cleared away"
    fi
}

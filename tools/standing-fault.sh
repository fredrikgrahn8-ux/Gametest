#!/usr/bin/env bash
# Lays one planted fault on today's code and puts it to its judge: tools/standing-fault.sh <drill-branch> <judge> <expected>
# The fault is the drill branch's own change (git diff <merge-base> origin/<branch>), laid by a three-way apply.
# <expected> is a fixed string the judge's red output must contain, tied to the fault: for botcheck a word of the red
# verdict ("stale writes", "twice", "under the floor handOversAtLeast"), for build a diagnostic id ("CS0219"). Without
# it the fault is not caught for its own reason, so a missing expected string is refused. For mutation it is instead
# a space-separated list of repo-relative files.
# Judges: build    the strict build of ci.yml (the STRICT flags read from it), caught only by a compiler diagnostic;
#                  today's code is built clean first (red there: the judge did not run); the fault is caught only if
#                  the expected id is an error in one of the files the fault touched, any other error is "no longer applies".
#         mutation tools/mutation.sh into a temporary directory, then tools/mutation-summary.sh on its report; the
#                  expected files are repo-relative paths, and the fault is caught only if every one of them reads
#                  "red" in the summary (a file missing from the report is not red). Stryker not running reads "did
#                  not run". A fault touching a binary file reads "no longer applies".
#         botcheck tools/publish-cluster.sh into a temporary directory, then tools/bot-check.sh on it (small form),
#                  caught only by a verdict line "bot check: red: ..." that contains the expected string. A run that
#                  also ends the bots badly (lost after welcome, refused) reads "did not run", so a fault cannot be
#                  caught by dropping bots. A fault touching a binary file reads "no longer applies".
#         sheets   the weapons' sheets as ci.yml's sheets and sheets-compare judge them: tools/draw-sheet.sh five times
#                  (GODOT passed on), the measures of runs 2 to 5 against run 1 and run 1 against measures/weapons.tsv
#                  (byte for byte), then tools/frames-judge.sh on the five drawings against baselines/sheets/weapons at
#                  thresholds/frames.json. It ends in one verdict line, "sheets: lit <green|red>, silhouette
#                  <green|red>, measures <green|red>" (a sheet is green only when all five of its comparison lines read
#                  "ok"), and the fault is caught only if that line contains the expected string: "lit red, silhouette
#                  red" needs both sheets red, "lit red, silhouette green" the lit sheet red and the silhouette within
#                  tolerance, "measures red" the measures differing, and "lit green, silhouette green, measures green"
#                  is the stability drill (the same drawing five times, all within tolerance, the measures equal), whose
#                  caught condition is green. Any other line is "MISSED". A drawing that fails, a missing baseline or
#                  measures file, or a comparison without a report reads "did not run".
#         scene    the silo as the same two jobs judge it: tools/draw-locked.sh five times (GODOT passed on), then
#                  tools/frames-judge.sh on the five pictures against baselines/scenes/silo at the same tolerance. It ends
#                  in one verdict line, "scene: <green|red>" (green only when all five comparison lines read "ok"), and the
#                  fault is caught only if that line contains the expected string. The sheets that are drawn with it are
#                  not looked at. "Did not run" as for sheets.
#                  A red of these two is the fault's only where today's code is green: the control, drill/22, must be caught in
#                  the same run. The sheets take the renderer that Godot chooses. GitHub's machines have no Vulkan; one that
#                  has draws every sheet otherwise, and needs a GODOT that adds --rendering-method gl_compatibility.
# Run from a checkout with full history (the branch is read as origin/<branch>) and without uncommitted changes to
# tracked files. The tree is restored on every exit (only the files the fault touched; files that were there before
# as untracked are never removed).
# Prints one line: "<branch>: caught by <judge>" (exit 0), "<branch>: MISSED by <judge>" (exit 1),
# "<branch>: no longer applies to today's code" (exit 2), or "<branch>: the judge did not run: <why>" (exit 3,
# also for an unknown judge or a branch that does not exist). Anything but exit 0 is "not caught".
# Environment passed on unchanged: BOT_CHECK_GATEWAY and BOT_CHECK_REGISTRY, GODOT (for sheets and scene); FORM is not used (small form always).
# Count a run by exit code (0 = caught), not by printed lines; a usage error prints no "<branch>:" line.
#   STANDING_FAULT_CLUSTER_HOOK  an executable path (no arguments, no spaces) run as "$hook <published-dir>" before bot-check.sh (for botcheck): an
#                                isolated Compose copy of the cluster can be put in place there.
#   STANDING_FAULT_PUBLISHED     a directory to publish into instead of a temporary one (emptied first by the caller;
#                                kept afterwards).
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

if [[ $# -ne 3 ]] || [[ -z "$3" ]]; then
    echo "usage: standing-fault.sh <drill-branch> <judge: build|botcheck|mutation|sheets|scene> <expected>" >&2
    exit 3
fi
branch="$1"
judge="$2"
expected="$3"

verdict_not_run() {
    echo "$branch: the judge did not run: $1"
    exit 3
}

case "$judge" in
    build | botcheck | mutation | sheets | scene) ;;
    *) verdict_not_run "unknown judge '$judge'" ;;
esac
if ! git rev-parse --verify --quiet "refs/remotes/origin/$branch^{commit}" >/dev/null; then
    verdict_not_run "no branch origin/$branch"
fi
if [[ -n "$(git status --porcelain --untracked-files=no)" ]]; then
    verdict_not_run "the working tree has uncommitted changes to tracked files"
fi
base="$(git merge-base "origin/$branch" HEAD)" || verdict_not_run "no common history with origin/$branch"

# The files the fault touches; the ones not in HEAD that already exist as untracked files are never removed.
mapfile -t touched < <(git diff --name-only --no-renames "$base" "origin/$branch")
if [[ ${#touched[@]} -eq 0 ]]; then
    verdict_not_run "origin/$branch changes nothing"
fi
keep=()
for f in "${touched[@]}"; do
    if ! git cat-file -e "HEAD:$f" 2>/dev/null && [[ -e "$f" ]]; then
        keep+=("$f")
    fi
done

tmp="$(mktemp -d)"
published="${STANDING_FAULT_PUBLISHED:-$tmp/cluster}"
restore() {
    git reset -q 2>/dev/null || true
    local f k skip
    for f in "${touched[@]}"; do
        if git cat-file -e "HEAD:$f" 2>/dev/null; then
            git checkout -q HEAD -- "$f" 2>/dev/null || true
        else
            skip=0
            for k in ${keep[@]+"${keep[@]}"}; do
                [[ "$k" == "$f" ]] && skip=1
            done
            [[ "$skip" == 0 ]] && rm -f -- "$f"
        fi
    done
    rm -rf "$tmp"
}
trap restore EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

# The strict flags are the STRICT variable of ci.yml, read from there so the two never differ.
strict=()
if [[ "$judge" == "build" ]]; then
    read -r -a strict < <(awk '/^  STRICT: >-/ {on=1; next} on && /^    -/ {printf "%s ", $1; next} on {exit}' .github/workflows/ci.yml)
    if [[ ${#strict[@]} -eq 0 ]]; then
        verdict_not_run "no STRICT flags in .github/workflows/ci.yml"
    fi
    if ! dotnet restore >"$tmp/restore.log" 2>&1; then
        tail -n 5 "$tmp/restore.log" >&2
        verdict_not_run "dotnet restore failed"
    fi
    if ! dotnet build --no-restore -c Release "${strict[@]}" >"$tmp/clean.log" 2>&1; then
        grep -E 'error ' "$tmp/clean.log" | head -n 5 >&2
        verdict_not_run "today's code is red without the fault"
    fi
fi

if ! git diff --binary "$base" "origin/$branch" | git apply -3 --whitespace=nowarn 2>"$tmp/apply.err" \
    || [[ -n "$(git ls-files -u)" ]] \
    || grep -rIl -E '^(<<<<<<<|>>>>>>>) ' -- "${touched[@]}" >/dev/null 2>&1; then
    echo "$branch: no longer applies to today's code"
    exit 2
fi

if [[ "$judge" == "build" ]]; then
    if dotnet build --no-restore -c Release "${strict[@]}" >"$tmp/build.log" 2>&1; then
        echo "$branch: MISSED by build"
        exit 1
    fi
    # The errors, as "<file>(<line>,<col>): error <id>: ..."; the planted one is the expected id in a touched file.
    mapfile -t errors < <(grep -E -o '[^ ]+\([0-9]+,[0-9]+\): error [A-Z]+[0-9]+' "$tmp/build.log" | sort -u)
    found=0
    other=0
    for e in "${errors[@]}"; do
        file="${e%%(*}"
        ours=0
        for f in "${touched[@]}"; do
            [[ "$file" == "$f" || "$file" == */"$f" ]] && ours=1
        done
        if [[ "$ours" == 1 && "$e" == *"error $expected" ]]; then
            found=1
        else
            other=1
        fi
    done
    if [[ "$found" == 1 && "$other" == 0 ]]; then
        echo "$branch: caught by build ($expected)"
        exit 0
    fi
    if [[ "$found" == 1 ]]; then
        echo "$branch: no longer applies to today's code (the build has other errors besides $expected)"
        exit 2
    fi
    if [[ ${#errors[@]} -gt 0 ]]; then
        echo "$branch: no longer applies to today's code (the build fails, but not with $expected in the fault's files)"
        exit 2
    fi
    tail -n 5 "$tmp/build.log" >&2
    verdict_not_run "the build failed without a compiler diagnostic"
fi

if [[ "$judge" == "mutation" ]]; then
    read -r -a want <<<"$expected"
    if [[ ${#want[@]} -eq 0 ]]; then
        verdict_not_run "no files expected"
    fi
    mkdir -p "$tmp/mutation"
    if ! tools/mutation.sh "$tmp/mutation" >"$tmp/mutation.log" 2>&1; then
        tail -n 5 "$tmp/mutation.log" >&2
        verdict_not_run "stryker did not run"
    fi
    tools/mutation-summary.sh "$tmp/mutation/mutation-report.json" >"$tmp/summary.log" 2>&1
    summary_status=$?
    cat "$tmp/summary.log" >&2
    if [[ "$summary_status" == 3 || "$summary_status" == 2 ]]; then
        verdict_not_run "no readable mutation summary"
    fi
    missed=()
    for f in "${want[@]}"; do
        grep -q -F -- "red $f " "$tmp/summary.log" || missed+=("$f")
    done
    if [[ ${#missed[@]} -eq 0 ]]; then
        echo "$branch: caught by mutation (${want[*]})"
        exit 0
    fi
    echo "$branch: MISSED by mutation (not red: ${missed[*]})"
    exit 1
fi

# What the two judges of pictures share. Each needs what it is held against: without it nothing is drawn.
need() { # files
    local f
    for f in "$@"; do
        [[ -f "$f" ]] || verdict_not_run "$f is missing"
    done
}
# Five drawings into $tmp/drawn-1 to -5, as the five runs of ci.yml's sheets job draw them, and the pictures of one folder
# of each laid out as frames-judge.sh reads them (frames-1 to frames-5).
draw_five() { # what is drawn, the folder in each drawing, the script and its argument after the folder
    local what="$1" folder="$2" script="$3" n
    shift 3
    for n in 1 2 3 4 5; do
        if ! "$script" "$tmp/drawn-$n" "$@" >"$tmp/draw-$n.log" 2>&1; then
            tail -n 5 "$tmp/draw-$n.log" >&2
            verdict_not_run "drawing $n of the $what failed"
        fi
        mkdir -p "$tmp/cmp/frames-$n"
        cp "$tmp/drawn-$n/$folder"/*.png "$tmp/cmp/frames-$n/" || verdict_not_run "drawing $n of the $what gave no picture"
    done
}
# The pictures at the owner's tolerance, by the same judge as sheets-compare.
compare_five() { # what is compared, the baselines
    local judge_status=0
    bash tools/frames-judge.sh "$tmp/cmp" "$2" thresholds/frames.json >"$tmp/judge.log" 2>&1 || judge_status=$?
    cat "$tmp/judge.log" >&2
    if [[ "$judge_status" -ge 2 ]] || grep -q '^red: ' "$tmp/judge.log" || grep -q $'\tno report$' "$tmp/judge.log"; then
        verdict_not_run "the $1 not compared (frames-judge.sh exit $judge_status)"
    fi
}
# Each picture has five comparison lines (runs 2 to 5 against run 1, run 1 against its baseline); green only if all are ok.
colour() { # the picture's name
    local rows bad
    rows="$(awk -F'\t' -v n="$1" '$1 == n' "$tmp/judge.log" | wc -l)"
    bad="$(awk -F'\t' -v n="$1" '$1 == n && $3 != "ok"' "$tmp/judge.log" | wc -l)"
    if [[ "$rows" -ne 5 ]]; then
        echo "missing"
    elif [[ "$bad" -eq 0 ]]; then
        echo "green"
    else
        echo "red"
    fi
}
# The verdict line, and whether it holds the fault's own reason.
settle() { # the line
    echo "$1" >&2
    if grep -q -F -- "$expected" <<<"$1"; then
        echo "$branch: caught by $judge ($expected)"
        exit 0
    fi
    echo "$branch: MISSED by $judge (${1#"$judge: "})"
    exit 1
}

if [[ "$judge" == "sheets" ]]; then
    need measures/weapons.tsv baselines/sheets/weapons/weapons-lit.png baselines/sheets/weapons/weapons-silhouette.png
    draw_five sheets . tools/draw-sheet.sh weapons
    # The measures, byte for byte, as sheets-compare compares them.
    measures=green
    for n in 2 3 4 5; do
        if ! cmp -s "$tmp/drawn-1/weapons.tsv" "$tmp/drawn-$n/weapons.tsv"; then
            echo "measures: run $n differs from run 1" >&2
            measures=red
        fi
    done
    if ! cmp -s measures/weapons.tsv "$tmp/drawn-1/weapons.tsv"; then
        echo "measures: run 1 differs from measures/weapons.tsv" >&2
        diff measures/weapons.tsv "$tmp/drawn-1/weapons.tsv" >&2 || true
        measures=red
    fi
    compare_five "sheets were" baselines/sheets/weapons
    lit="$(colour weapons-lit)"
    silhouette="$(colour weapons-silhouette)"
    if [[ "$lit" == missing || "$silhouette" == missing ]]; then
        verdict_not_run "the sheets judge did not give five lines for each sheet"
    fi
    settle "sheets: lit $lit, silhouette $silhouette, measures $measures"
fi

if [[ "$judge" == "scene" ]]; then
    need baselines/scenes/silo/silo.png
    draw_five scene scene tools/draw-locked.sh
    compare_five "scene was" baselines/scenes/silo
    scene="$(colour silo)"
    [[ "$scene" != missing ]] || verdict_not_run "the scene judge did not give five lines for silo"
    settle "scene: $scene"
fi

# botcheck
if ! tools/publish-cluster.sh "$published" >"$tmp/publish.log" 2>&1; then
    tail -n 5 "$tmp/publish.log" >&2
    verdict_not_run "the cluster did not publish"
fi
if [[ -n "${STANDING_FAULT_CLUSTER_HOOK:-}" ]]; then
    if ! $STANDING_FAULT_CLUSTER_HOOK "$published"; then
        verdict_not_run "the cluster hook failed"
    fi
fi
unset FORM
check_status=0
tools/bot-check.sh "$published" >"$tmp/botcheck.log" 2>&1 || check_status=$?
cat "$tmp/botcheck.log" >&2
if [[ "$check_status" == 0 ]]; then
    echo "$branch: MISSED by botcheck"
    exit 1
fi
# The cluster not starting, the bots ending badly, or an unreadable report is the judge not running; the red must
# also carry the fault's own reason, so bots that never connected or an empty history cannot read as caught.
if grep -E -q '^bot check: red: (the cluster did not start|the bots. run ended|cellserver-1 was not replaced|could not read)' "$tmp/botcheck.log" \
    || ! grep -q '^bot check: red: ' "$tmp/botcheck.log"; then
    verdict_not_run "the bot check went red before its verdict (exit $check_status)"
fi
# Bots that never arrived make every floor read under: never a fault's own reason, whatever the expected string.
if grep '^bot check: red: ' "$tmp/botcheck.log" | grep -q -E 'never connected|no bot started|history is empty'; then
    verdict_not_run "the bots never arrived: $(grep '^bot check: red: ' "$tmp/botcheck.log" | head -n 1)"
fi
if ! grep '^bot check: red: ' "$tmp/botcheck.log" | grep -q -F -- "$expected"; then
    verdict_not_run "the bot check is red, but not with '$expected': $(grep '^bot check: red: ' "$tmp/botcheck.log" | head -n 1)"
fi
echo "$branch: caught by botcheck ($expected)"
exit 0

#!/usr/bin/env bash
# Tests tools/standing-fault.sh (the botcheck, sheets and scene judges) in a temporary git repo with stub tools: publish,
# bot-check, draw-sheet, draw-locked and frames-judge. Never runs the real ones, draws nothing and fetches nothing.
# tools/standing-fault.test.sh
set -uo pipefail
# The test must never reach the real repository or config, even when run from a git hook.
unset GIT_DIR GIT_WORK_TREE GIT_INDEX_FILE GIT_COMMON_DIR GIT_OBJECT_DIRECTORY GIT_ALTERNATE_OBJECT_DIRECTORIES
export GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
unset STANDING_FAULT_CLUSTER_HOOK STANDING_FAULT_PUBLISHED FORM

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

# A fresh fake repo with an origin, the stubs, and the branch "fault" pushed to origin.
setup() {
    rm -rf "$work/repo" "$work/origin.git"
    git init -q --bare "$work/origin.git"
    git init -q -b main "$work/repo"
    mkdir -p "$work/repo/tools"
    (
        cd "$work/repo" || exit 1
        git config user.name test
        git config user.email test@example.invalid
        cp "$here/standing-fault.sh" tools/standing-fault.sh
        printf '#!/usr/bin/env bash\nmkdir -p "$1"\nexit 0\n' >tools/publish-cluster.sh
        printf '#!/usr/bin/env bash\necho "bot check: red: stale writes"\nexit 1\n' >tools/bot-check.sh
        chmod +x tools/*.sh
        echo base >a.txt
        git add a.txt tools
        git commit -q -m base
        git remote add origin "$work/origin.git"
        git checkout -q -b fault
        echo changed >a.txt
        echo planted >new.txt
        git add a.txt new.txt
        git commit -q -m fault
        git push -q origin fault
        git checkout -q main
        git fetch -q origin
    ) >/dev/null 2>&1
}

setup
out="$(cd "$work/repo" && tools/standing-fault.sh fault botcheck "stale writes" 2>/dev/null)"
status=$?
[[ $status -eq 0 && "$out" == "fault: caught by botcheck (stale writes)" ]]
check "a caught fault reads caught" $?
[[ "$(cat "$work/repo/a.txt")" == base && ! -e "$work/repo/new.txt" && -z "$(git -C "$work/repo" status --porcelain)" ]]
check "the tree is restored" $?

setup
echo mine >"$work/repo/new.txt"
(cd "$work/repo" && tools/standing-fault.sh fault botcheck "stale writes" >/dev/null 2>&1)
[[ "$(cat "$work/repo/new.txt" 2>/dev/null)" == mine && "$(cat "$work/repo/a.txt")" == base ]]
check "an untracked file the fault also adds is kept" $?

# The judges that draw. The repo's folder drawn/ holds what is "drawn": lit, silhouette, measures and scene, each a file with
# the word good. The approved files say good too, and the first form's say old, so that whoever reads those is found out.
setup_drawn() { # the files under drawn/ that the fault spoils
    setup
    (
        cd "$work/repo" || exit 1
        mkdir -p drawn measures thresholds baselines/sheets/weapons baselines/sheets/carbine baselines/scenes/silo
        for f in lit silhouette measures scene other; do echo good >"drawn/$f"; done
        cp drawn/lit baselines/sheets/weapons/weapons-lit.png
        cp drawn/silhouette baselines/sheets/weapons/weapons-silhouette.png
        cp drawn/scene baselines/scenes/silo/silo.png
        cp drawn/measures measures/weapons.tsv
        echo old | tee baselines/sheets/carbine/carbine-lit.png baselines/sheets/carbine/carbine-silhouette.png >measures/carbine.tsv
        echo '{"framesDifferAtMostPercent":0.01}' >thresholds/frames.json
        # Each drawing is told in $DRAWN. ODD="<n> <file>" spoils that file in the n:th drawing alone; STOPS=<n> stops the n:th;
        # EMPTY=<n> ends the n:th scene well, but without its picture.
        cat >tools/draw-sheet.sh <<'STUB'
#!/usr/bin/env bash
echo "sheet ${2:-carbine}" >>"$DRAWN"
n=$(wc -l <"$DRAWN")
[[ "${STOPS:-}" != "$n" ]] || { echo "the drawer exited with 1" >&2; exit 1; }
kind="${2:-carbine}"
mkdir -p "$1/phone"
cp drawn/lit "$1/$kind-lit.png"
cp drawn/silhouette "$1/$kind-silhouette.png"
cp drawn/measures "$1/$kind.tsv"
echo page >"$1/phone/A.png"
case "${ODD:-}" in "$n lit") echo odd >"$1/$kind-lit.png" ;; "$n measures") echo odd >"$1/$kind.tsv" ;; esac
STUB
        cat >tools/draw-locked.sh <<'STUB'
#!/usr/bin/env bash
echo "locked ${2:-}" >>"$DRAWN"
n=$(wc -l <"$DRAWN")
[[ "${STOPS:-}" != "$n" ]] || { echo "scene: the drawer exited with 1" >&2; exit 1; }
mkdir -p "$1/scene"
cp drawn/lit "$1/weapons-lit.png"
cp drawn/silhouette "$1/weapons-silhouette.png"
cp drawn/measures "$1/weapons.tsv"
cp drawn/scene "$1/scene/silo.png"
[[ "${ODD:-}" != "$n scene" ]] || echo odd >"$1/scene/silo.png"
[[ "${EMPTY:-}" != "$n" ]] || rm "$1/scene/silo.png"
STUB
        # Says what the real one says, but holds the files against each other byte for byte. BLIND=1: reg-cli gave no report.
        # SHORT=1: run 5 is not held against run 1.
        cat >tools/frames-judge.sh <<'STUB'
#!/usr/bin/env bash
bad=0
[[ -f "$3" ]] || { echo "red: the thresholds file $3 is missing"; echo "frames: red"; exit 1; }
compare() { # against, actual, expected
    local f state
    for f in $(cd "$2" && ls ./*.png); do
        f="${f#./}"
        if [[ -n "${BLIND:-}" ]]; then state="no report"
        elif [[ ! -f "$3/$f" ]]; then state="no counterpart"
        elif cmp -s "$2/$f" "$3/$f"; then state=ok
        else state=over; fi
        [[ "$state" == ok ]] || bad=1
        printf '%s\t%s\t%s\n' "${f%.png}" "$1" "$state"
    done
}
for n in 2 3 4 ${SHORT:-5}; do [[ "$n" == 1 ]] || compare "run $n against run 1" "$1/frames-$n" "$1/frames-1"; done
compare "run 1 against baseline" "$1/frames-1" "$2"
if [[ $bad == 0 ]]; then echo "frames: all within 0.01 %"; else echo "frames: some over 0.01 %"; fi
exit "$bad"
STUB
        chmod +x tools/*.sh
        git add drawn measures thresholds baselines tools
        git commit -q -m drawn
        git checkout -q -B fault
        for f in "$@"; do echo spoiled >"drawn/$f"; done
        git add drawn
        git commit -q -m fault
        git push -q -f origin fault
        git checkout -q main
        git fetch -q origin
    ) >/dev/null 2>&1
}
# judged <judge> <expected>: sets out (what is printed), err (the judge's own words) and status.
export DRAWN="$work/drawn.log"
judged() {
    : >"$DRAWN"
    out="$(cd "$work/repo" && tools/standing-fault.sh fault "$1" "$2" 2>"$work/err")"
    status=$?
    err="$(cat "$work/err")"
}
says() { # status, the line, and what the judge itself says
    [[ $status -eq "$1" && "$out" == "$2" ]] && { [[ $# -lt 3 ]] || grep -qxF -- "$3" <<<"$err"; }
}

setup_drawn lit silhouette
judged sheets "lit red, silhouette red"
says 0 "fault: caught by sheets (lit red, silhouette red)" "sheets: lit red, silhouette red, measures green"
check "sheets: a changed form is caught" $?
[[ "$(sort "$DRAWN" | uniq -c | xargs)" == "5 sheet weapons" ]]
check "sheets: the weapons are drawn, five times" $?
[[ "$(cat "$work/repo/drawn/lit")" == good && -z "$(git -C "$work/repo" status --porcelain)" ]]
check "sheets: the tree is restored" $?

setup_drawn lit
judged sheets "lit red, silhouette green"
says 0 "fault: caught by sheets (lit red, silhouette green)"
check "sheets: a changed surface is caught by the lit sheet alone" $?

setup_drawn measures
judged sheets "measures red"
says 0 "fault: caught by sheets (measures red)" "sheets: lit green, silhouette green, measures red"
check "sheets: a moved measure is caught" $?

setup_drawn other
judged sheets "lit green, silhouette green, measures green"
says 0 "fault: caught by sheets (lit green, silhouette green, measures green)"
check "sheets reads the weapons' files, and is green when they are as approved" $?
judged sheets "lit red, silhouette red"
says 1 "fault: MISSED by sheets (lit green, silhouette green, measures green)"
check "sheets: a fault that changes nothing seen is missed" $?
ODD="3 lit" judged sheets "lit green, silhouette green, measures green"
says 1 "fault: MISSED by sheets (lit red, silhouette green, measures green)"
check "sheets: one drawing of five that differs is not five times the same" $?
ODD="4 measures" judged sheets "lit green, silhouette green, measures green"
says 1 "fault: MISSED by sheets (lit green, silhouette green, measures red)"
check "sheets: one measuring of five that differs is not five times the same" $?

# Nothing to be held against is no red: each fault here would else read as caught.
for gone in baselines/sheets/weapons/weapons-lit.png baselines/sheets/weapons/weapons-silhouette.png measures/weapons.tsv; do
    setup_drawn lit silhouette measures
    (cd "$work/repo" && git rm -rq "$gone" && git commit -q -m gone)
    judged sheets "red"
    says 3 "fault: the judge did not run: $gone is missing"
    check "sheets: without $gone the judge did not run" $?
done

setup_drawn scene
judged scene red
says 0 "fault: caught by scene (red)" "scene: red"
check "scene: red is caught" $?
[[ "$(sort "$DRAWN" | uniq -c | xargs)" == "5 locked" ]]
check "scene: all that is locked is drawn, five times" $?
[[ "$(cat "$work/repo/drawn/scene")" == good && -z "$(git -C "$work/repo" status --porcelain)" ]]
check "scene: the tree is restored" $?

setup_drawn lit silhouette measures
judged scene red
says 1 "fault: MISSED by scene (green)" "scene: green"
check "scene: green is missed, though the sheets are red" $?
judged scene green
says 0 "fault: caught by scene (green)" "scene: green"
check "scene: the control is caught by being green" $?
setup_drawn scene
judged scene green
says 1 "fault: MISSED by scene (red)" "scene: red"
check "scene: red where green is expected is missed" $?
setup_drawn lit silhouette measures
ODD="5 scene" judged scene green
says 1 "fault: MISSED by scene (red)" "scene: red"
check "scene: one drawing of five that differs is red" $?

setup_drawn scene
STOPS=2 judged scene red
says 3 "fault: the judge did not run: drawing 2 of the scene failed" "scene: the drawer exited with 1"
check "scene: a failed drawing did not run, and says why" $?
EMPTY=3 judged scene red
says 3 "fault: the judge did not run: drawing 3 of the scene gave no picture"
check "scene: a drawing that ends well without its picture did not run" $?
SHORT=1 judged scene red
says 3 "fault: the judge did not run: the scene judge did not give five lines for silo"
check "scene: fewer than five comparisons did not run" $?
BLIND=1 judged scene red
says 3 "fault: the judge did not run: the scene was not compared (frames-judge.sh exit 1)"
check "scene: a comparison without a report did not run" $?
setup_drawn scene
(cd "$work/repo" && git rm -rq baselines/scenes && git commit -q -m gone)
judged scene red
says 3 "fault: the judge did not run: baselines/scenes/silo/silo.png is missing"
check "scene: without a baseline the judge did not run" $?
[[ ! -s "$DRAWN" ]]
check "scene: nothing is drawn when there is nothing to hold it against" $?
setup_drawn scene
(cd "$work/repo" && git rm -rq thresholds && git commit -q -m gone)
judged scene red
says 3 "fault: the judge did not run: the scene was not compared (frames-judge.sh exit 1)"
check "scene: without a tolerance the judge did not run" $?
# A folder that holds only another picture: the scene has no counterpart, which is no red of the fault's.
setup_drawn scene
(cd "$work/repo" && git mv baselines/scenes/silo/silo.png baselines/scenes/silo/other.png && git commit -q -m moved) >/dev/null
judged scene red
says 3 "fault: the judge did not run: baselines/scenes/silo/silo.png is missing"
check "scene: another picture in its place is no baseline" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

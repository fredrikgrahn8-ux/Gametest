#!/usr/bin/env bash
# Lays one planted fault on today's code and puts it to its judge: tools/standing-fault.sh <drill-branch> <judge>
# The fault is the drill branch's own change (git diff <merge-base> origin/<branch>), laid by a three-way apply.
# Judges: build    the strict build of ci.yml (the STRICT flags read from it), caught only by a compiler diagnostic;
#         botcheck tools/publish-cluster.sh into a temporary directory, then tools/bot-check.sh on it (small form),
#                  caught only by its verdict line "bot check: red: ..." from the bots or the floors.
# Run from a checkout with full history (the branch is read as origin/<branch>) and without uncommitted changes to
# tracked files. The tree is restored on every exit (only the files the fault touched; files that were there before
# as untracked are never removed).
# Prints one line: "<branch>: caught by <judge>" (exit 0), "<branch>: MISSED by <judge>" (exit 1),
# "<branch>: no longer applies to today's code" (exit 2), or "<branch>: the judge did not run: <why>" (exit 3,
# also for an unknown judge or a branch that does not exist). Anything but exit 0 is "not caught".
# Environment passed on unchanged: BOT_CHECK_GATEWAY and BOT_CHECK_REGISTRY, FORM is not used (small form always).
#   STANDING_FAULT_CLUSTER_HOOK  a command run as "$hook <published-dir>" before bot-check.sh (for botcheck): an
#                                isolated Compose copy of the cluster can be put in place there.
#   STANDING_FAULT_PUBLISHED     a directory to publish into instead of a temporary one (emptied first by the caller;
#                                kept afterwards).
set -uo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

if [[ $# -ne 2 ]]; then
    echo "usage: standing-fault.sh <drill-branch> <judge: build|botcheck>" >&2
    exit 3
fi
branch="$1"
judge="$2"

verdict_not_run() {
    echo "$branch: the judge did not run: $1"
    exit 3
}

case "$judge" in
    build | botcheck) ;;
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

if ! git diff "$base" "origin/$branch" | git apply -3 --whitespace=nowarn 2>"$tmp/apply.err" \
    || [[ -n "$(git ls-files -u)" ]] \
    || grep -rIl -E '^(<<<<<<<|>>>>>>>) ' -- "${touched[@]}" >/dev/null 2>&1; then
    echo "$branch: no longer applies to today's code"
    exit 2
fi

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
    if dotnet build --no-restore -c Release "${strict[@]}" >"$tmp/build.log" 2>&1; then
        echo "$branch: MISSED by build"
        exit 1
    fi
    if grep -E -q 'error (CS|CA|IDE)[0-9]+' "$tmp/build.log"; then
        echo "$branch: caught by build"
        exit 0
    fi
    tail -n 5 "$tmp/build.log" >&2
    verdict_not_run "the build failed without a compiler diagnostic"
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
# Red from the bots or the floors only: the cluster not starting or the bots ending badly is the judge not running.
if grep -E -q '^bot check: red: (the cluster did not start|the bots. run ended|cellserver-1 was not replaced|could not read|module-)' "$tmp/botcheck.log" \
    || ! grep -q '^bot check: red: ' "$tmp/botcheck.log"; then
    verdict_not_run "the bot check went red before its verdict (exit $check_status)"
fi
echo "$branch: caught by botcheck"
exit 0

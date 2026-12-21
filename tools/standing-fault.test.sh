#!/usr/bin/env bash
# Tests tools/standing-fault.sh (the botcheck judge) in a temporary git repo with stub publish and bot-check tools.
# Never runs the real ones. tools/standing-fault.test.sh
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

echo "ok $passed of $total"
[[ $passed -eq $total ]]

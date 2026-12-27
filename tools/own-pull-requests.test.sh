#!/usr/bin/env bash
# Tests whose pull requests tools/play.ps1 and tools/bots.ps1 take, with PowerShell 7 against a stub gh and a stub ssh. Never
# runs the real ones, and starts no client and no bots: they are scripts that end at once. PowerShell 7 is told to hand
# arguments to programs as Windows PowerShell 5.1 does, which drops the " inside them. That 5.1 itself reads the scripts is not
# seen here. tools/cluster.sh is tested in tools/cluster.test.sh.
# tools/own-pull-requests.test.sh
set -uo pipefail

if ! command -v pwsh >/dev/null 2>&1; then
    echo "skipped: no pwsh"
    exit 0
fi

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

repo=fredrikgrahn8-ux/Gametest
sha=abc1234deadbeef
cache="$work/local/Gametest"
mkdir -p "$work/bin"

# Stub gh: what GitHub says of a pull request is in "pull", and the script's own filter is put to it; as in the real one, null
# is an empty line, and an error's words come on standard output. Each call is noted. A download gives both programs.
from() { # head.repo, as JSON
    printf '{"head":{"sha":"%s","ref":"%s","label":"fredrikgrahn8-ux:main","repo":%s},"base":{"repo":{"full_name":"%s"}}}\n' \
        "$sha" "$repo" "$1" "$repo" >"$work/pull"
}
cat >"$work/bin/gh" <<STUB
#!/usr/bin/env bash
echo "\$1 \$2" >>"$work/gh.log"
if [[ "\$1" == "api" ]]; then
    if [[ ! -e "$work/pull" ]]; then printf '{"message":"Not Found","status":"404"}'; exit 1; fi
    [[ "\$3" == --jq ]] || exit 1
    jq -r "(\$4) | if . == null then \"\" else . end" "$work/pull"
fi
if [[ "\$1 \$2" == "run list" ]]; then echo 77; fi
if [[ "\$1 \$2" == "run download" ]]; then cp "$work/program" "\${*: -1}/Gametest.exe"; cp "$work/program" "\${*: -1}/Gametest.Bot.exe"; fi
exit 0
STUB
cat >"$work/bin/ssh-stub" <<STUB
#!/usr/bin/env bash
echo "\${*: -1}" >>"$work/sent.log"
echo ready
sleep 2
STUB
printf '#!/usr/bin/env bash\necho started >>"%s"\n' "$work/started.log" >"$work/program"
chmod +x "$work/bin/gh" "$work/bin/ssh-stub" "$work/program"
export PATH="$work/bin:$PATH" LOCALAPPDATA="$work/local" GAMETEST_SSH="$work/bin/ssh-stub"
unset GAMETEST_SERVER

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

run() { # script and its arguments, as one PowerShell line: sets rc, and out and err
    rm -f "$work/gh.log" "$work/sent.log" "$work/started.log"
    timeout 60 pwsh -NoProfile -NonInteractive -Command \
        "\$PSNativeCommandArgumentPassing = 'Legacy'; & '$here/${1%% *}' ${1#* }; exit \$LASTEXITCODE" >"$work/out" 2>"$work/err" </dev/null
    rc=$?
}
there() { # the build is in the cache already
    mkdir -p "$cache/$sha" "$cache/bot-$sha"
    cp "$work/program" "$cache/$sha/Gametest.exe"
    cp "$work/program" "$cache/bot-$sha/Gametest.Bot.exe"
}
refuses() { # name, words: exit 1 with just these words; GitHub was asked once, and nothing was fetched, sent or started
    [[ $rc -eq 1 && "$(cat "$work/err")" == "$2" && ! -s "$work/out" && "$(cat "$work/gh.log")" == $'auth status\napi repos/'"$repo/pulls/5" \
        && ! -e "$work/sent.log" && ! -e "$work/started.log" ]]
    check "$1" $?
}

theirs="Pull request #5 is not from $repo itself: its build is not fetched and not run."
unknown="Pull request #5 was not found in $repo, or it cannot be read with this login."

# Anybody can open a pull request from a copy, with a run of CI of their own that succeeds. Its build is not started when it is
# in the cache already, and not fetched when it is not.
for line in "play.ps1 5" "bots.ps1 5 2"; do
    for other in '{"full_name":"somebody/Gametest"}' "{\"full_name\":\"${repo}2\"}" '{"full_name":null}' '{}' null; do
        from "$other"
        there
        run "$line"
        refuses "$line refuses, with the build there: a pull request whose repository is $other" "$theirs"
        rm -rf "$cache"
        run "$line"
        refuses "$line refuses, with no build there: a pull request whose repository is $other" "$theirs"
        [[ ! -e "$cache" ]]
        check "and leaves nothing in the cache" $?
    done

    there
    rm "$work/pull"
    run "$line"
    refuses "$line: GitHub answers with an error" "$unknown"
    : >"$work/pull"
    run "$line"
    refuses "$line: GitHub answers nothing" "$unknown"
    echo '{}' >"$work/pull"
    run "$line"
    refuses "$line: GitHub answers without a commit and a repository" "$unknown"

    from "{\"full_name\":\"$repo\"}"
    run "$line"
    [[ $rc -eq 0 && ! -s "$work/err" && ! -e "$work/sent.log" ]] && ! grep -q "^run " "$work/gh.log" && grep -q "#5, commit abc1234$" "$work/out" \
        && sleep 0.5 && grep -qx started "$work/started.log"
    check "$line starts our own, from the cache" $?
    rm -rf "$cache"
    run "$line"
    [[ $rc -eq 0 && ! -s "$work/err" ]] && grep -qx "run download" "$work/gh.log" && sleep 0.5 && grep -qx started "$work/started.log"
    check "$line fetches our own and starts it" $?
done

# With a server, the development machine is not asked for a cluster either.
export GAMETEST_SERVER=play@test.invalid
there
from '{"full_name":"somebody/Gametest"}'
for line in "play.ps1 5" "play.ps1 5 -Full" "play.ps1 5 -Preset silo-kill" "play.ps1 5 -World fjord -New"; do
    run "$line"
    refuses "$line refuses somebody else's, with a server" "$theirs"
done
from "{\"full_name\":\"$repo\"}"
run "play.ps1 5"
[[ $rc -eq 0 && "$(cat "$work/sent.log")" == "cluster 5" ]] && grep -qx started "$work/started.log"
check "play.ps1 5 starts our own, with a server" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

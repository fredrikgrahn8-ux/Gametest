#!/usr/bin/env bash
# Tests tools/owner-notes.sh with made-up comments and a made-up proposals file. Needs bash, coreutils and jq.
# tools/owner-notes.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
notes="$here/owner-notes.sh"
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

cat >"$work/comments.json" <<'EOF'
[
  {"user": {"login": "owner"}, "html_url": "https://example/pull/1#c1",
   "body": "Played.\r\n1. holds: dusk falls. Note: the sun does not meet the horizon.\r\n2. holds: night is dark."},
  {"user": {"login": "owner"}, "html_url": "https://example/pull/2#c2", "body": "Played.\n1. holds: fine."},
  {"user": {"login": "bot"}, "html_url": "https://example/pull/3#c3", "body": "Note: a bot's line is not the owner's."},
  {"user": {"login": "owner"}, "html_url": "https://example/pull/4#c4", "body": "  Note:\tindented, with a tab\nNote: a second one"},
  {"user": {"login": "owner"}, "html_url": "https://example/pull/5#c5", "body": null}
]
EOF

run() { # proposals file; sets out, err, status
    OWNER_NOTES_JSON="$work/comments.json" OWNER_NOTES_OWNER=owner "$notes" "$1" >"$work/out" 2>"$work/err"
    status=$?
}

printf '# Proposals\n' >"$work/none.md"
run "$work/none.md"
check "missing notes exit 1" $((status == 1 ? 0 : 1))
check "three owner notes are listed" $(( $(wc -l <"$work/out") == 3 ? 0 : 1 ))
check "the note line is given whole, without a carriage return" $(grep -qxF $'https://example/pull/1#c1\t1. holds: dusk falls. Note: the sun does not meet the horizon.' "$work/out"; echo $?)
check "a bot's note is not listed" $(grep -q 'pull/3' "$work/out"; [[ $? -ne 0 ]]; echo $?)
check "a comment without a note is not listed" $(grep -q 'pull/2' "$work/out"; [[ $? -ne 0 ]]; echo $?)
check "leading space goes and a tab becomes a space" $(grep -qxF $'https://example/pull/4#c4\tNote: indented, with a tab' "$work/out"; echo $?)
check "the count is said on stderr" $(grep -qF 'owner notes: 3 not carried' "$work/err"; echo $?)

printf 'From [the reply](https://example/pull/1#c1) and https://example/pull/4#c4.\n' >"$work/some.md"
run "$work/some.md"
check "a note whose comment is named in the file is carried" $(( $(wc -l <"$work/out") == 0 && status == 0 ? 0 : 1 ))
check "all carried says so" $(grep -qF 'every note is carried' "$work/err"; echo $?)

run "$work/absent.md"
check "a missing proposals file carries nothing" $((status == 1 ? 0 : 1))

printf 'not json' >"$work/comments.json"
run "$work/some.md"
check "unreadable comments do not pass as carried" $((status != 0 ? 0 : 1))

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

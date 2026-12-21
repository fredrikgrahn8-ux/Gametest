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

# The gh mode, with a stub gh on PATH that answers by endpoint: page 1 holds data, every later page is empty.
stub="$work/stub"
mkdir -p "$stub/data"
cat >"$stub/gh" <<'STUB'
#!/usr/bin/env bash
# gh api <endpoint>; the endpoint's data file is chosen by its path, and page 2 is empty unless inline2.json exists.
ep="$2"
if [[ "$ep" == *pulls/comments*page=2 && -e "$STUB_DIR/data/inline2.json" ]]; then
    cat "$STUB_DIR/data/inline2.json"
    exit 0
fi
[[ "$ep" == *"page=1" ]] || { echo '[]'; exit 0; }
case "$ep" in
    *issues/comments*) f=issues ;;
    *pulls/comments*) f=inline ;;
    *pulls/7/reviews*) f=reviews ;;
    *pulls\?state=all*) f=pulls ;;
    *) exit 1 ;;
esac
[[ -e "$STUB_DIR/fail-$f" ]] && exit 1
cat "$STUB_DIR/data/$f.json"
STUB
chmod +x "$stub/gh"
echo '[]' >"$stub/data/issues.json"
echo '[{"number": 7}]' >"$stub/data/pulls.json"
echo '[{"user": {"login": "owner"}, "html_url": "https://example/pull/7#review1", "body": "Note: from a review"},
      {"user": {"login": "owner"}, "html_url": "https://example/pull/7#review2", "body": ""}]' >"$stub/data/reviews.json"
echo '[{"user": {"login": "owner"}, "html_url": "https://example/pull/7#inline1", "body": "Note: from an inline comment"}]' >"$stub/data/inline.json"

run_gh() {
    STUB_DIR="$stub" PATH="$stub:$PATH" OWNER_NOTES_OWNER=owner "$notes" "$work/none.md" >"$work/out" 2>"$work/err"
    status=$?
}
run_gh
check "a note in a review body is listed with the review's address" $(grep -qF "$(printf 'https://example/pull/7#review1\tNote: from a review')" "$work/out"; echo $?)
check "a note in an inline review comment is listed" $(grep -qF "$(printf 'https://example/pull/7#inline1\tNote: from an inline comment')" "$work/out"; echo $?)
check "a review with no text is not listed" $(grep -q 'review2' "$work/out"; [[ $? -ne 0 ]]; echo $?)
echo '[{"user": {"login": "owner"}, "html_url": "https://example/pull/7#inline2", "body": "Note: from page two"}]' >"$stub/data/inline2.json"
run_gh
check "a note on the second page is listed" $(grep -qF "$(printf 'https://example/pull/7#inline2\tNote: from page two')" "$work/out"; echo $?)
rm "$stub/data/inline2.json"
for f in issues inline pulls reviews; do
    touch "$stub/fail-$f"
    run_gh
    check "a failing $f endpoint gives exit 2" $((status == 2 ? 0 : 1))
    rm "$stub/fail-$f"
done

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

#!/usr/bin/env bash
# Lists the owner's notes from the reply comments that are not yet in docs/next-roadmap-proposals.md.
# tools/owner-notes.sh [proposals-file]
#
# A note is a line of one of the owner's comments that holds "Note:". The comments are read from the issue and pull
# request comments, the inline review comments, and the bodies of the pull request reviews.
# A note counts as carried when its comment's address (html_url) appears in the proposals file. The status pull
# request after each play session runs this and carries every note it lists (CLAUDE.md).
#
# Prints one line per missing note: the comment's address, a tab, and the note's line. Exits 0 when nothing is
# missing, 1 when something is, 2 when the comments cannot be read.
#
# For tests: OWNER_NOTES_JSON names a file with the comments as a JSON array (fields user.login, html_url, body) in
# place of GitHub, and OWNER_NOTES_OWNER names the owner in place of the repository's owner.
set -uo pipefail

repo='fredrikgrahn8-ux/Gametest'
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
proposals="${1:-$here/../docs/next-roadmap-proposals.md}"

if ! command -v jq >/dev/null 2>&1; then
    echo "jq is not installed" >&2
    exit 2
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

if [[ -n "${OWNER_NOTES_JSON:-}" ]]; then
    cp -- "$OWNER_NOTES_JSON" "$work/comments.json" || exit 2
else
    if ! command -v gh >/dev/null 2>&1; then
        echo "the GitHub command line tool (gh) is not installed" >&2
        exit 2
    fi
    # Page by page: --paginate can stop after the first page without saying so.
    echo '[]' >"$work/comments.json"
    fail() {
        echo "the comments of $repo could not be read" >&2
        exit 2
    }
    # page_all <endpoint> <out-file>: appends every page of the endpoint to the JSON array in out-file.
    page_all() {
        local endpoint="$1" out="$2" sep='?' page=1
        [[ "$endpoint" == *\?* ]] && sep='&'
        while true; do
            gh api "${endpoint}${sep}per_page=100&page=$page" >"$work/page.json" 2>/dev/null || fail
            [[ "$(jq 'length' "$work/page.json")" -eq 0 ]] && break
            jq -s '.[0] + .[1]' "$out" "$work/page.json" >"$work/all.json" || fail
            mv "$work/all.json" "$out"
            page=$((page + 1))
        done
    }
    page_all "repos/$repo/issues/comments" "$work/comments.json"
    page_all "repos/$repo/pulls/comments" "$work/comments.json"
    echo '[]' >"$work/pulls.json"
    page_all "repos/$repo/pulls?state=all" "$work/pulls.json"
    for number in $(jq -r '.[].number' "$work/pulls.json"); do
        page_all "repos/$repo/pulls/$number/reviews" "$work/comments.json"
    done
fi

owner="${OWNER_NOTES_OWNER:-${repo%%/*}}"
carried=''
[[ -f "$proposals" ]] && carried="$(cat -- "$proposals")"

if ! jq -r --arg owner "$owner" '
    .[] | select(.user.login == $owner) | .html_url as $url
    | (.body // "") | gsub("\r"; "") | split("\n")[] | select(test("Note:"))
    | [$url, (gsub("\t"; " ") | sub("^\\s+"; ""))] | @tsv' "$work/comments.json" >"$work/notes.tsv" 2>/dev/null; then
    echo "the comments are not readable JSON" >&2
    exit 2
fi

missing=0
while IFS=$'\t' read -r url line; do
    [[ -z "$url" ]] && continue
    if [[ "$carried" != *"$url"* ]]; then
        printf '%s\t%s\n' "$url" "$line"
        missing=$((missing + 1))
    fi
done <"$work/notes.tsv"

if [[ "$missing" -eq 0 ]]; then
    echo "owner notes: every note is carried" >&2
    exit 0
fi
echo "owner notes: $missing not carried into $(basename -- "$proposals")" >&2
exit 1

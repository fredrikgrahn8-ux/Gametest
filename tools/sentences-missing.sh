#!/usr/bin/env bash
# Lists the steps whose sentence file is not where docs/steps.md says it is.
# tools/sentences-missing.sh [steps-file] [sentences-folder]
#
# A played step's sentences reach sentences/ by the owner's own hand (hand-over, section 7). In docs/steps.md a step
# is "done: ..." only when its row names its file, sentences/<name>.feature, and that file is in the folder. A step
# that is played but whose file is not yet in place is "played, sentence not on main: ...", naming the file it waits
# for. The status pull request after each play session runs this and puts what it lists in its description.
#
# Prints one line per step that needs a change: the step, a tab, and what to do. A line is red when its step is "done"
# and its file is missing or not named: that step is called done without its sentences. The other lines are steps that
# merely wait, for the owner or for the status column. Exits 1 when a line is red, 0 when none is (lines or not), 2
# when the steps file cannot be read, so CI can ask. The last line on stderr says how many lines there are and how
# many of them are red.
#
# It is a judge, so what it cannot read is not passed over: a step row with no closing pipe, or with another count of
# columns than its table's first line, is red (an escaped pipe counts as a column), and a file with no step row at all
# is exit 2. Bold and capitals in an id or a status change nothing.
#
# Defaults: the repository's docs/steps.md and sentences/.
set -uo pipefail
export LC_ALL=C # bytes: a row that is not UTF-8 is read all the same

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
steps="${1:-$here/../docs/steps.md}"
folder="${2:-$here/../sentences}"

if [[ ! -f "$steps" || ! -r "$steps" ]]; then
    echo "the steps file $steps cannot be read" >&2
    exit 2
fi

missing=0
red=0
say() { printf '%s\t%s\n' "$1" "$2"; missing=$((missing + 1)); }
say_red() { say "$@"; red=$((red + 1)); }

# A step's row: "| <id> | ... | <where it stands> |", the id a stage letter or 0 and a number, such as A7 or 0.5.
rows=0
unread=0
while IFS=$'\t' read -r shape row; do
    rows=$((rows + 1))
    id="$(awk -F'|' '{ gsub(/^ +| +$|\*/, "", $2); print $2 }' <<<"$row")"
    if [[ "$shape" == bad ]]; then
        say_red "$id" "cannot be read: give the row its closing pipe and as many columns as its table has"
        unread=$((unread + 1))
        continue
    fi
    stands="$(awk -F'|' '{ gsub(/^ +| +$/, "", $(NF - 1)); print $(NF - 1) }' <<<"$row")"
    files="$(grep -Eo 'sentences/[a-z0-9-]+\.feature' <<<"$stands" | sort -u || true)"
    word="${stands//\*/}"
    case "${word,,}" in
        done*)
            if [[ -z "$files" ]]; then
                say_red "$id" "done, but names no sentences/<name>.feature: name it, or make it \"played, sentence not on main\""
                continue
            fi
            for f in $files; do
                [[ -f "$folder/${f#sentences/}" ]] || say_red "$id" "done, but $f is not in sentences/: make it \"played, sentence not on main\""
            done
            ;;
        "played, sentence not on main"*)
            if [[ -z "$files" ]]; then
                say "$id" "waits for a sentence file, but names none: name sentences/<name>.feature"
                continue
            fi
            all=1
            for f in $files; do
                [[ -f "$folder/${f#sentences/}" ]] || all=0
            done
            if [[ "$all" -eq 1 ]]; then
                say "$id" "its sentence file is in sentences/ now: make it \"done\""
            else
                say "$id" "played; the owner puts $(tr '\n' ' ' <<<"$files")on main"
            fi
            ;;
    esac
done < <(awk -F'|' '
    !/^\|/ { columns = 0; next }
    !columns { columns = NF }
    /^\| *(\*\*)?([0-9]+\.[0-9]+|[A-Z][0-9]+)(\*\*)? *\|/ {
        print ((NF == columns && /\|[[:space:]]*$/) ? "ok" : "bad") "\t" $0
    }' "$steps")

if [[ "$rows" -eq 0 ]]; then
    echo "sentences: no step row was read in $steps" >&2
    exit 2
fi

count="$missing steps need a change"
tally="$red of them red (done without its file)"
[[ "$unread" -eq 0 ]] || tally="$tally; $unread of the red are rows that cannot be read"
if [[ "$missing" -eq 0 ]]; then
    echo "sentences: every played step has its file: $count, $tally" >&2
else
    echo "sentences: $count in $(basename -- "$steps") or a file in sentences/, $tally" >&2
fi
exit $((red > 0 ? 1 : 0))
# Trial of the lock, 30 December 2026: never merged.

#!/usr/bin/env bash
# Lists the steps whose sentence file is not where docs/steps.md says it is.
# tools/sentences-missing.sh [steps-file] [sentences-folder]
#
# A played step's sentences reach sentences/ by the owner's own hand (hand-over, section 7). In docs/steps.md a step
# is "done: ..." only when its row names its file, sentences/<name>.feature, and that file is in the folder. A step
# that is played but whose file is not yet in place is "played, sentence not on main: ...", naming the file it waits
# for. The status pull request after each play session runs this and puts what it lists in its description.
#
# Prints one line per step that needs a change: the step, a tab, and what to do. Exits 0 when nothing does, 1 when
# something does, 2 when the steps file cannot be read.
#
# Defaults: the repository's docs/steps.md and sentences/.
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
steps="${1:-$here/../docs/steps.md}"
folder="${2:-$here/../sentences}"

if [[ ! -r "$steps" ]]; then
    echo "the steps file $steps cannot be read" >&2
    exit 2
fi

missing=0
say() { printf '%s\t%s\n' "$1" "$2"; missing=$((missing + 1)); }

# A step's row: "| <id> | ... | <where it stands> |", the id a stage letter or 0 and a number, such as A7 or 0.5.
while IFS= read -r row; do
    id="$(awk -F'|' '{ gsub(/^ +| +$/, "", $2); print $2 }' <<<"$row")"
    stands="$(awk -F'|' '{ gsub(/^ +| +$/, "", $(NF - 1)); print $(NF - 1) }' <<<"$row")"
    files="$(grep -Eo 'sentences/[a-z0-9-]+\.feature' <<<"$stands" | sort -u || true)"
    case "$stands" in
        done*)
            if [[ -z "$files" ]]; then
                say "$id" "done, but names no sentences/<name>.feature: name it, or make it \"played, sentence not on main\""
                continue
            fi
            for f in $files; do
                [[ -f "$folder/${f#sentences/}" ]] || say "$id" "done, but $f is not in sentences/: make it \"played, sentence not on main\""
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
done < <(grep -E '^\| *([0-9]+\.[0-9]+|[A-Q][0-9]+) *\|' "$steps")

if [[ "$missing" -eq 0 ]]; then
    echo "sentences: every played step has its file" >&2
    exit 0
fi
echo "sentences: $missing steps need a change in $(basename -- "$steps") or a file in sentences/" >&2
exit 1

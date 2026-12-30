#!/usr/bin/env bash
# Prints one line per file of a Stryker JSON report: tools/mutation-summary.sh <mutation-report.json>
#   <colour> <repo-relative path> <caught> of <counted> (<percent> %)
# Caught is Killed + Timeout; counted is caught + Survived + NoCoverage (other statuses are not counted).
# Colour: green at 80 % and over, yellow at 60 % and over, otherwise red (the thresholds of stryker-config.json).
# A file with nothing counted reads "green <path> 0 of 0 (no mutants)". The last line is
# "files: <g> green, <y> yellow, <r> red". Paths are made relative to the repository root.
# Exit 0 when no file is red, 1 when any is, 2 for a usage error, 3 when the report is missing, unreadable or has no
# files (it then prints "no files in the report"; the hand-over reads a week with no report as all red).
set -uo pipefail

if [[ $# -ne 1 ]]; then
    echo "usage: tools/mutation-summary.sh <mutation-report.json>" >&2
    exit 2
fi
report="$1"
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [[ ! -r "$report" ]] || ! jq -e '.files | type == "object"' "$report" >/dev/null 2>&1; then
    echo "mutation summary: the report is missing or unreadable: $report"
    exit 3
fi

if [[ "$(jq '.files | length' "$report")" -eq 0 ]]; then
    echo "no files in the report"
    exit 3
fi

lines="$(jq -r --arg root "$root/" '
    [.files | to_entries[] | . + {path: (.key | gsub("\\\\"; "/") | if startswith($root) then .[($root | length):] else . end)}] |
    sort_by(.path)[] | .path as $path |
    (.value.mutants // []) as $m |
    ([$m[] | select(.status == "Killed" or .status == "Timeout")] | length) as $caught |
    ([$m[] | select(.status == "Survived" or .status == "NoCoverage")] | length) as $missed |
    ($caught + $missed) as $counted |
    if $counted == 0 then "green\t\($path)\t0 of 0 (no mutants)"
    else
        (($caught * 1000 / $counted | floor) / 10) as $pct |
        (if $caught * 100 >= 80 * $counted then "green"
         elif $caught * 100 >= 60 * $counted then "yellow"
         else "red" end) as $colour |
        "\($colour)\t\($path)\t\($caught) of \($counted) (\($pct) %)"
    end' "$report")" || { echo "mutation summary: the report is missing or unreadable: $report"; exit 3; }

green=0 yellow=0 red=0
while IFS=$'\t' read -r colour path rest; do
    [[ -z "$colour" ]] && continue
    echo "$colour $path $rest"
    case "$colour" in
        green) green=$((green + 1)) ;;
        yellow) yellow=$((yellow + 1)) ;;
        red) red=$((red + 1)) ;;
    esac
done <<<"$lines"
echo "files: $green green, $yellow yellow, $red red"
[[ $red -eq 0 ]]


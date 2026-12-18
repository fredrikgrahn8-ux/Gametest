#!/usr/bin/env bash
# Makes the blind pairs of a trial round: tools/trial-pairs.sh <pages-dir> <round-dir>
# Takes <pages-dir>/candidate-<style>.png and, for every unordered pair, writes ask-NN/A.png and ask-NN/B.png twice
# (the second time swapped), numbered in an order shuffled from TRIAL_SEED (default 1). The key <round-dir>/key.tsv
# (ask, A, B) is written beside the ask folders, never inside one, so the judge is only given the ask folders.
set -euo pipefail

fail() { echo "trial-pairs: $*" >&2; exit 1; }

[[ $# -eq 2 ]] || fail "usage: tools/trial-pairs.sh <pages-dir> <round-dir>"
pages="$1"
round="$2"
seed="${TRIAL_SEED:-1}"

[[ -d "$pages" ]] || fail "pages dir '$pages' does not exist"
[[ ! -e "$round" ]] || fail "round dir '$round' already exists; a round is made once"

names=()
while IFS= read -r f; do
    b="$(basename "$f")"
    b="${b#candidate-}"
    names+=("${b%.png}")
done < <(find "$pages" -maxdepth 1 -type f -name 'candidate-*.png' | LC_ALL=C sort)
[[ ${#names[@]} -ge 2 ]] || fail "need at least two candidate-<style>.png in '$pages', found ${#names[@]}"

# Every ask as "hash<TAB>a<TAB>b", sorted by a hash of the seed and the ask, so the order does not depend on bash.
list="$(
    for ((i = 0; i < ${#names[@]}; i++)); do
        for ((j = i + 1; j < ${#names[@]}; j++)); do
            x="${names[i]}"
            y="${names[j]}"
            for order in "$x $y" "$y $x"; do
                set -- $order
                h="$(printf '%s' "$seed:$1:$2" | sha256sum | cut -d' ' -f1)"
                printf '%s\t%s\t%s\n' "$h" "$1" "$2"
            done
        done
    done | LC_ALL=C sort
)"

count="$(printf '%s\n' "$list" | wc -l)"
width=2
[[ $count -gt 99 ]] && width=3

mkdir -p "$round"
printf 'ask\tA\tB\n' >"$round/key.tsv"
n=0
while IFS=$'\t' read -r _ a b; do
    n=$((n + 1))
    id="$(printf "%0${width}d" "$n")"
    mkdir "$round/ask-$id"
    cp "$pages/candidate-$a.png" "$round/ask-$id/A.png"
    cp "$pages/candidate-$b.png" "$round/ask-$id/B.png"
    printf '%s\t%s\t%s\n' "$id" "$a" "$b" >>"$round/key.tsv"
done <<<"$list"

echo "trial-pairs: $((count / 2)) pairs, $count asks in $round"

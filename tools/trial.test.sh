#!/usr/bin/env bash
# Tests tools/trial-pairs.sh and tools/trial-tally.sh with fake candidate pictures. Needs only bash and coreutils.
# tools/trial.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
pairs="$here/trial-pairs.sh"
tally="$here/trial-tally.sh"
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

pages="$work/pages"
mkdir -p "$pages"
for s in c1 c2 c3; do printf 'picture %s' "$s" >"$pages/candidate-$s.png"; done

TRIAL_SEED=1 "$pairs" "$pages" "$work/r1" >"$work/out" 2>&1
check "pairs exits 0" $?
asks=$(find "$work/r1" -maxdepth 1 -type d -name 'ask-*' | wc -l)
check "3 candidates give 6 asks" $((asks == 6 ? 0 : 1))
check "key has a header and 6 asks" $([[ "$(wc -l <"$work/r1/key.tsv")" -eq 7 && "$(head -1 "$work/r1/key.tsv")" == $'ask\tA\tB' ]] && echo 0 || echo 1)
names_ok=0
while IFS= read -r d; do [[ "$(basename "$d")" =~ ^ask-[0-9]{2}$ ]] || names_ok=1; done < <(find "$work/r1" -maxdepth 1 -type d -name 'ask-*')
check "ask folders are named ask-NN only" $names_ok
check "key is beside the ask folders, not inside" $([[ -f "$work/r1/key.tsv" && -z "$(find "$work/r1"/ask-* -type f ! -name A.png ! -name B.png)" ]] && echo 0 || echo 1)
check "each ask folder holds exactly A.png and B.png" $([[ -z "$(find "$work/r1"/ask-* -type f | grep -vE '/(A|B)\.png$')" ]] && echo 0 || echo 1)
check "pictures are copies, not symlinks" $([[ -z "$(find "$work/r1" -type l)" ]] && echo 0 || echo 1)

# every pair is asked in both orders, and the pictures match the key
both=0
for p in "c1 c2" "c1 c3" "c2 c3"; do
    set -- $p
    n1=$(awk -F'\t' -v x="$1" -v y="$2" 'NR>1 && $2==x && $3==y' "$work/r1/key.tsv" | wc -l)
    n2=$(awk -F'\t' -v x="$1" -v y="$2" 'NR>1 && $2==y && $3==x' "$work/r1/key.tsv" | wc -l)
    [[ $n1 -eq 1 && $n2 -eq 1 ]] || both=1
done
check "each pair is asked in both orders" $both
match=0
while IFS=$'\t' read -r ask a b; do
    [[ "$ask" == ask ]] && continue
    [[ "$(cat "$work/r1/ask-$ask/A.png")" == "picture $a" && "$(cat "$work/r1/ask-$ask/B.png")" == "picture $b" ]] || match=1
done <"$work/r1/key.tsv"
check "A.png and B.png hold the pictures the key names" $match

TRIAL_SEED=1 "$pairs" "$pages" "$work/r1b" >/dev/null 2>&1
check "same seed gives the same numbering" $(cmp -s "$work/r1/key.tsv" "$work/r1b/key.tsv" && echo 0 || echo 1)
differs=1
for seed in 2 3 4 5 6; do
    TRIAL_SEED=$seed "$pairs" "$pages" "$work/rs" >/dev/null 2>&1
    cmp -s "$work/r1/key.tsv" "$work/rs/key.tsv" || differs=0
    rm -rf "$work/rs"
done
check "another seed gives another numbering" $differs
"$pairs" "$pages" "$work/rd" >/dev/null 2>&1
check "default seed is 1" $(cmp -s "$work/r1/key.tsv" "$work/rd/key.tsv" && echo 0 || echo 1)
"$pairs" "$pages" "$work/r1" >"$work/out" 2>&1
check "an existing round dir is refused" $([[ $? -ne 0 ]] && echo 0 || echo 1)
"$pairs" "$work/nonexistent" "$work/rx" >"$work/out" 2>&1
check "a missing pages dir fails" $([[ $? -ne 0 ]] && echo 0 || echo 1)

# answers: make the round's answers from the key, with c1 > c2 > c3 as the rule
mk() { # dir, then optional override "ask:winnerSide:line"
    local dir="$1" ask a b w l
    {
        printf 'ask\twinner\tline\tevidence\n'
        while IFS=$'\t' read -r ask a b; do
            [[ "$ask" == ask ]] && continue
            if [[ "$a" < "$b" ]]; then w=A; else w=B; fi
            l=3
            printf '%s\t%s\t%s\tthe loser shows it\n' "$ask" "$w" "$l"
        done <"$dir/key.tsv"
    } >"$dir/answers.tsv"
}
mk "$work/r1"
"$tally" "$work/r1" >"$work/out" 2>&1
check "tally exits 0 on consistent answers" $?
check "consistent pairs are stable" $([[ "$(awk -F'\t' 'NR>1 && $5=="stable"' "$work/r1/tally.tsv" | wc -l)" -eq 3 ]] && echo 0 || echo 1)
check "stable row names winner, loser and line" $([[ "$(grep -P '^c1-c2\t' "$work/r1/tally.tsv")" == $'c1-c2\tc1\tc2\t3\tstable' ]] && echo 0 || echo 1)
check "wins printout is most first" $([[ "$(cat "$work/out")" == $'c1\t2\nc2\t1\nc3\t0' ]] && echo 0 || echo 1)

# a flipped pair: the same side wins in both asks (so the candidate differs), lines differ
flip() { # dir, pair x y: both asks answered A
    awk -F'\t' -v OFS='\t' -v x="$2" -v y="$3" 'NR==FNR { if (($2==x && $3==y) || ($2==y && $3==x)) hit[$1]=1; next } FNR>1 && ($1 in hit) { $2="A"; $3=(++n==1 ? 1 : 7) } { print }' "$1/key.tsv" "$1/answers.tsv" >"$1/answers.new"
    mv "$1/answers.new" "$1/answers.tsv"
}
flip "$work/r1" c1 c2
"$tally" "$work/r1" >"$work/out" 2>&1
check "a flipped pair is turned" $([[ "$(grep -P '^c1-c2\t' "$work/r1/tally.tsv" | cut -f2,5)" == $'-\tturned' ]] && echo 0 || echo 1)
check "a turned pair keeps both lines" $([[ "$(grep -P '^c1-c2\t' "$work/r1/tally.tsv" | cut -f4)" == "1/7" ]] && echo 0 || echo 1)
check "a turned pair gives no win" $([[ "$(cat "$work/out")" == $'c1\t1\nc2\t1\nc3\t0' ]] && echo 0 || echo 1)

# both none
mk "$work/r1"
awk -F'\t' -v OFS='\t' 'NR==FNR { if (($2=="c2" && $3=="c3") || ($2=="c3" && $3=="c2")) hit[$1]=1; next } FNR>1 && ($1 in hit) { $3="none" } { print }' "$work/r1/key.tsv" "$work/r1/answers.tsv" >"$work/a.new"
mv "$work/a.new" "$work/r1/answers.tsv"
"$tally" "$work/r1" >"$work/out" 2>&1
check "both lines none is no visible ground" $([[ "$(grep -P '^c2-c3\t' "$work/r1/tally.tsv" | cut -f4,5)" == $'none\tno visible ground' ]] && echo 0 || echo 1)

# bad answers
bad() { # name, expected text, sed script on answers
    mk "$work/r1"
    sed -i "$3" "$work/r1/answers.tsv"
    "$tally" "$work/r1" >"$work/out" 2>&1
    local st=$?
    check "$1" $([[ $st -ne 0 ]] && grep -q "$2" "$work/out" && echo 0 || echo 1)
}
first=$(awk -F'\t' 'NR==2 {print $1}' "$work/r1/key.tsv")
bad "a missing ask fails naming the ask" "ask $first" "/^$first\t/d"
bad "a winner of C fails naming the ask" "ask $first" "s/^$first\t[AB]/$first\tC/"
bad "a line of 9 fails naming the ask" "ask $first" "s/^\($first\t[AB]\t\)[^\t]*/\19/"
bad "a CRLF file fails in words" "CRLF" 's/$/\r/'
bad "an unknown ask fails" "ask 99" '$a99\tA\t1\tx'
bad "a repeated ask fails naming the ask" "ask $first" "\$a$first\tA\t1\tx"
mk "$work/r1"
rm "$work/r1/answers.tsv"
"$tally" "$work/r1" >"$work/out" 2>&1
check "a missing answers file fails" $([[ $? -ne 0 ]] && echo 0 || echo 1)
mk "$work/r1"
printf '%s' "$(cat "$work/r1/answers.tsv")" >"$work/r1/answers.tsv.x"
mv "$work/r1/answers.tsv.x" "$work/r1/answers.tsv"
"$tally" "$work/r1" >"$work/out" 2>&1
check "no trailing newline is accepted" $?

echo "trial: $passed of $total"
[[ "$passed" -eq "$total" ]]

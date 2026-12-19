#!/usr/bin/env bash
# Tallies a trial round: tools/trial-tally.sh <round-dir>
# Joins <round-dir>/key.tsv (ask, A, B) and <round-dir>/answers.tsv (ask, winner, line, evidence) and writes
# <round-dir>/tally.tsv (pair, winner, loser, line, label), then prints "<style><TAB><stable wins>", most first.
# A pair is "stable" when both asks name the same candidate, "turned" (winner and loser "-") when they differ, and
# "no visible ground" (winner and loser "-") when both lines are none. The last is checked first.
set -euo pipefail

fail() { echo "trial-tally: $*" >&2; exit 1; }

[[ $# -eq 1 ]] || fail "usage: tools/trial-tally.sh <round-dir>"
round="$1"
key="$round/key.tsv"
ans="$round/answers.tsv"
[[ -f "$key" ]] || fail "missing $key"
[[ -f "$ans" ]] || fail "missing $ans"
if grep -q $'\r' "$ans"; then fail "$ans has CRLF line endings; write it with plain LF"; fi
if grep -q $'\r' "$key"; then fail "$key has CRLF line endings"; fi
[[ "$(head -1 "$ans")" == $'ask\twinner\tline\tevidence' ]] || fail "$ans must start with the header: ask, winner, line, evidence (tab separated)"

# Validate the answers, naming the ask.
awk -F'\t' '
    NR == FNR { if (FNR > 1) known[$1] = 1; next }
    FNR == 1 { next }
    $0 == "" { next }
    {
        if (NF != 4) { printf "trial-tally: ask %s: expected 4 tab-separated columns, found %d\n", $1, NF; bad = 1; next }
        if (!($1 in known)) { printf "trial-tally: ask %s: not an ask of this round\n", $1; bad = 1; next }
        if ($1 in seen) { printf "trial-tally: ask %s: answered more than once\n", $1; bad = 1; next }
        seen[$1] = 1
        if ($2 != "A" && $2 != "B") { printf "trial-tally: ask %s: winner must be A or B, found \"%s\"\n", $1, $2; bad = 1 }
        if ($3 !~ /^[1-8]$/ && $3 != "none") { printf "trial-tally: ask %s: line must be 1-8 or none, found \"%s\"\n", $1, $3; bad = 1 }
        if ($4 == "") { printf "trial-tally: ask %s: evidence is empty\n", $1; bad = 1 }
    }
    END {
        for (k in known) if (!(k in seen)) { printf "trial-tally: ask %s: no answer\n", k; bad = 1 }
        exit bad
    }
' "$key" "$ans" >&2 || exit 1

tmp="$(mktemp)"
trap 'rm -f "$tmp"' EXIT

awk -F'\t' -v OFS='\t' -v out="$tmp" '
    NR == FNR { if (FNR > 1) { ka[$1] = $2; kb[$1] = $3 } next }
    FNR == 1 || $0 == "" { next }
    {
        w = ($2 == "A") ? ka[$1] : kb[$1]
        l = ($2 == "A") ? kb[$1] : ka[$1]
        pair = (w < l) ? w "-" l : l "-" w
        n[pair]++
        win[pair, n[pair]] = w; lose[pair, n[pair]] = l; line[pair, n[pair]] = $3
        cand[w] = 1; cand[l] = 1
    }
    END {
        print "pair", "winner", "loser", "line", "label" > out
        for (p in n) {
            if (n[p] != 2) { printf "trial-tally: pair %s has %d answers, expected 2\n", p, n[p] > "/dev/stderr"; exit 1 }
            l1 = line[p, 1]; l2 = line[p, 2]
            joined = (l1 == l2) ? l1 : l1 "/" l2
            if (l1 == "none" && l2 == "none") { print p, "-", "-", "none", "no visible ground" > out }
            else if (win[p, 1] != win[p, 2]) { print p, "-", "-", joined, "turned" > out }
            else { print p, win[p, 1], lose[p, 1], joined, "stable" > out; wins[win[p, 1]]++ }
        }
        for (c in cand) print "W", c, wins[c] + 0 > out
    }
' "$key" "$ans" || exit 1

{ head -1 "$tmp"; awk -F'\t' 'NR > 1 && $1 != "W"' "$tmp" | LC_ALL=C sort; } >"$round/tally.tsv"
awk -F'\t' '$1 == "W" { print $2 "\t" $3 }' "$tmp" | LC_ALL=C sort -t$'\t' -k2,2nr -k1,1

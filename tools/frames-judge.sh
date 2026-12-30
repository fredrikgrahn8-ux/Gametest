#!/usr/bin/env bash
# Judges the scene frames at the owner's tolerance: runs 2 to 5 against run 1, and run 1 against the baselines.
# Usage: tools/frames-judge.sh <frames-root> <baselines-dir> <thresholds-json>
#   <frames-root> holds frames-1 to frames-5; the tolerance is "framesDifferAtMostPercent" in <thresholds-json>.
# Output, one line per frame: <checkpoint> TAB <against> TAB <ok|over|no counterpart|no report>
# then a last line: "frames: N of N within <p> %" (green) or "frames: K over <p> %" (red).
# The diff pictures and reports are kept under <frames-root>/diff-judge-* and report-judge-*.
# Exit 0 green, 1 red, 2 used wrongly. Only reg-cli's JSON decides, never its exit code.
set -uo pipefail

if [[ $# -ne 3 ]]; then
    echo "usage: frames-judge.sh <frames-root> <baselines-dir> <thresholds-json>" >&2
    exit 2
fi
root="$1" baselines="$2" thresholds="$3"
[[ -d "$root" ]] || { echo "usage: $root is not a directory" >&2; exit 2; }

fail() { echo "red: $1"; echo "frames: red"; exit 1; }

# The tolerance: p as the owner wrote it, and the same as a share of the pixels for reg-cli -T (0.01 % is 0.0001).
[[ -f "$thresholds" ]] || fail "the thresholds file $thresholds is missing"
parsed="$(node -e '
  let t;
  try { t = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8")); }
  catch { console.log("the thresholds file is not valid JSON"); process.exit(1); }
  const v = t === null || typeof t !== "object" ? undefined : t.framesDifferAtMostPercent;
  if (v === undefined) { console.log("the key framesDifferAtMostPercent is missing from the thresholds file"); process.exit(1); }
  if (typeof v !== "number" || !Number.isFinite(v)) { console.log("framesDifferAtMostPercent is not a number"); process.exit(1); }
  if (v < 0 || v > 100) { console.log("framesDifferAtMostPercent is out of range (0 to 100): " + v); process.exit(1); }
  console.log(String(v) + " " + String(v / 100));' "$thresholds")" || fail "$parsed"
percent="${parsed%% *}" rate="${parsed##* }"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
lines="$work/lines"
: >"$lines"
missing=0

compare() { # against (label), actual dir, expected dir
    local against="$1" actual="$2" expected="$3" safe json err out
    safe="${against//[^A-Za-z0-9]/_}"
    json="$root/report-judge-$safe.json"
    err="$root/diff-judge-$safe.stderr.txt"
    rm -f "$json"
    npx --yes reg-cli@0.18.16 "$actual" "$expected" "$root/diff-judge-$safe" -J "$json" -T "$rate" -E >/dev/null 2>"$err" || true
    out="$(node -e '
      const fs = require("fs");
      const [json, against, actual] = process.argv.slice(1);
      const name = f => f.replace(/\.png$/, "");
      const line = (f, s) => console.log(name(f) + "\t" + against + "\t" + s);
      let r;
      try { r = JSON.parse(fs.readFileSync(json, "utf8")); } catch { r = null; }
      const lists = ["passedItems", "failedItems", "newItems", "deletedItems"];
      if (r === null || typeof r !== "object" || lists.some(k => !Array.isArray(r[k]))) {
        let fr = [];
        try { fr = fs.readdirSync(actual).filter(f => f.endsWith(".png")).sort(); } catch {}
        if (fr.length === 0) fr = ["-"];
        for (const f of fr) line(f, "no report");
        process.exit(0);
      }
      const rows = [];
      for (const f of r.passedItems) rows.push([f, "ok"]);
      for (const f of r.failedItems) rows.push([f, "over"]);
      for (const f of r.newItems) rows.push([f, "no counterpart"]);
      for (const f of r.deletedItems) rows.push([f, "no counterpart"]);
      if (rows.length === 0) rows.push(["-", "no counterpart"]);
      rows.sort((a, b) => (a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0));
      for (const [f, s] of rows) line(f, s);' "$json" "$against" "$actual")"
    printf '%s\n' "$out" | tee -a "$lines"
    if grep -q $'\tno report$' <<<"$out"; then
        echo "reg-cli said, for $against:" >&2
        sed 's/^/  /' "$err" >&2
    fi
}

absent() { # name of a missing directory
    printf '%s\t%s\t%s\n' "$1" "missing" "no counterpart" | tee -a "$lines"
    missing=1
}

for n in 1 2 3 4 5; do
    [[ -d "$root/frames-$n" ]] || absent "frames-$n"
done
for n in 2 3 4 5; do
    [[ -d "$root/frames-$n" && -d "$root/frames-1" ]] && compare "run $n against run 1" "$root/frames-$n" "$root/frames-1"
done
if [[ -d "$root/frames-1" ]]; then
    if [[ -d "$baselines" ]]; then
        compare "run 1 against baseline" "$root/frames-1" "$baselines"
    else
        absent "baselines"
    fi
fi

total="$(wc -l <"$lines")"
bad="$(awk -F'\t' '$3 != "ok"' "$lines" | wc -l)"
if [[ "$bad" -eq 0 && "$total" -gt 0 && "$missing" -eq 0 ]]; then
    echo "frames: $total of $total within $percent %"
    exit 0
fi
echo "frames: $bad over $percent %"
exit 1


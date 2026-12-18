#!/usr/bin/env bash
# Judges the scene frames at the owner's tolerance: runs 2 to 5 against run 1, and run 1 against the baselines.
# Usage: tools/frames-judge.sh <frames-root> <baselines-dir> <thresholds-json>
#   <frames-root> holds frames-1 to frames-5; the threshold is "framesDifferAtMostPercent" in <thresholds-json>.
# Exit 0 green, 1 red, 2 used wrongly. A frame with no counterpart, either way, is red.
set -uo pipefail

if [[ $# -ne 3 ]]; then
    echo "usage: frames-judge.sh <frames-root> <baselines-dir> <thresholds-json>" >&2
    exit 2
fi
root="$1" baselines="$2" thresholds="$3"
[[ -d "$root" ]] || { echo "usage: $root is not a directory" >&2; exit 2; }

red=0
bad() { echo "red: $1"; red=1; }

# The tolerance, as a share of the pixels for reg-cli -T (0.01 % is 0.0001).
if [[ ! -f "$thresholds" ]]; then
    bad "thresholds file $thresholds is missing"
    echo "frames: red"
    exit 1
fi
rate="$(node -e '
  let v;
  try { v = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8")).framesDifferAtMostPercent; } catch { process.exit(1); }
  if (typeof v !== "number" || !Number.isFinite(v) || v < 0 || v > 100) process.exit(1);
  console.log(String(v / 100));' "$thresholds")" || { bad "framesDifferAtMostPercent in $thresholds is missing or not between 0 and 100"; echo "frames: red"; exit 1; }
echo "tolerance: $(node -e 'console.log(String(Number(process.argv[1]) * 100))' "$rate") % of the pixels"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

compare() { # label, actual dir, expected dir
    local label="$1" actual="$2" expected="$3" json="$work/$1.json" out
    json="${json// /_}"; json="${json//\//_}"
    if [[ ! -d "$actual" ]]; then bad "$label: $actual is missing"; return; fi
    if [[ ! -d "$expected" ]]; then bad "$label: $expected is missing"; return; fi
    npx --yes reg-cli@0.18.16 "$actual" "$expected" "$work/diff-${label//[ \/]/_}" -J "$json" -T "$rate" -E >/dev/null 2>&1 || true
    out="$(node -e '
      let r;
      try { r = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8")); } catch { console.log("no report"); process.exit(0); }
      const lists = [["failedItems", "differs"], ["newItems", "has no baseline/counterpart"], ["deletedItems", "is missing from the actual frames"]];
      let n = 0;
      for (const [k, why] of lists) {
        if (!Array.isArray(r[k])) { console.log("no report"); process.exit(0); }
        for (const f of r[k]) { console.log(f + " " + why); n++; }
      }
      if (!Array.isArray(r.passedItems)) { console.log("no report"); process.exit(0); }
      if (n === 0 && r.passedItems.length === 0) console.log("no frames");' "$json")"
    if [[ -z "$out" ]]; then
        echo "green: $label"
    else
        while IFS= read -r line; do bad "$label: $line"; done <<<"$out"
    fi
}

for n in 1 2 3 4 5; do
    [[ -d "$root/frames-$n" ]] || bad "frames-$n is missing in $root"
done
for n in 2 3 4 5; do
    [[ -d "$root/frames-$n" && -d "$root/frames-1" ]] && compare "run $n against run 1" "$root/frames-$n" "$root/frames-1"
done
[[ -d "$root/frames-1" ]] && compare "run 1 against the baselines" "$root/frames-1" "$baselines"

if [[ $red -eq 0 ]]; then echo "frames: green"; exit 0; fi
echo "frames: red"
exit 1

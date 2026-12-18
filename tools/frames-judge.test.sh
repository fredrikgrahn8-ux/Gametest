#!/usr/bin/env bash
# Tests tools/frames-judge.sh against small PNG pairs made here with node. Needs node and npx (reg-cli is fetched).
# tools/frames-judge.test.sh
set -uo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
script="$here/frames-judge.sh"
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

# png <path> [x y ...]: a 200x100 grey PNG, with each pixel (x, y) given white; one pixel is 0.005 %.
cat >"$work/png.js" <<'JS'
const fs = require("fs"), zlib = require("zlib");
const [path, ...xy] = process.argv.slice(2);
const w = 200, h = 100, raw = Buffer.alloc(h * (1 + w * 3), 0x40);
for (let r = 0; r < h; r++) raw[r * (1 + w * 3)] = 0;
for (let i = 0; i + 1 < xy.length; i += 2) { const o = Number(xy[i + 1]) * (1 + w * 3) + 1 + Number(xy[i]) * 3; raw.fill(0xff, o, o + 3); }
const crcTable = Array.from({ length: 256 }, (_, n) => { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
const crc = b => { let c = 0xffffffff; for (const v of b) c = crcTable[(c ^ v) & 0xff] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 2;
fs.writeFileSync(path, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk("IHDR", ihdr), chunk("IDAT", zlib.deflateSync(raw)), chunk("IEND", Buffer.alloc(0))]));
JS
png() { node "$work/png.js" "$@"; }

# setup <name> <frame names...>: frames-1..5 and baselines, all identical, under $work/<name>.
setup() {
    local d="$work/$1" f n
    shift
    mkdir -p "$d/baselines"
    for n in 1 2 3 4 5; do
        mkdir -p "$d/frames-$n"
        for f in "$@"; do png "$d/frames-$n/$f.png"; done
    done
    for f in "$@"; do png "$d/baselines/$f.png"; done
    echo '{"framesDifferAtMostPercent":0.01}' >"$d/t.json"
}
run() { "$script" "$work/$1/" "$work/$1/baselines" "${2:-$work/$1/t.json}" >"$work/out" 2>&1; }

setup same a b
run same; check "identical frames: green" $?

setup px a
png "$work/px/frames-2/a.png" 5 5
run px; check "one pixel (0.005 %) at 0.01: green" $?
echo '{"framesDifferAtMostPercent":0}' >"$work/px/zero.json"
run px "$work/px/zero.json"; status=$?
check "one pixel at 0: red" $((status == 1 ? 0 : 1))
png "$work/px/frames-2/a.png" 5 5 6 5 7 5
run px; status=$?
check "three pixels (0.015 %) at 0.01: red" $((status == 1 ? 0 : 1))

setup r3 a
png "$work/r3/frames-3/a.png" 7 7
echo '{"framesDifferAtMostPercent":0}' >"$work/r3/zero.json"
run r3 "$work/r3/zero.json"; status=$?
check "a frame of run 3 that differs: red" $((status == 1 ? 0 : 1))
[[ "$(cat "$work/out")" == *"run 3 against run 1: a.png differs"* ]]; check "run 3: names the run and frame" $?

setup mb a b
rm "$work/mb/baselines/b.png"
run mb; status=$?
check "missing baseline: red" $((status == 1 ? 0 : 1))
setup eb a
png "$work/eb/baselines/extra.png"
run eb; status=$?
check "extra baseline: red" $((status == 1 ? 0 : 1))
setup nb a
rm -r "$work/nb/baselines"
run nb; status=$?
check "missing baselines directory: red" $((status == 1 ? 0 : 1))

setup nt a
run nt "$work/none.json"; status=$?
check "missing thresholds file: red" $((status == 1 ? 0 : 1))
echo '{"other":1}' >"$work/nt/nokey.json"
run nt "$work/nt/nokey.json"; status=$?
check "missing key: red" $((status == 1 ? 0 : 1))
echo '{"framesDifferAtMostPercent":-1}' >"$work/nt/neg.json"
run nt "$work/nt/neg.json"; status=$?
check "value of -1: red" $((status == 1 ? 0 : 1))

setup sp "two words"
run sp; check "a frame name with a space: green" $?
png "$work/sp/frames-4/two words.png" 9 9
echo '{"framesDifferAtMostPercent":0}' >"$work/sp/zero.json"
run sp "$work/sp/zero.json"; status=$?
check "a frame name with a space that differs: red" $((status == 1 ? 0 : 1))

"$script" >/dev/null 2>&1; status=$?
check "wrong use: exit 2" $((status == 2 ? 0 : 1))

echo "$passed of $total passed"
[[ "$passed" -eq "$total" ]]

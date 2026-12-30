#!/usr/bin/env bash
# Tests tools/draw-sheet.sh and tools/draw-locked.sh against stub godot and dotnet, in a repository of its own that
# holds nothing but the scripts and the lists. Never runs the real ones, and never reads the real lists.
set -u
# What the caller has set for a drawing of his own is not for these.
unset RECIPES APPROVED STYLE PAGE_ONLY DRAWER_DISPLAY DRAWER_GPU_MATCH
tools="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
repo="$work/repo"
out="$work/out"
mkdir -p "$work/bin" "$repo/tools" "$repo/recipes" "$repo/trial/carbine" "$repo/trial/weapons" "$repo/baselines/sheets/weapons"
cp "$tools/draw-sheet.sh" "$tools/draw-locked.sh" "$tools/not-locked.sh" "$tools/scene-silo.txt" "$repo/tools/"
printf 'name\tline\nlight\tlight\n' >"$repo/recipes/weapons.tsv"
cp "$repo/recipes/weapons.tsv" "$repo/trial/weapons/weapons.tsv"
echo 'the old list, which is not to be read' >"$repo/recipes/carbine.tsv"
echo 'the first form' >"$repo/trial/carbine/first-form.tsv"
# Trial files of both kinds: only the carbine's drawer is to be given them.
for kind in carbine weapons; do
    for trial in candidates materials target; do echo x >"$repo/trial/$kind/$trial.tsv"; done
done

# Stub godot: logs its arguments, and draws what the drawer draws: pictures that are nothing but a head with a size.
# FAULT names what goes wrong: bad-list (one sheet is written, then it stops with 1), no-lit, narrow, hangs, gap; and of the scene:
# no-silo (the picture is taken before the silo has come), no-torch (one of the things is only its box), small, no-scene, stops (a picture, and then 1), slow.
cat >"$work/bin/godot" <<STUB
#!/usr/bin/env bash
echo "godot \$*" >>"$work/godot.log"
for arg in "\$@"; do
    case "\$arg" in --sheet=*) kind="\${arg#*=}" ;; --out=*) out="\${arg#*=}" ;; --land-album=*) scene="\${arg#*=}" ;; esac
done
picture() { # path, width, height
    { printf '\\211PNG\\r\\n\\032\\n\\0\\0\\0\\rIHDR'
      printf "\$(printf '\\\\0\\\\0\\\\x%02x\\\\x%02x' \$((\$2 / 256)) \$((\$2 % 256)) \$((\$3 / 256)) \$((\$3 % 256)))"; } >"\$1"
    echo "sheet: \$1"
}
echo "extensions '\${MESA_EXTENSION_OVERRIDE:-}' for \${scene:+the scene}" >>"$work/godot.log"
if [[ -n "\${scene:-}" ]]; then
    # As Godot does, before it draws.
    [[ "\${FAULT:-}" == nameless ]] || echo "OpenGL API 4.5 (Core Profile) Mesa 1.2.3 - Compatibility - Using Device: Mesa - llvmpipe (LLVM 4.5.6, 256 bits)"
    mkdir -p "\$scene"
    there=", silo there"
    case "\${FAULT:-}" in
        no-scene) ;;
        small) picture "\$scene/silo.png" 1280 719 ;;
        *) picture "\$scene/silo.png" 1280 720 ;;
    esac
    case "\${FAULT:-}" in
        no-silo) there=", without the silo" ;;
        no-torch) there=", without the form of 1 of its things" ;;
        stops) echo "land: the pictures stopped: a reason" >&2; exit 1 ;;
        slow | scene-hangs) : >"$work/hangs"; exec sleep 30 ;;
    esac
    echo "land: still silo drawn, 4 frames\$there"
    exit 0
fi
[[ -n "\${kind:-}" ]] || exit 0
mkdir -p "\$out/phone"
picture "\$out/\$kind-silhouette.png" 2000 1200
case "\${FAULT:-}" in
    bad-list) echo "sheet: line 3 of the weapons, 'odd': no such part" >&2; exit 1 ;;
    hangs) : >"$work/hangs"; exec sleep 30 ;;
    no-lit) ;;
    narrow) picture "\$out/\$kind-lit.png" 1999 1200 ;;
    *) picture "\$out/\$kind-lit.png" 2000 1200 ;;
esac
[[ "\${FAULT:-}" == gap ]] && echo "weapons: not on the list: feed-rear"
echo numbers >"\$out/\$kind.tsv" && echo "sheet: \$out/\$kind.tsv"
picture "\$out/phone/A.png" 800 1200
picture "\$out/phone/ground.png" 800 800
echo pages >"\$out/phone/pages.tsv"
STUB
printf '#!/usr/bin/env bash\nexit 0\n' >"$work/bin/dotnet"
# Stub xvfb-run: says what screen it was given, and runs the command.
cat >"$work/bin/xvfb-run" <<STUB
#!/usr/bin/env bash
echo "xvfb-run \$1 \$2 \$3" >>"$work/godot.log"
[[ "\$1 \$2" == "-a -s" ]] || exit 2
shift 3
exec "\$@"
STUB
# Stub timeout: says how long the scene may take, and lets a slow one run out of a time that a test can wait for.
cat >"$work/bin/timeout" <<STUB
#!/usr/bin/env bash
if [[ "\$*" == *--land-album=* ]]; then
    echo "scene limit \$1" >>"$work/godot.log"
    if [[ "\${FAULT:-}" == slow ]]; then shift; set -- 1 "\$@"; fi
fi
exec "$(command -v timeout)" "\$@"
STUB
chmod +x "$work"/bin/*

passed=0
total=0
check() { # name, status of the condition (0 = ok)
    total=$((total + 1))
    if [[ $2 -eq 0 ]]; then passed=$((passed + 1)); echo "ok   $1"; else echo "FAIL $1"; fi
}
# Yesterday's drawing lies in the folder before each run.
yesterday() {
    rm -rf "$out"
    mkdir -p "$out/phone" "$out/scene"
    for file in weapons-silhouette.png weapons-lit.png weapons.tsv carbine-lit.png phone/A.png phone/Q.png scene/silo.png scene/old.png; do echo yesterday >"$out/$file"; done
    : >"$work/godot.log"
}
run() { # script, arguments
    local script="$1"
    shift
    yesterday
    DISPLAY=:0 PATH="$work/bin:$PATH" GODOT="$work/bin/godot" bash "$repo/tools/$script" "$@" >"$work/said" 2>&1 </dev/null
}
# draw-sheet.sh knows nothing of the scene, and leaves what is there; the scene has cases of its own.
nothing_left() { [[ -z "$(find "$out" -type f ! -name 'carbine-*' ! -path '*/scene/*')" ]]; }
no_scene_left() { [[ -z "$(find "$out" -path '*/scene*' ! -type d)" ]]; }
drew() { grep -q -- "--sheet=$1 --recipes=$2 --out=$out" "$work/godot.log"; }

run draw-sheet.sh "$out" weapons
status=$?
[[ $status -eq 0 ]] && drew weapons "$repo/recipes/weapons.tsv"
check "weapons is drawn from recipes/weapons.tsv" $?
[[ -s "$out/weapons-silhouette.png" && -s "$out/weapons-lit.png" && -s "$out/weapons.tsv" && -s "$out/phone/A.png" ]] && ! grep -rqx yesterday "$out/phone" "$out"/weapons*
check "the two sheets, the measures and the pages are there, and nothing of yesterday's" $?
grep -q -- "--approved=$repo/baselines/sheets/weapons" "$work/godot.log" && ! grep -qe "--trial=" -e "--materials=" -e "--target=" "$work/godot.log"
check "weapons is shown beside its own approved sheets, and has no trial pages" $?

RECIPES="$repo/trial/weapons/weapons.tsv" run draw-sheet.sh "$out" weapons
status=$?
[[ $status -eq 0 ]] && drew weapons "$repo/trial/weapons/weapons.tsv"
check "another list is drawn when RECIPES names it" $?

FAULT=gap run draw-sheet.sh "$out" weapons
status=$?
[[ $status -eq 0 ]] && grep -qx "weapons: not on the list: feed-rear" "$work/said"
check "a part that is not on the list is said" $?

FAULT=bad-list run draw-sheet.sh "$out" weapons
status=$?
[[ $status -eq 1 ]] && grep -q "line 3 of the weapons, 'odd'" "$work/said"
check "a bad list is red, and its line is said" $?
nothing_left
check "a bad list draws nothing" $?

FAULT=no-lit run draw-sheet.sh "$out" weapons
status=$?
[[ $status -eq 1 ]] && grep -q "weapons-lit.png: the drawer exited with 0 but wrote no" "$work/said"
check "a sheet missing is red" $?
nothing_left
check "a sheet missing leaves no other behind" $?

FAULT=narrow run draw-sheet.sh "$out" weapons
status=$?
[[ $status -eq 1 ]] && grep -q "weapons-lit.png: the image is 1999x1200, not 2000x1200" "$work/said" && nothing_left
check "a sheet of another size is red, and is not left" $?

RECIPES="$work/none.tsv" run draw-sheet.sh "$out" weapons
status=$?
[[ $status -eq 1 ]] && grep -q "the recipe list $work/none.tsv does not exist" "$work/said" && nothing_left
check "without a list there is nothing, not yesterday's sheets" $?

# Stopped from outside while the drawer is at work: a request to end, and a terminal that is closed.
for signal in TERM:143 HUP:129; do
    yesterday
    rm -f "$work/hangs"
    FAULT=hangs DISPLAY=:0 PATH="$work/bin:$PATH" GODOT="$work/bin/godot" bash "$repo/tools/draw-sheet.sh" "$out" weapons >"$work/said" 2>&1 </dev/null &
    drawing=$!
    for _ in $(seq 1 100); do [[ -e "$work/hangs" ]] && break; sleep 0.1; done
    [[ -s "$out/weapons-silhouette.png" ]]
    begun=$?
    kill -s "${signal%:*}" "$drawing"
    wait "$drawing"
    status=$?
    [[ $begun -eq 0 && $status -eq ${signal#*:} ]] && nothing_left
    check "a drawing that is stopped halfway by SIG${signal%:*} leaves nothing" $?
done

# What a trial of the carbine's shapes needs may still be set in the shell: STYLE, then PAGE_ONLY.
for settings in "c1 " " 1" "c1 1"; do
    STYLE="${settings% *}" PAGE_ONLY="${settings#* }" run draw-sheet.sh "$out" weapons
    status=$?
    [[ $status -eq 1 ]] && grep -q "STYLE and PAGE_ONLY are the carbine's" "$work/said" && [[ ! -s "$work/godot.log" ]] && nothing_left
    check "weapons takes no candidate's shape, and leaves nothing of yesterday's (STYLE and PAGE_ONLY: '$settings')" $?
done

STYLE=c1 PAGE_ONLY=1 run draw-sheet.sh "$out" carbine
[[ -s "$out/carbine-lit.png" && -s "$out/phone/A.png" ]] && grep -q "candidate-c1.png: the drawer exited with 0 but wrote no" "$work/said"
check "a candidate's page alone does not touch the sheets that are there" $?

for locked in baselines measures recipes sentences look proportions thresholds bank .github .claude; do
    mkdir -p "$repo/$locked"
    echo locked >"$repo/$locked/weapons-lit.png"
    before="$(cd "$repo" && find "$locked" -type f -exec cksum {} + | sort)"
    refused=0
    for folder in "$repo/$locked" "$repo/$locked/new"; do
        run draw-sheet.sh "$folder" weapons
        status=$?
        [[ $status -eq 1 ]] && grep -q "does not draw into $locked/ (it is locked)" "$work/said" && [[ ! -e "$repo/$locked/new" && ! -s "$work/godot.log" ]] || refused=1
    done
    [[ $refused -eq 0 && "$before" == "$(cd "$repo" && find "$locked" -type f -exec cksum {} + | sort)" ]]
    check "an out folder under $locked is refused, and nothing there is touched" $?
    rm -rf "$repo/$locked/weapons-lit.png" "$repo/$locked/new"
    [[ -s "$repo/recipes/weapons.tsv" ]] || cp "$repo/trial/weapons/weapons.tsv" "$repo/recipes/weapons.tsv"
done

run draw-sheet.sh "$out"
status=$?
[[ $status -eq 0 ]] && drew carbine "$repo/trial/carbine/first-form.tsv" && grep -q -- "--trial=.*--materials=.*--target=" "$work/godot.log"
check "carbine is the first kind, from trial/carbine/first-form.tsv with its trial pages" $?

run draw-sheet.sh "$out" pistols
status=$?
[[ $status -eq 1 ]] && grep -q "there is no sheet of kind pistols" "$work/said" && [[ ! -s "$work/godot.log" ]]
check "a kind that is not known is refused" $?

run draw-locked.sh "$out"
status=$?
[[ $status -eq 0 ]] && drew weapons "$repo/recipes/weapons.tsv" && [[ -s "$out/weapons-lit.png" ]]
check "all that is locked is drawn: the weapons" $?

[[ $status -eq 0 && -s "$out/scene/silo.png" && ! -e "$out/scene/old.png" ]] && ! grep -qx yesterday "$out/scene/silo.png" \
    && grep -q -- "--fixed-fps 30 --rendering-method gl_compatibility --resolution 1280x720 -- --land-album=$out/scene --land-list=$repo/tools/scene-silo.txt" "$work/godot.log" \
    && grep -qx "xvfb-run -a -s -screen 0 1280x720x24" "$work/godot.log" && grep -qx "scene limit 300" "$work/godot.log"
check "the scene is drawn" $?
grep -qx "extensions '-GL_EXT_texture_filter_anisotropic' for the scene" "$work/godot.log" && grep -qx "extensions '' for " "$work/godot.log" && ! grep "^extensions '-" "$work/godot.log" | grep -qv "the scene$"
check "the scene, and nothing else, is drawn without the filter that Mesa's versions do not agree on" $?
grep -qx "land: still silo drawn, 4 frames, silo there" "$work/said"
check "what the scene's drawing says is said" $?
asked="the scene asked for without anisotropic filtering"
drawn_on() { # what the renderer is to have said of itself, as an extended regular expression
    [[ "$(grep -c "^drawn on: " "$work/said")" -eq 1 ]] && grep -qE "^drawn on: .+, $(nproc --all) processors, $1; $asked$" "$work/said"
}
named='OpenGL API 4\.5 .* Mesa 1\.2\.3 .*llvmpipe \(LLVM 4\.5\.6, 256 bits\)'
drawn_on "$named"
check "the machine and the renderer that drew are said, once" $?

FAULT=nameless run draw-locked.sh "$out"
status=$?
[[ $status -eq 0 ]] && drawn_on "the renderer did not say its name"
check "a renderer that does not say its name is said to be so, and the scene is drawn" $?

for fault in no-silo stops slow; do
    FAULT=$fault run draw-locked.sh "$out"
    status=$?
    [[ $status -eq 1 ]] && drawn_on "$named"
    check "the machine and the renderer are said also when the scene is red ($fault)" $?
done

# Each fault of the scene: its name, what is said, and the name of the case.
while IFS='|' read -r fault said name; do
    FAULT="$fault" run draw-locked.sh "$out"
    status=$?
    [[ $status -eq 1 ]] && grep -qF -- "$said" "$work/said" && no_scene_left && ! grep -q "drew all" "$work/said"
    check "$name" $?
done <<'CASES'
no-silo|scene: the picture was taken without all that is to stand there|a picture without the silo is no picture
no-torch|still silo drawn, 4 frames, without the form of 1 of its things|a picture where one of the things is only a box is no picture
small|scene: silo.png is 1280x719, not 1280x720|a picture of another size is red
no-scene|scene: the drawer exited with 0 but wrote no|no picture is red
stops|scene: the drawer exited with 1|a scene that stops is red, and its half is not left
slow|scene: the drawer did not finish within 300 seconds|more than 300 seconds is red
CASES

for signal in TERM:143 HUP:129; do
    for fault in hangs scene-hangs; do
        yesterday
        rm -f "$work/hangs"
        FAULT=$fault DISPLAY=:0 PATH="$work/bin:$PATH" GODOT="$work/bin/godot" bash "$repo/tools/draw-locked.sh" "$out" >"$work/said" 2>&1 </dev/null &
        drawing=$!
        for _ in $(seq 1 100); do [[ -e "$work/hangs" ]] && break; sleep 0.1; done
        begun=1
        [[ -e "$work/hangs" ]] && begun=0
        kill -s "${signal%:*}" "$drawing"
        wait "$drawing"
        status=$?
        [[ $begun -eq 0 && $status -eq ${signal#*:} ]] && no_scene_left && { [[ $fault == scene-hangs ]] || nothing_left; } && ! pgrep -f -- "$repo/|=$out" >/dev/null
        check "all that is locked, stopped by SIG${signal%:*} ($fault), leaves no half and nothing at work" $?
    done
done

mkdir -p "$repo/baselines/scene"
echo locked >"$repo/baselines/scene/silo.png"
run draw-locked.sh "$repo/baselines"
status=$?
[[ $status -eq 1 ]] && grep -q "does not draw into baselines/ (it is locked)" "$work/said" && grep -qx locked "$repo/baselines/scene/silo.png" && [[ ! -s "$work/godot.log" ]]
check "the scene is not drawn into a locked folder either, and nothing there is touched" $?
yesterday
rm -r "$out/scene"
ln -s "$repo/baselines/scene" "$out/scene"
: >"$work/godot.log"
DISPLAY=:0 PATH="$work/bin:$PATH" GODOT="$work/bin/godot" bash "$repo/tools/draw-locked.sh" "$out" >"$work/said" 2>&1 </dev/null
status=$?
[[ $status -eq 1 ]] && grep -qx locked "$repo/baselines/scene/silo.png" && [[ ! -s "$work/godot.log" ]]
check "nor through a link" $?

FAULT=bad-list run draw-locked.sh "$out"
status=$?
[[ $status -eq 1 ]] && nothing_left && no_scene_left
check "all that is locked is red with a bad list, and draws nothing" $?

echo "ok $passed of $total"
[[ $passed -eq $total ]]

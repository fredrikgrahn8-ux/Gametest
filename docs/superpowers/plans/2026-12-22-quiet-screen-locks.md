# The quiet screen: what the owner puts in place

Three texts for the locked paths, to be written by the owner's hand (plan: `2026-12-22-quiet-screen.md`). Until they are on
`main`, two of the four locks are open: the numbers are read from a copy among the tests, and nothing compares the stills.

## 1. The numbers: `thresholds/gui.json`

```json
{
  "thingsAtMost": 3,
  "cardWordsFirstTimesAtMost": 30,
  "cardWordsKnownAtMost": 12,
  "coveredFirstTimesAtMostPercent": 8,
  "coveredKnownAtMostPercent": 4,
  "restingMarksAtMostPercent": 0.3,
  "coveredWithAltAtMostPercent": 15,
  "coveredCountsFromPercent": 25,
  "coveredIsMeasuredOver": ["the moment's own still", "sand at noon", "sky at noon", "sand at dusk"],
  "coveredLeavesOut": ["the open bag"],
  "textAtLeastPixels": 22,
  "contrastAtLeast": 4.5,
  "contrastIsMeasuredOver": ["the moment's own still", "sand at noon", "sky at noon", "sand at dusk", "white, as the sun's disc"],
  "comeAndGoAtMostSeconds": 0.2,
  "firstTimes": 3,
  "windows": ["1920x1080", "1280x800", "1280x720", "1152x648"],
  "moments": [
    "empty hands", "carbine at rest", "heard by the buoy", "a thing to pick up", "the wrong tool in hand",
    "the silo's lock", "working", "the lock counts", "the lift needs a second hand", "combat", "the bag",
    "Alt held in combat"
  ]
}
```

What the less plain ones mean:

- **`coveredCountsFromPercent`: 25.** A pixel counts as covered when a letter or a key hides a quarter of it, or when the
  shadow takes a quarter of its brightness, as the eye sees it. What the shadow darkens less is not counted, so a little
  more is touched than the number says.
- **`coveredIsMeasuredOver`.** The shadow takes less from dark ground than from light, so it is measured over four grounds,
  and the most counts. White is not among them, since only the sun is so light; for contrast it is asked too.
- **`coveredLeavesOut`.** The open bag may take the screen, since the player asked for it. What lies beside it is measured.
- **`contrastAtLeast`: 4.5.** The words against the lightest pixel within two pixels of a letter.

A number that would stop nothing is refused by the ordinary tests, such as a contrast under 3, more than 30 % covered,
or text under 14 pixels. So is a list that leaves out one of the twelve moments or of the four grounds.

## 2. The check: a job in `.github/workflows/ci.yml`

`tools/gui-check.sh` measures every moment on a software renderer and prints one line of verdict. The job then compares
the twelve stills with the approved ones, with the judge and the tolerance that the frames and the sheets have.
Put it before `approve-candidates:`.

```yaml
  gui:
    # The interface measured against thresholds/gui.json, and its twelve stills against baselines/gui.
    name: gui
    needs: [build]
    runs-on: ubuntu-latest
    timeout-minutes: 40
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73 # v6.1.0
        with:
          global-json-file: global.json
      - uses: actions/setup-node@8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce # v7.2.0
        with:
          node-version: 20
      - name: Keep Godot between runs
        id: godot-cache
        uses: actions/cache@55cc8345863c7cc4c66a329aec7e433d2d1c52a9 # v6.1.0
        with:
          path: |
            ~/godot
            ~/.local/share/godot/export_templates/4.7.1.stable.mono
          key: godot-4.7.1-stable-mono
      - name: Install Godot 4.7.1 .NET and its export templates
        if: steps.godot-cache.outputs.cache-hit != 'true'
        run: |
          set -euo pipefail
          base=https://github.com/godotengine/godot-builds/releases/download/4.7.1-stable
          curl --proto '=https' --tlsv1.2 -fsSL -o "$RUNNER_TEMP/godot.zip" "$base/Godot_v4.7.1-stable_mono_linux_x86_64.zip"
          unzip -q "$RUNNER_TEMP/godot.zip" -d ~/godot
          curl --proto '=https' --tlsv1.2 -fsSL -o "$RUNNER_TEMP/templates.tpz" "$base/Godot_v4.7.1-stable_mono_export_templates.tpz"
          unzip -q "$RUNNER_TEMP/templates.tpz" -d "$RUNNER_TEMP/templates"
          mkdir -p ~/.local/share/godot/export_templates
          mv "$RUNNER_TEMP/templates/templates" ~/.local/share/godot/export_templates/4.7.1.stable.mono
      - name: A virtual screen and a software renderer
        run: sudo apt-get update -q && sudo apt-get install -y -q xvfb mesa-vulkan-drivers
      - name: The check's own tests
        run: bash tools/gui-check.test.sh
      - name: Every moment against the owner's numbers
        run: |
          set -euo pipefail
          export GODOT=~/godot/Godot_v4.7.1-stable_mono_linux_x86_64/Godot_v4.7.1-stable_mono_linux.x86_64
          bash tools/gui-check.sh out/gui
      - name: The twelve stills against the approved ones
        run: |
          set -euo pipefail
          [[ -d baselines/gui ]] || { echo "gui: baselines/gui is missing: approve this run's stills"; exit 1; }
          for n in 1 2 3 4 5; do mkdir -p "cmp/frames-$n" && cp out/gui/stills/*.png "cmp/frames-$n/"; done
          bash tools/frames-judge.sh cmp baselines/gui thresholds/frames.json
      - name: The stills as candidates for approve
        # Also when the comparison is red: a look changed on purpose is approved from these.
        if: always()
        run: |
          mkdir -p artifacts/approve/baselines/gui
          cp out/gui/stills/*.png artifacts/approve/baselines/gui/
      - uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
        if: always()
        with:
          name: approve-candidates-gui
          path: artifacts/approve
      - uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
        if: always()
        with:
          name: gui
          path: |
            out/gui/gui-check.log
            cmp/diff-*
            cmp/report-*
          if-no-files-found: ignore
```

Two lines that are there already change:

- in `approve-candidates`: `needs: [frames-compare, sheets-compare, gui]`
- in `judges`: `gui` is added at the end of its `needs`

The first run is red, since nothing is approved yet. Its stills lie among the candidates, and *approve* puts them in
`baselines/gui/`. The run after that is green.

This text has not been run on GitHub. `tools/gui-check.sh` and its tests have been run here.

## 3. The look: `look/gui.md`

The eight rules of the design, in the owner's own words (`docs/superpowers/specs/2026-12-22-quiet-screen-design.md`).

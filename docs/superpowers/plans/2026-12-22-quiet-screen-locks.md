# The quiet screen: what the owner puts in place

Three texts for the locked paths (plan: `2026-12-22-quiet-screen.md`). Until they are on `main`, two of the four locks are
open: the numbers are read from a copy among the tests, and nothing compares the stills.

## The order, step by step

The order matters: put in another way, every open pull request turns red. In this order `main` is never red, and only one
pull request is, once, on purpose. Nobody needs to read code for it.

1. **Merge #139**, the interface on the bench, as any other pull request. Nothing changes in the checks yet.
2. **Say yes to the lock's pull request.** Write to the AI: "yes, make the pull request with gui.json and the gui check".
   It puts section 1 in `thresholds/gui.json` and section 2 in `.github/workflows/ci.yml`, and nothing else. Both are
   locked, so it is made only after that yes.
3. **Wait until its first run has finished. It is red, and should be**, in three places:
   - `locked paths`, since it touches locked files: that stays red until the end;
   - `gui`, with the line "baselines/gui is missing": nobody has approved the twelve pictures yet;
   - `judges`, only because `gui` is.

   If anything else is red, stop here and ask the AI.
4. **Look at the twelve pictures.** On the pull request: *Checks*, then *ci*, then at the bottom *Artifacts*, then
   `approve-candidates-gui`. It is a zip file with the pictures.
5. **Approve them.** First copy the run's number: it is the long number in the address of the page from step 4, after
   `/runs/`. Then *Actions*, *approve* in the list at the left, *Run workflow*. It asks for two things: **the run's
   number**, and **a line of why**, such as "the quiet screen as I saw it on the bench". Press the green button, and let it
   through when GitHub asks. The pictures now lie on `main`, in `baselines/gui/`. (The same press approves that run's frames
   and sheets of the carbine too; they were compared in the same run, and were green in step 3.)
6. **Press *Update branch*** on the pull request. This is the step that is easy to miss: *Re-run* is not enough, since it
   tries the old state again, without the pictures. A new run starts, and now `gui` and `judges` are green. `locked paths`
   is still red.
7. **Approve the pull request and merge it over the lock**, as with other locked files. From now on the check runs on every pull request.
8. **Write `look/gui.md`** yourself: on GitHub's page for the repository, *Add file*, *Create new file*, the name
   `look/gui.md`, and the text of section 3, changed as you like. It turns nothing red.

Later, when the look is changed on purpose, `gui` is red on that pull request: then steps 4, 5 and 6 again, and merge.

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
- **`contrastAtLeast`: 4.5.** The words against the lightest pixel within two pixels of a letter, in the picture's own
  pixels, in every window.

A number that would stop nothing is refused by the ordinary tests, such as a contrast under 3, more than 30 % covered,
or text under 14 pixels. So is a list that leaves out one of the twelve moments, of the four grounds or of the four windows.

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

Two lines that are there already change, and the list at the top of the file gets two more:

- in `approve-candidates`: `needs: [frames-compare, sheets-compare, gui]`
- in `judges`: `gui` is added at the end of its `needs`
- in the comment at the top, after `sheets-compare`:

```yaml
#   gui             the interface's twelve moments measured against thresholds/gui.json, and their stills against
#                   baselines/gui, with the tolerance in thresholds/frames.json (tools/gui-check.sh)
```

This text has not been run on GitHub. `tools/gui-check.sh` and its tests have been run here.

## 3. The look: `look/gui.md`

The eight rules of the design as questions, in the form that `look/carbine.md` has. To paste, and to change as the owner likes:

```markdown
# Look sheet: the interface

1. Is the thing first and the screen last: is anything written on the screen that can be seen on the thing itself?
2. Is the screen empty when there is nothing to do and no danger, and does what is no longer true fade away?
3. Does everything that rests leave a small mark where it lives, and does holding Alt show more about all that is shown?
4. Is there at most one card, and at most three things in all?
5. Does orange mean "do this now" and nothing else, on things and on the screen?
6. Is everything in its fixed place: doing at the bottom in the middle, abilities at the bottom right, danger at the side it comes from?
7. Is it only text and a line: no boxes, frames, glow or patterns, and nothing behind the text but a soft darkening?
8. Is colour never alone: is what a colour says also said by a word, a form or a place?
9. Would somebody who has never played know what to press, and why?
```

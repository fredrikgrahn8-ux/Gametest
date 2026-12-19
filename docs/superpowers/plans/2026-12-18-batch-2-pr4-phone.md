# Batch 2, pull request 4: the pictures on the telephone — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** CI puts the carbine's sheets into a comment on the pull request, as upright pictures a telephone shows sharply.

**Architecture:** An engine-free `PhoneLayout` in `src/Gametest.Generators` says which 400 × 300 cell of which sheet goes where on each 800 × 1200 page. The Godot sheet drawer cuts the pages from the sheets it has just drawn (and from the approved sheets, when there are any) and writes them to `<out>/phone/`. A new CI job pushes run 1's pages to the branch `review` and writes or updates one comment on the pull request that shows them by their `blob/<commit>/…?raw=true` address.

**Tech Stack:** .NET 10 (strict build), xUnit, Godot 4.7.1 .NET (`Image.BlitRect`, `Image.LoadFromFile`), bash, GitHub Actions, `gh api`.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-2-roadmap.md`, section "4. The pictures on the telephone" (owner's yes on 18 December 2026, including the `ci.yml` rights to push to `review` and to comment, and the new branch `review`).

## Global Constraints

- A page is **800 × 1200 px**, upright. A sheet cell is 400 × 300 px (`SheetLayout.CellWidth`, `SheetLayout.CellHeight`); carbine *i* (0-based) sits in the sheet at `((i % 5) * 400, (i / 5) * 300)`.
- A **tile** is one carbine: its lit cell with its silhouette cell straight under it (400 × 600).
- **Without approved sheets:** four carbines a page, tiles left to right then top to bottom: tile *k* (0–3) at `(400 * (k % 2), 600 * (k / 2))`. 20 carbines give pages A–E.
- **With approved sheets:** two carbines a page; row *k* (0–1) has the new tile at `(0, 600 * k)` and the approved tile of the same carbine number at `(400, 600 * k)`. 20 carbines give pages A–J.
- Pages are lettered **A, B, C, …** in order. An empty place on the last page is white.
- The drawer writes `<out>/phone/<letter>.png` and `<out>/phone/pages.tsv`: header `page	number	name`, then one line per carbine (`number` is 1-based, in the recipe list's order), LF line ends, final newline.
- Approved sheets are read from `--approved=<dir>`: `<dir>/carbine-lit.png` and `<dir>/carbine-silhouette.png`, both 2000 × 1200. If the option is missing, or either file is missing or of another size, the pages are drawn without approved sheets and the drawer prints one line saying why (`phone: no approved sheets (<reason>)`). This is not a failure.
- `tools/draw-sheet.sh` passes `--approved=<dir>` where `<dir>` is `$APPROVED` if set, else `<repo>/baselines/sheets/<kind>` when that directory exists, and checks that `phone/` holds at least one PNG, every PNG in it is 800 × 1200, and `phone/pages.tsv` is not empty.
- The sheets themselves (`carbine-silhouette.png`, `carbine-lit.png`, `carbine.tsv`) are unchanged byte for byte by this pull request; `phone/` is a subdirectory, so `cp out/sheets-1/*.png` in CI still takes only the two sheets.
- **CI job `sheets-review`:** `needs: [sheets]`; runs only when `github.event_name == 'pull_request'` and `github.event.pull_request.head.repo.full_name == github.repository`; job-level `permissions: contents: write, pull-requests: write` (the workflow stays `contents: read`); no untrusted value is written into a `run:` script by `${{ }}`, only through `env:`.
  - It pushes `out/sheets-1/phone/*` to branch `review` under `pr-<number>/<run id>-<attempt>/`, creating `review` as an orphan branch if it does not exist, retrying a rejected push up to 3 times after a fresh fetch.
  - It writes one comment, marked `<!-- sheets-review -->`, or updates the existing comment with that marker by `github-actions[bot]`.
  - The comment shows each page under its letter with `![<letter>](https://github.com/<repo>/blob/<commit>/<path>?raw=true)`, then the letter → number and name table from `pages.tsv`, and the line "Run 1 of CI run <id>; pictures are kept on the branch `review`, which is never merged."
  - It is not under `judges`.

## Review Focus

1. **A recipe list of fewer than 20 carbines** (the last page part-filled): the unused places must be white, not garbage or a crash. `PhoneLayout` tests 1, 4, 5 and 20 carbines.
2. **An approved sheet of a different size or a missing approved file:** the pages fall back to no approved column with a printed reason, and the run stays green.
3. **Two pull requests' CI pushing to `review` at the same time:** the second push is rejected and must retry after a fetch, not fail the job or overwrite the other's pictures.
4. **A pull request from a fork:** the job must not run at all (no write token on fork code).
5. **A second push to the same pull request:** the old comment is updated, not a new one added each push.

---

### Task 1: `PhoneLayout`, which cell goes where

**Files:**
- Create: `src/Gametest.Generators/PhoneLayout.cs`
- Test: `tests/Gametest.Generators.Tests/PhoneLayoutTests.cs`

**Interfaces:**
- Consumes: `SheetLayout.Columns`, `SheetLayout.CellWidth`, `SheetLayout.CellHeight`, `SheetLayout.Columns * SheetLayout.Rows` (20).
- Produces:
  - `public enum PhoneSource { New, Approved }`
  - `public sealed record PhonePlacement(int Carbine, PhoneSource Source, bool Silhouette, int SourceX, int SourceY, int PageX, int PageY);` (`Carbine` 0-based; the rectangle is always one cell)
  - `public sealed record PhonePage(char Letter, IReadOnlyList<PhonePlacement> Placements);`
  - `public static class PhoneLayout { public const int Width = 800; public const int Height = 1200; public static IReadOnlyList<PhonePage> Pages(int carbines, bool withApproved); public static string PagesFile(IReadOnlyList<PhonePage> pages, IReadOnlyList<string> names); }`

- [ ] **Step 1: Write the failing tests**
  - `Twenty_without_approved_give_pages_A_to_E_of_four` — `Pages(20, false)`: letters `ABCDE`; each page has 8 placements (4 lit, 4 silhouette), all `Source == New`.
  - `Twenty_with_approved_give_pages_A_to_J_of_two` — `Pages(20, true)`: letters `A`–`J`; each page has 8 placements, 4 `New` and 4 `Approved`.
  - `Carbine_seven_without_approved` — carbine 6 (0-based) is on page B, slot 2: lit at page `(0, 600)` from sheet `(400, 300)`; silhouette at page `(0, 900)` from sheet `(400, 300)`.
  - `Carbine_three_with_approved` — carbine 2 is on page B, row 0: new lit at `(0, 0)`, new silhouette at `(0, 300)`, approved lit at `(400, 0)`, approved silhouette at `(400, 300)`, all from sheet `(800, 0)`.
  - `A_part_page_holds_only_its_carbines` — `Pages(5, false)`: two pages; page B has 2 placements (carbine 4, lit and silhouette). `Pages(1, true)`: one page of 4 placements.
  - `Every_placement_lies_inside_page_and_sheet` — for n in {1, 4, 5, 20} and both flags: every `PageX + 400 <= 800`, `PageY + 300 <= 1200`, `SourceX + 400 <= 2000`, `SourceY + 300 <= 1200`, and no two placements on one page share `(PageX, PageY)`.
  - `Out_of_range_counts_are_refused` — `Pages(0, false)` and `Pages(21, false)` throw `ArgumentOutOfRangeException`.
  - `Pages_file_lists_letter_number_name` — `PagesFile(Pages(5, false), ["a","b","c","d","e"])` equals `"page\tnumber\tname\nA\t1\ta\nA\t2\tb\nA\t3\tc\nA\t4\td\nB\t5\te\n"`; a names list of the wrong length throws `ArgumentException`.

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test tests/Gametest.Generators.Tests -c Release --filter PhoneLayout`
Expected: build error, `PhoneLayout` not defined.

- [ ] **Step 3: Implement `PhoneLayout`** per the Global Constraints. Each carbine is listed once in `PagesFile`, on the page where its new tile is.

- [ ] **Step 4: Run the tests and the strict build**

Run: `dotnet build Gametest.slnx -c Release -warnaserror && dotnet test tests/Gametest.Generators.Tests -c Release`
Expected: build clean; all Generators tests pass.

- [ ] **Step 5: Commit** `src/Gametest.Generators/PhoneLayout.cs` and the test file.

### Task 2: the drawer cuts the pages

**Files:**
- Modify: `client/SheetDrawer.cs`
- Modify: `tools/draw-sheet.sh`

**Interfaces:**
- Consumes: `PhoneLayout.Pages`, `PhoneLayout.PagesFile`, `PhoneLayout.Width/Height`, `PhonePlacement` (Task 1).
- Produces: `<out>/phone/<letter>.png`, `<out>/phone/pages.tsv`; drawer option `--approved=<dir>`; each written file printed as `sheet: <path>` like the others.

- [ ] **Step 1: Keep the two captured `Image`s** (silhouette and lit) after saving them, converted to `Image.Format.Rgb8`.
- [ ] **Step 2: Read the approved sheets** from `--approved=<dir>` if given, with `Image.LoadFromFile`, converted to `Rgb8`; on a missing file or another size than 2000 × 1200, print `phone: no approved sheets (<reason>)` and go on without them. Without the option, print `phone: no approved sheets (none given)`.
- [ ] **Step 3: Draw the pages.** For each `PhonePage`: `Image.CreateEmpty(800, 1200, false, Image.Format.Rgb8)`, `Fill(Colors.White)`, one `BlitRect` per placement from the right image (`New`/`Approved` × lit/silhouette), `SavePng` to `<out>/phone/<letter>.png`; delete `<out>/phone/` first so no page of an earlier run is left. Write `pages.tsv` with `PagesFile` and the recipe names. A failed save is a `Fail(...)` with words, like `Capture`.
- [ ] **Step 4: `tools/draw-sheet.sh`** passes `--approved=` with `$APPROVED` if set, else `"$root/baselines/sheets/$kind"` when that directory exists, removes `$out/phone` before drawing, and after the existing checks verifies the phone pages as the Global Constraints say, failing in words (`phone: …`).
- [ ] **Step 5: Verify locally** (the drawer needs Godot; `tools/draw-sheet.sh` finds it):
  - `tools/draw-sheet.sh <scratch>/a carbine` → `phone/A.png` … `E.png`, each 800 × 1200, `pages.tsv` 21 lines; the two sheets and `carbine.tsv` byte for byte the same as before this task's change (compare with a drawing made from the base commit).
  - Copy that run's two sheets to a scratch dir and run `APPROVED=<that dir> tools/draw-sheet.sh <scratch>/b carbine` → `A.png` … `J.png`; and `APPROVED=<empty dir>` → `A`–`E` with the line `phone: no approved sheets (…)` in the log.
  - A second drawing without approved is byte for byte the same as the first.
  - Look at `A.png` of both runs (Read the image) and report what is where.
- [ ] **Step 6: Strict build of the client and all tests**, then commit.

### Task 3: CI posts the pages (controller, locked path)

**Files:**
- Modify: `.github/workflows/ci.yml` (approved by the owner on 18 December 2026)

- [ ] **Step 1:** Add the job `sheets-review` as the Global Constraints say: download artifact `sheets-1`; push `phone/*` to `review`; write or update the marked comment with `gh api` (`GH_TOKEN: ${{ github.token }}`). The commit on `review` is made by `github-actions[bot]` (`41898282+github-actions[bot]@users.noreply.github.com`).
- [ ] **Step 2:** Header comment: `sheets-review` under "Reporting".
- [ ] **Step 3:** YAML parses; `judges`' needs unchanged; commit.

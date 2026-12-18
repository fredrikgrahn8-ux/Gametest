# Batch 2: the first generator, the carbine — roadmap

Written 18 December 2026, for the owner to review once. After the owner's yes, the AI writes the detailed task plans
from this document and builds the whole batch without asking again. Its own decisions and the questions only the
owner can answer are collected in the daily report, as in batch 1.

## Why this batch

The hand-over's step after the first feature with rules is **the first generator** (section 4). It brings these
judges:
- the sheet drawer and the fingerprints (the frozen measures);
- the pictures in a comment for the telephone;
- the test bench on the target machine.

The AI builder answers the closed question of 7.3 itself and hands over three piles. The drill rows 18 to 20, 22
and 30 are seen. The concept's measurement 3, the first generators, is read off here: the trial of 17.2.

**The first kind is the weapon, and its first type the carbine.**
- The concept says "weapons, then suit" (17.2), and measurement 3 is the weapon trial.
- The batch 1 roadmap said the suit. The owner chose the weapon on 18 December 2026.
- A carbine needs no body: it is a few parts, each turned or extruded from a handful of numbers. So the first
  pictures reach the telephone early.

Most of the owner's work in this batch is looking at pictures on the telephone. The computer is needed once, at the
end, for the test bench.

## What a carbine is, here

- **A recipe** is eight numbers and a seed.
  - The material is fixed in this batch: steel receiver and barrel, polymer stock, grip and magazine.
  - Materials are a later step.
- **The parts:** receiver, barrel, stock, grip, magazine, sight. That is the grammar of 17.2, without the hand
  guard and the accessories.
- **The frozen measures** are worked out in the rule library from the recipe, never from the form:
  - overall length in mm;
  - weight in g;
  - and four attachment points in mm: the grip hand, the support hand, the butt and the sight line.
- **The form** is made by the generator library, a new project of its own (concept 16.2: "only the client uses
  it"). It has no engine types: it gives vertices, normals and triangles, and the client hands them to Godot's
  `ArrayMesh`.
  - Turning makes the barrel and the sight tube.
  - Extruding a profile makes the receiver, stock, grip and magazine.
  - Edges are rounded in the surface, not in triangles (17.1).
- **The form follows the numbers.** A part's length in the form matches the frozen measure to within 1 mm, and a test
  says so.

## The pull requests, in order (a stack)

The rules of batch 1 hold: a broken link ends the chain, at most 12 pushes a pull request, never a merge.

| # | Pull request | Locked path | Owner's work |
|---|---|---|---|
| 1 | **The carbine's recipe and frozen measures**, in the rule library | none | none |
| 2 | **The generator library and the carbine's form** | none | none |
| 3 | **The sheet drawer**: two sheets and the measures, drawn and compared in CI | `.github/workflows/ci.yml` (yes asked below) | put `recipes/carbine.tsv` on `main` (text below) |
| 4 | **The pictures on the telephone**: CI's comment with the sheets | `.github/workflows/ci.yml` (yes asked below) | read the comment in GitHub's app |
| 5 | **The trial**: candidates, the AI's three piles, the owner's answers | none | answer *refuse* or *go on* on the telephone; put `look/carbine.md` on `main` |
| 6 | **The test bench** in the client | none | play 3 sentences at the computer, then approve the sheets |

### 1. The carbine's recipe and frozen measures

- **In `src/Gametest.Logic`:** a `CarbineRecipe` and its `Measures`.
  - A number outside its range is refused, with its name.
  - Measures come from the recipe alone.
- **Stryker judges it** in the weekly run, like the rules of batch 1.
- **A test reads `recipes/carbine.tsv`,** once the owner has put it on `main`, and checks every recipe in it.
- Nothing to play or look at.

### 2. The generator library and the carbine's form

- **A new project, `src/Gametest.Generators`,** with its own tests.
  - Turning and extruding are written here: they are short, and this library is on the hand-over's list of what is
    ours (section 1, "the generators and grammars").
  - geometry3Sharp is taken finished only if a heavier mesh operation is needed, and none is expected in this batch.
- **The carbine's grammar** puts the parts at the attachment points of pull request 1.
- **Shape tests**, as an alarm only:
  - no hole in a surface;
  - no part floating free;
  - the form's length equals the frozen length within 1 mm.
- Nothing to look at yet.

### 3. The sheet drawer

- **The drawer is a Godot scene,** started headless with `--sheet=carbine`.
  - It reads the owner's `recipes/carbine.tsv` and lays the carbines in a grid: an empty scene, fixed light, a
    fixed camera, every form built on one thread.
  - It writes two images (the silhouette, black on white, and the lit sheet) and a text file of the frozen measures.
- **CI gets a job, `sheets`,** that draws them on GitHub's machines.
  - Each image is compared with its approved baseline once one exists, the same way `frames-compare` does.
  - The measures are compared with `measures/carbine.tsv` exactly, as text.
  - Run 1's sheets and measures go into `approve-candidates`, so the *approve* button can take them: the workflow
    already takes `baselines/` and `measures/`.
- **Four new drill branches,** each a standing fault for the weekly *caught N of N*:
  - `drill/18-longer-form`: the barrel drawn 20 % longer; both carbine sheets red.
  - `drill/19-material`: the material program changed; the lit sheet red, the silhouette green.
  - `drill/20-measure-moved`: an attachment point moved 1 mm; the measures red.
  - `drill/22-five-times`: the same commit's sheets drawn five times; green five times.
- **The `sheets` job reports, and does not yet judge.**
  - Like the scene frames in batch 1, it joins the jobs `judges` needs only once the first sheet is approved, in pull
    request 6.

### 4. The pictures on the telephone

- **CI posts the sheets to the pull request.**
  - It pushes the pull request's sheets to a branch of their own, `review`, which is never merged.
  - It writes them into a comment on the pull request by their `blob/…?raw=true` address, as the owner tried on 16
    December 2026.
- **A picture is made for a telephone:**
  - upright;
  - one carbine beside the approved one, once there is one;
  - the silhouette under the lit;
  - no wider than a telephone shows sharply.
- **The AI's account comments beside CI's,** naming each picture by its letter. It posts no picture of its own
  (drill row 30).
- **This needs two rights in `ci.yml`:**
  - to push to `review`;
  - to comment on the pull request.

  Both apply only to pull requests from branches of this repository, never from forks.

### 5. The trial

- **Six candidate generators.**
  - For each, the AI draws the carbine six ways: different receiver profiles, stock shapes and magazine curves,
    within the same recipe and measures.
  - Drawing happens on the development machine's own graphics with the game's renderer, as 7.3 asks.
- **The AI answers the closed question,** with the owner's look sheet as its only measure, since there is no approved
  sheet yet. For each pair:
  - a winner;
  - the line the loser breaks, with what in the picture shows it;
  - one of the labels *stable*, *turned* or *no visible ground*.

  It has six rounds, and then hands over what it has.
- **The three piles come to the telephone,** in a comment by CI:
  - the short list, three to five;
  - the refused, with their lines;
  - a sample of the refused, always.
- **The owner answers** each with *refuse* or *go on* and one line of why.
  - Each line that no look-sheet line explains becomes a new line in the owner's words.
  - The answers are the first decisions of the bank.
- **The stop rule of 17.2:** if the carbine fails twice, its slots get free ready-made parts (CC0), stretched by the
  recipe's numbers.

### 6. The test bench

- **A new entry in the start menu, "Test bench: carbine".**
  - Sliders for the eight numbers, with the frozen measures shown beside them.
  - A button that shows the owner's locked recipes, the same as the sheet.
  - A button that draws 100 random recipes side by side.
- **The owner plays the sentences below on the target machine.** What was told to *go on* on the telephone is approved
  only here (7.2).
- **After the owner's yes on the bench:**
  - The AI starts *approve* for the sheets and measures, and the owner lets it through.
  - The pull request then moves `sheets` among the jobs `judges` needs.

## The owner's texts, to put on `main` by hand

The pull request each text is needed by is given in brackets. Change any number or word that is not what you mean.

### `recipes/carbine.tsv` (pull request 3)

Every number at both ends with the others at the middle, and four drawn at random. The middle carbine is 86 cm long;
the longest, 94 cm; the shortest, 78 cm.

```
name	barrel_cm	barrel_diameter_mm	receiver_cm	receiver_height_cm	stock_cm	grip_angle_deg	magazine_cm	sight_height_cm	seed
barrel-short	28	21	26	6.5	24	17.5	18	5	1
barrel-long	44	21	26	6.5	24	17.5	18	5	2
barrel-thin	36	16	26	6.5	24	17.5	18	5	3
barrel-thick	36	26	26	6.5	24	17.5	18	5	4
receiver-short	36	21	22	6.5	24	17.5	18	5	5
receiver-long	36	21	30	6.5	24	17.5	18	5	6
receiver-low	36	21	26	5	24	17.5	18	5	7
receiver-high	36	21	26	8	24	17.5	18	5	8
stock-short	36	21	26	6.5	20	17.5	18	5	9
stock-long	36	21	26	6.5	28	17.5	18	5	10
grip-upright	36	21	26	6.5	24	10	18	5	11
grip-raked	36	21	26	6.5	24	25	18	5	12
magazine-short	36	21	26	6.5	24	17.5	12	5	13
magazine-long	36	21	26	6.5	24	17.5	24	5	14
sight-low	36	21	26	6.5	24	17.5	18	3	15
sight-high	36	21	26	6.5	24	17.5	18	7	16
random-1	34	24.5	24	5	22.5	16.5	17.5	6	17
random-2	32	20	29	7.5	26.5	10.5	15.5	3.5	18
random-3	43.5	19	24	7.5	24.5	13	18.5	3.5	19
random-4	28.5	22	29.5	7	23	14.5	19	7	20
```

The columns are separated by tabs. If GitHub's page turns them into spaces, write that in a comment, and the drawer
will read both.

### `look/carbine.md` (pull request 5)

The questions the AI's eye answers, one at a time, yes or no, from a picture:

```
# Look sheet: carbine

1. Does the silhouette read as a carbine at a glance: a long gun with a stock, a grip and a magazine?
2. Does every part touch the part it is attached to, with nothing floating free?
3. Is the barrel straight and in line with the receiver?
4. Is any part thinner than it could be made?
5. Is any edge sharp?
6. Could a hand hold the grip, below and behind the receiver, in front of the stock?
7. Is any part out of proportion to the others, such as a magazine longer than the stock?
8. Is the surface plain and true: no glow, no decoration, no pattern?
```

### `sentences/carbine-bench.feature` (pull request 6)

```
Feature: The carbine on the test bench

  Scenario: A slider moves one part
    Given the test bench with the carbine, all sliders at the middle
    When I drag "barrel length" from its shortest to its longest
    Then only the barrel grows, and the overall length beside it goes from 78 to 94 cm

  Scenario: The locked recipes are the ones on the telephone
    Given the test bench with the carbine
    When I press "Sheet"
    Then I see the same twenty carbines as on the sheet in the pull request's comment, in the same order

  Scenario: A hundred at random
    Given the test bench with the carbine
    When I press "Random"
    Then a hundred carbines stand side by side within five seconds, and none has a part floating free
```

## How the owner works through the batch

- **On the telephone, during the day:**
  - put the three texts on `main` when the pull request that needs each one comes up (the daily report says when);
  - read the sheet comments;
  - answer the trial's three piles.
- **At the computer, once, about 20 minutes:** `play` pull request 6, the three sentences, and then let the *approve*
  run through.
- **Merge from the bottom up,** after batch 1's stack is merged.

## The owner's yes, asked for

1. This batch, the carbine first, and its order.
2. The three texts, as they stand or changed, put on `main` by the owner when asked.
3. **`.github/workflows/ci.yml`**, three changes:
   - the job `sheets` (pull request 3);
   - the rights to push to `review` and to comment, for this repository's own pull requests (pull request 4);
   - `sheets` among the jobs `judges` needs, after the first sheet is approved (pull request 6).
4. **New drill branches:** `drill/18-longer-form`, `drill/19-material`, `drill/20-measure-moved` and
   `drill/22-five-times`, with their lines in `tools/standing-faults.txt`.
5. **A new branch, `review`,** that CI writes the pictures to and that is never merged.

## What is not in this batch

- Materials beyond steel and polymer.
- The maker's mark.
- Levels of detail.
- Hands holding the carbine (IK).
- Other weapon types.
- The sifting scripts and the blind judge (later steps of section 4).
- The proportions table.
- The suit.

The carbine is not yet held or fired in the game: the aimed shot of batch 1 stays a weapon without a form.

# The Quiet Screen Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The interface's style is locked and shown on the test bench (part 1), and then the silo's wall of text becomes one card (part 2), so that a person who has never played can open the silo without help.

**Architecture:** What is to be shown is worked out in the rule library, without the engine, from the state the client already has: a short list of items with a kind, words and a place. The client draws the items with one style file and nothing else. The numbers in `thresholds/gui.json` are asked of every state by ordinary tests, and of the drawn picture by a check on the bench.

**Tech Stack:** .NET 10 strict build, xUnit, Godot 4.7.1 .NET, Forward+. Typeface: Barlow Semi Condensed 500 and 600 (SIL Open Font License), put in the repository with its licence.

**Spec:** `docs/superpowers/specs/2026-12-22-quiet-screen-design.md`; `docs/game-concept.md` 2 (keyboard and gamepad on equal terms), 3.1 (an assessment, not five gauges), 3.2 (one interface to learn), 3.7 (eight abilities), 3.8 (steps, times and prices shown before the choice).

## Global Constraints

- The eight rules of the spec. White, dimmed white, orange and the darkening are the only colours; one typeface in two weights.
- The numbers, until the owner writes them in `thresholds/gui.json`: at most 3 things at once; a card at most 30 words the first three times and 12 after; at most 8 % and 4 % of the screen covered; resting marks at most 0.3 %; at most 15 % while Alt is held; text at least 22 pixels high at 1920 x 1080; contrast at least 4.5 to 1 against sand at noon, sky and dusk; 0.2 s to come and go.
- No game rule changes. Prices, times and distances are read from where they are now and never written again.
- Part 1 changes nothing in the match. Part 2 waits until #120, #119 and #126 are merged.
- Locked paths (`look/`, `thresholds/`, `baselines/`, `sentences/`, `.github/`) are written by the owner's hand; the text is given to them.
- No underscores in test names, no float `==`, 0 warnings.

**Stop and tell the owner if:** the words that a new player needs do not fit in 30; or the contrast cannot be held without a box behind the text.

## Review Focus

1. Two things that want the same place at once: a countdown while a buoy hears the player and the bag is open.
2. Alt held while windows are changed, while the match ends or while keys 1 to 8 are pressed.
3. Long words, and numbers with four digits, at 1152 x 648 and at 150 % scaling.
4. What a player has learned: kept between starts, one for each player, and safe if the file is broken.
5. Something said only by colour.

---

## Part 1: the style and its locks, on the bench (a draft; may be built while the queue is played)

### Task 1: What is shown, worked out without the engine

**Files:** Create `src/Gametest.Rules/Gui/GuiItem.cs`, `GuiNow.cs`, `GuiWords.cs`, `Learned.cs`, `GuiLimits.cs`; test `tests/Gametest.Rules.Tests/Gui/`.

**Interfaces — produces:** `GuiItem(GuiKind Kind, GuiPlace Place, string Key, string Title, IReadOnlyList<string> Facts, string? Why, float? Progress)`; `GuiNow.Of(GuiState state, Learned learned, bool more) : IReadOnlyList<GuiItem>`; `Learned.Times(string kind)`, `Learned.With(string kind)`, read and written as text; `GuiLimits.Read(string json)`.

- [x] Failing tests: empty hands and nothing near give no item; something in hand gives the resting dots and nothing else; a silo in reach gives one card; a countdown takes the card's place and names the key that answers; never more than three things, whatever is true at once, and the least important one waits; the fourth time a kind is shown it has no *why*, and it has it again with `more`; every state in the list of states keeps the word limits; a broken file of what is learned reads as nothing learned.
- [x] Implement. Commit.

### Task 2: One style, one view

**Files:** Create `client/Gui/GuiStyle.cs`, `client/Gui/GuiView.cs`, `client/fonts/` with the licence; test `tests/Gametest.Rules.Tests/Gui/OneStyleTests.cs`.

**Interfaces — consumes:** `GuiItem`. **Produces:** `GuiView.Show(IReadOnlyList<GuiItem>)`.

- [x] Failing test: no file under `client/Gui/` but `GuiStyle.cs` holds a colour, a font size or a typeface. (Today's lines in `Match.cs` are listed as exceptions, and the list may only get shorter.)
- [x] The view: card, line of progress, edge notice, target and lock, dots, unfolded row, bag. The darkening is a soft gradient. Coming and going take 0.2 s. Commit.

### Task 3: The bench's page and the measuring

**Files:** Create `client/Gui/GuiBench.cs`; modify `client/Bench.cs`.

- [x] A button **Interface**: twelve states over three backdrops (sand at noon, sky, dusk), a switch *first times / known*, and Alt. The list of states: empty hands; carbine at rest; heard by the buoy; a thing to pick up; the wrong tool in hand; the silo's lock; working; the lock counts; the lift needs a second hand; combat; the bag; Alt held in combat.
- [x] `--gui-check` prints for each state: things, words, covered share, smallest text, least contrast, and *ok* or what breaks which number; exit 1 when one is broken. Covered is what darkens or hides a pixel by a quarter or more. Contrast is measured in the drawn picture.
- [x] Looked at, at three window sizes, at least three times; a fresh eye says of six states what one can do and why. Commit. Draft.

**The owner then:** looks on their own machine; writes `look/gui.md` and `thresholds/gui.json` from the drafts below; and approves the stills. The step in `.github/` that draws and compares the stills is given as text, since the AI may not change that folder.

## Part 2: the card at the silo (after the queue)

### Task 4: E at the silo
- [x] The match gives `GuiState` from what it knows (`GuiMatch`, from `ClientSees`); the card, the countdown, the steps, the words of the moment and the dots take the place of the old lines, which F3 brings back whole. E works, held; the wheel chooses the way at the silo; 1 and 2 are the abilities. The old keys go on working beside them (ruled 23 December 2026, instead of a preset's `oldLines`).
- [x] Rehearsed with two real clients, one person and one keyboard: with E, the wheel and 1 alone, and with the old keys and F3.
- [ ] Sentences drafted, each playable by one person.

### Task 5: The test that counts
- [ ] A preset where a new person starts 30 m from the silo with both tools in the bag. The owner watches and helps with nothing, and writes down where it stops, in the form below. What stopped is mended, and a second new person tries.

```
Date, and how much the person plays otherwise: …
Got the silo open without help: yes / no, after … minutes
Stopped at, and what they said: …
Did they find Alt by themselves: yes / no
Something they thought was in the way: …
```

## Later, each a plan of its own
The bag and the last keys (G, R, U, L, C); combat and the places 3 to 8; the gamepad.

## Drafts for the owner's locked files

`look/gui.md`:

```
# Look sheet: the interface

1. Is there anything on the screen that can be seen on the thing itself?
2. Is there anything on the screen that is not needed right now?
3. Does everything that rests leave a mark, and does Alt show more about all of it?
4. Is there more than one card, or more than three things in all?
5. Is orange used for anything but "do this now"?
6. Is anything in another place than last time?
7. Is there a box, a frame, a glow or a pattern?
8. Is anything said by colour alone?
9. Would somebody who has never played understand what to do, and why?
```

`thresholds/gui.json`:

```json
{
  "thingsAtMost": 3,
  "cardWordsFirstTimesAtMost": 30,
  "cardWordsKnownAtMost": 12,
  "coveredFirstTimesAtMostPercent": 8,
  "coveredKnownAtMostPercent": 4,
  "restingMarksAtMostPercent": 0.3,
  "coveredWithAltAtMostPercent": 15,
  "textAtLeastPixels": 22,
  "contrastAtLeast": 4.5,
  "comeAndGoAtMostSeconds": 0.2,
  "firstTimes": 3
}
```

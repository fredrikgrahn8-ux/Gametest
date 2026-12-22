# Batch 26: the seventeen places (C9) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A character has the seventeen places of concept 7.3 (eight armour parts, four layers and carriers, two
modules, three places in the hands) as a rule the cell server keeps, and two plain boxes to put in them: a **test
tool**, which goes in the hand, and a **test suit**, which is worn. The owner takes the test tool from the backpack
into the hand, and it takes a few seconds.

**Architecture:**
- **What exists today.** A thing is a `CrateRecipe` whose kind (`ThingKind`: crate, pack, cassette) is told by
  `CellThings.KindOf` from the recipe. The cell keeps each member's carried ids (`Member.Carried`); the ledger books
  each change of owner (`crate-<id>` held by `player:<id>`); `Backpack.Fits` checks 30 kg and 65 l against everything
  carried; `Cell.CarriedG` gives the load that slows and is heard (batch 21). A `BackpackNow` tells the client what it
  carries, its charges and the lamp's cell. The hand-over and the save carry the ids in `HandOver.Carried`. There are
  no places: everything carried is "in the backpack".
- **PR 26.1, the rule and the boxes (server).** A pure `GearPlaces` (new, `Gametest.Logic.Things`) names the seventeen
  places, their four groups, which kind goes where, and how long a move takes. Two new kinds, `Tool` and `Suit`, with
  fixed recipes in `GearThings`; presets name them `"tool"` and `"suit"`. A pure per-player `Gear` holds which carried
  thing is in which place and the one move under way. The cell gives each member a `Gear`; a new client message
  `PlaceThing(thing, place)` starts a move, which ends after its seconds on the server's turns; `BackpackNow` gains
  each carried thing's place and the move under way; the hand-over and the save carry the places. Placing changes no
  owner, so nothing is booked. The wire goes to version 15. A preset, `gear-valley`, lays the two boxes by the first
  window.
- **PR 26.2, the hands and the backpack on screen (client).** Pure words in a new `GearText` (the hands line, the worn
  line, the backpack's contents, the move with its seconds left) and two picks in `ThingPick`; the client gets the
  actions `hand` (H) and `wear` (U) and four HUD lines, hidden while nothing is carried, so the two-close frames do not
  change.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit, Stryker.NET. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`), section "Batch 26: the
seventeen places (C9)", and its "What the owner is asked" answers 2, 3 and 5 (first figures in one labelled table; the
test tool and test suit as plain boxes with no look and no approve; no locked path), approved by the owner on
20 December 2026. Also `docs/steps.md` C9 ("I take a tool in hand from the backpack in a few seconds"; 7.3), concept
7.3 "Seventeen slots" (the table of places; "Swapping takes a couple of seconds"; "What you are wearing stays on you
… The contents of the backpack and the harness are left lying"), 7.5 (a borrowed set: suit, weapon, tool), and batch 23's
plan, Ruling 1 (the lamp was to move into the hands in batch 26; see Ruling 9 and question 1).

## Global Constraints

- **Branches.** PR 26.1 = Tasks 1–4 on `batch26/pr1-seventeen-places`, stacked on `batch25/pr2-measure5` (PR #97),
  **not** on `batch25/pr3-claim-in-transit` (a leaf). PR 26.2 = Tasks 5–6 on `batch26/pr2-hands`, stacked on PR 26.1.
- **Each PR stands on its own and keeps the bot check green**, small and full form, with every line of batch 25.2
  unchanged (the bots never place anything; the bot presets are not touched).
- **The seventeen places** (`GearPlace : byte`; 0 is "in the backpack", not a place), in the order of 7.3's table:

  | Group (`GearGroup`) | Places (value) |
  |---|---|
  | `Armour` (0), eight | `Helmet` 1, `ShoulderGuards` 2, `ChestPlate` 3, `ArmGuards` 4, `Gloves` 5, `LegGuards` 6, `Boots` 7, `Belt` 8 |
  | `LayersAndCarriers` (1), four | `Undersuit` 9, `Cloak` 10, `Harness` 11, `Backpack` 12 |
  | `Modules` (2), two | `SuitModule1` 13, `SuitModule2` 14 |
  | `Hands` (3), three | `MainWeapon` 15, `Sidearm` 16, `Tool` 17 |

  Their words on screen (Task 5): helmet, shoulder guards, chest plate, arm guards, gloves, leg guards, boots, belt,
  undersuit, cloak, harness, backpack, suit module 1, suit module 2, main weapon, sidearm, tool.
- **The AI's first figures, one table** (labelled as the AI's first of 20 December 2026 in code, in the PR bodies and in
  the report; the owner changes them by playing):

  | Figure | Value |
  |---|---|
  | The test tool's recipe (width, depth, height, wall mm, kg/m3, seed) | 400, 200, 150, 10, 800, 5: 2486 g, 12 000 ml, 800 cm2 ("test tool, 2.5 kg") |
  | The test suit's recipe | 500, 300, 300, 20, 600, 6: 8342 g, 45 000 ml, 1500 cm2 ("test suit, 8.3 kg") |
  | Where each goes | the test tool: `Tool` only; the test suit: `ChestPlate` only; a crate, pack or cassette: no place (the backpack only) |
  | Into or out of a hand | 3 s (`GearPlaces.HandSeconds`), 30 server turns |
  | Into or out of any other place | 10 s (`GearPlaces.WornSeconds`), 100 server turns |
  | Moves at a time | one per player; a second is refused `Busy` until the first ends |
  | While a move is under way | walking, running and everything else go on; the thing counts as where it was until the move ends |
  | Weight | everything carried, placed or not, is load (batch 21's table unchanged); the backpack's 30 kg and 65 l count only what is in it |

- **The wire, version 14 → 15** (`Protocol.Version`):
  - New client message `PlaceThing([Key(0)] int ThingId, [Key(1)] byte Place) : IMessage`, union tag 21, reliable.
    `Place` 0 means "into the backpack"; `ThingId` 0 with a place means "the first thing in the backpack that goes there".
  - `BackpackNow` gains `[Key(4)] byte[]? Places = null` (each carried entry's place, parallel to `Carried`; null or
    short reads 0), `[Key(5)] int MovingThingId = 0`, `[Key(6)] byte MovingTo = 0`, `[Key(7)] int MovingTurnsLeft = 0`.
  - `ThingRefusal` gains `DoesNotGoThere = 7`, `PlaceTaken = 8`, `Busy = 9`, `NothingGoesThere = 10`.
  - Internal: `HandOver` gains `[Key(12)] byte[] Places` (init property like `Carried`, null reads `[]`): empty or as
    long as `Carried`, each value 0–17, no non-zero value twice; `Equals` compares it in order. The save stores the
    `HandOver` bytes, so the save needs no other change.
- **The cell server's log line** when a move ends, exactly: `gear: player <id> put thing <t> in place <p>`, with the
  place's number, 0 for the backpack (the words of the places are the client's).
- **The input actions** (PR 26.2): `hand`: key H (`physical_keycode` 72) and pad `button_index` 0; `wear`: key U
  (`physical_keycode` 85) and pad `button_index` 8. Keys in use today: W A S D C E G R L 1, Shift, Ctrl, Tab, F1,
  Escape; pad buttons in use: 1–7, 9–14. The input map is not a locked path.
- **Unchanged:** the two-close frames (nothing carried, so every new line stays hidden); every committed preset; the
  bot check's lines, floors and standing faults; the lamp (Ruling 9); the ledger (placing books nothing); `ThingsNear`;
  batch 21's load table.
- **Every build and test:** TDD; no `==` on floats in tests; no `System.Random`; no underscores in test names; strict
  build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
  -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true` with 0 warnings; coverage ≥ 80 %; Stryker
  ≥ 80 % on the changed `Gametest.Logic` files (`Things/GearPlaces.cs`, `Things/Gear.cs`, `Things/GearThings.cs`,
  `Things/CellThings.cs`, `Things/Lamp.cs`; the enums have no mutants), with a temporary config whose `mutate` is
  limited to them (never committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. If one must be, the PR stops and asks. Never `git add -A`;
  every commit names its paths.
- **Every PR body** starts with `## What the owner plays, and answers` (numbered Given/When/Then sentences and a fenced
  reply form). The sentences are below each PR.

## Review Focus

1. **A tool or a suit is not a cell.** Today "not a crate" means "a cell" in seven places (`Lamp.DrawFrom`,
   `BackpackText.Charges` and `.Lamp`, `Cell.Release`, `Cell.Adopt`, `Cell.TakeThings`, `BotTally`'s cell at the
   place); each becomes `CellThings.IsCell(kind)`. A test tool carried before a cell never lights the lamp, never shows
   a charge, and is never booked a charge (Task 1, `ALampNeverDrawsFromAToolOrASuit`; Task 2,
   `AToolIsNotACellOnTheChargeLine`).
2. **The backpack counts only what is in it; the load counts everything.** A worn suit frees 45 l of the backpack but
   still slows and is heard; putting it back into a backpack that has filled meanwhile is refused `TooBig`, and a
   thing on its way back already counts in the backpack (Task 4, `AWornSuitLeavesTheBackpackButStillWeighs`,
   `PuttingBackIntoAFullBackpackIsRefused`).
3. **A thing that leaves the player leaves its place and its move**: put down, given, or missing from the ledger's
   answer (Task 4, `AThingPutDownFromTheHandLeavesTheHand`, `ALedgerAnswerWithoutTheThingEmptiesItsPlace`).
4. **Places survive a hand-over and a save; a move under way does not** — the thing is where it was before the move
   (Task 3, the codec; Task 4, `PlacesGoWithAHandOver`, `AMoveUnderWayIsDroppedAtAHandOver`,
   `PlacesComeBackFromASave`).
5. **A client's bad request is a refusal, never a throw in the cell server**: place 18 or 255, a thing not carried, a
   pending thing, thing 0 with nothing that goes there, a second press while busy, a full place (Task 4,
   `EveryBadRequestIsARefusalWithABackpack`).

## Rulings (the AI's, recorded for the owner's morning report)

1. **Placing a thing changes no owner, so nothing is booked.** The ledger knows who holds a thing (16.9, rule 11); a
   place is the cell server's state of a player, carried like the position in the hand-over and the save. *If wrong*
   (a place should be in the ledger): an asset per place; nothing in this batch needs it.
2. **The test suit is one box worn in the chest plate place.** 7.3's "suit" is the eight armour parts; one box per
   part, or one box filling all eight, is a larger rule (and "a whole suit seals" comes much later). *If wrong:*
   `GearPlaces.PlacesFor(Suit)` and, for a box over eight places, `Gear` holding one thing in several places
   (question 2).
3. **The test tool goes in the `Tool` place only**, never the main weapon or sidearm, and cells go in no place (not the
   belt). The `Backpack` place is the backpack of batch 20, built into every player; nothing is put there in this batch.
   *If wrong:* one line each in `GearPlaces.PlacesFor`.
4. **A move takes 3 s into or out of a hand and 10 s into or out of any other place, on the server's turns,** and the
   thing counts as where it was until the move ends. 7.3 says a sidearm swap "takes a couple of seconds"; the owner's
   sentence says "a few seconds". *If wrong:* two figures.
5. **One move at a time; walking does not stop it; there is no cancel.** A second request while one is under way is
   refused `Busy`. A put-down or gift of the moving thing ends the move (the thing is gone). *If wrong* (walking should
   stop a move, or a press should cancel it): one check in `Cell.FinishMoves`, or a `Gear.Cancel` on a repeated press.
6. **The backpack's limits count only the backpack; the load counts everything carried.** A worn suit is not in the
   backpack but is still on the player. A thing on its way into the backpack counts there from the start of the move,
   so a pick-up meanwhile cannot overfill it. *If wrong* (worn things should still count in the backpack): `FitFor`
   counts all carried again; one line.
7. **A placed thing may be put down or given straight from its place**; it leaves the place. Asking to "take it off
   first" adds a refusal and a press for nothing the owner has asked for. *If wrong:* `TryPutDown` and `TryGive` refuse
   a placed thing with a new `InPlace` refusal.
8. **A move under way is dropped at a hand-over, a save and a take-up**; the places are kept. The new server would
   otherwise need the move's end turn in its own turns. A player crossing a border in the middle of the 3 s presses H
   again. *If wrong:* `HandOver` gains the move and its seconds left.
9. **The lamp stays every player's own, as batch 23 built it.** Batch 23's Ruling 1 said the lamp would move into the
   hands here; doing so changes the lamp bots of the bot check and batch 23's sentences, and the test tool gets its
   abilities only in batch 30 (D5). The test tool in this batch does nothing but be held. *If wrong:* question 1.
10. **Others do not see what is held or worn.** Rule 4: no look before a trial; `Other` is not changed. *If wrong:* one
    field in `Other` and one wire version.
11. **The HUD lines show only while something is carried**, as the backpack line does, so the two-close frames stay
    byte-identical and nothing needs approve. *If wrong* (the hands should always show): an approve of the two-close
    frames.
12. **H takes the first test tool in the backpack into the tool hand, or puts the tool in hand back; U puts on the
    first thing that goes in the chest plate, or takes off the first worn thing.** Only the test suit is worn today, so
    U names the chest plate. Batch 32 (D7) swaps one tool for another in one press; this batch only takes into an empty
    hand. *If wrong:* `ThingPick.ForHand` / `ForWear`.
13. **The kind is still told from the recipe** (`CellThings.KindOf`), as for the cells; the test tool and test suit have
    fixed recipes with their own seeds (5 and 6). *If wrong:* a kind on the wire.
14. **No bot uses the places.** The hand-over and save of places are unit-tested (Task 4) and the controller checks a
    border crossing with the tool in hand by hand (PR 26.2); a bot line would add a figure the owner has not asked for.
    *If wrong:* a bot that takes its crate's tool in hand, and a line counting places kept across hand-overs.

---

## PR 26.1: the seventeen places and two boxes to put in them (`batch26/pr1-seventeen-places`)

### Task 1: the seventeen places as a rule, and the two kinds (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Things/GearPlace.cs` (`GearPlace`, `GearGroup`), `src/Gametest.Logic/Things/GearPlaces.cs`,
  `src/Gametest.Logic/Things/GearThings.cs`
- Modify: `src/Gametest.Logic/Things/ThingKind.cs` (`Tool = 3`, `Suit = 4`), `src/Gametest.Logic/Things/CellThings.cs`
  (`KindOf`, `CapacityWh`, `IsCell`), `src/Gametest.Logic/Things/Lamp.cs` (`DrawFrom` uses `IsCell`)
- Test: create `tests/Gametest.Logic.Tests/Things/GearPlacesTests.cs`, `GearThingsTests.cs`; modify
  `CellThingsTests.cs`, `LampTests.cs`

**Interfaces:**
- Produces:
  - `public enum GearPlace : byte` with `None = 0` and the seventeen values of the Global Constraints.
  - `public enum GearGroup : byte { Armour = 0, LayersAndCarriers = 1, Modules = 2, Hands = 3 }`.
  - `public static class GearPlaces`:
    - `public const int Count = 17;` `public const int HandSeconds = 3;` `public const int WornSeconds = 10;`
    - `public static IReadOnlyList<GearPlace> All { get; }` — the seventeen, in value order.
    - `public static bool IsPlace(byte value)` — 1 to 17.
    - `public static GearGroup GroupOf(GearPlace place)` — 1–8, 9–12, 13–14, 15–17; `None` or above 17 throws
      `ArgumentOutOfRangeException`.
    - `public static IReadOnlyList<GearPlace> In(GearGroup group)`.
    - `public static IReadOnlyList<GearPlace> PlacesFor(ThingKind kind)` — `Tool` → [`Tool`]; `Suit` → [`ChestPlate`];
      the rest → [].
    - `public static bool Goes(ThingKind kind, GearPlace place)`.
    - `public static int MoveSeconds(GearPlace from, GearPlace to)` — `HandSeconds` when either is in `Hands`, else
      `WornSeconds`; both `None` throws `ArgumentException`.
  - `public static class GearThings { public static CrateRecipe TestTool { get; } = new(400, 200, 150, 10, 800, 5);
    public static CrateRecipe TestSuit { get; } = new(500, 300, 300, 20, 600, 6); }` with the figures table in its doc.
  - `CellThings.KindOf` returns `Tool` / `Suit` for those recipes; `CapacityWh` is 0 for both;
    `public static bool IsCell(ThingKind kind)` — `Pack` or `Cassette`.

- [ ] **Step 1: Write the failing tests.**
  - `GearPlacesTests`:
    - `ThereAreSeventeenPlacesInFourGroups`: `All.Count` 17 and `Count` 17; `In(Armour).Count` 8,
      `In(LayersAndCarriers).Count` 4, `In(Modules).Count` 2, `In(Hands).Count` 3; the four together equal `All`.
    - `ThePlacesKeepTheConceptsOrder`: `All[0]` `Helmet` (1), `All[7]` `Belt` (8), `All[11]` `Backpack` (12),
      `All[16]` `Tool` (17); `GroupOf(Belt)` `Armour`, `GroupOf(Undersuit)` `LayersAndCarriers`, `GroupOf(SuitModule2)`
      `Modules`, `GroupOf(MainWeapon)` `Hands`.
    - `NoneIsNotAPlace`: `IsPlace(0)` and `IsPlace(18)` false, `IsPlace(1)` and `IsPlace(17)` true; `GroupOf(None)` and
      `GroupOf((GearPlace)18)` throw `ArgumentOutOfRangeException`.
    - `TheTestToolGoesInTheToolHandOnly`: `PlacesFor(Tool)` is [`Tool`]; `Goes(Tool, MainWeapon)`, `Goes(Tool, Sidearm)`
      false.
    - `TheTestSuitGoesInTheChestPlateOnly`: `PlacesFor(Suit)` is [`ChestPlate`].
    - `CratesAndCellsGoNowhere`: `PlacesFor` of `Crate`, `Pack`, `Cassette` is empty; `Goes(Pack, Belt)` false.
    - `AHandMoveTakesThreeSecondsAndAnyOtherTen`: `MoveSeconds(None, Tool)` 3, `MoveSeconds(Tool, None)` 3,
      `MoveSeconds(None, ChestPlate)` 10, `MoveSeconds(ChestPlate, None)` 10; `MoveSeconds(None, None)` throws.
  - `GearThingsTests`: `CrateMeasures.Of(TestTool)` is (400, 200, 150, 2486, 12000, 800); `Of(TestSuit)` is
    (500, 300, 300, 8342, 45000, 1500); `Backpack.Fits([tool], suit)` is `Fits` (57 l); the two recipes differ from
    `CrateRecipe.First`, `Heavy`, `CellThings.Pack` and `Cassette`.
  - `CellThingsTests`: `KindOf(TestTool)` `Tool`, `KindOf(TestSuit)` `Suit`; `CapacityWh` 0 for both; `IsCell` true for
    `Pack` and `Cassette` only.
  - `LampTests.ALampNeverDrawsFromAToolOrASuit`: `DrawFrom([(1, Tool, 5), (2, Suit, 5), (3, Pack, 30)])` is 3;
    `DrawFrom([(1, Tool, 5)])` is 0.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~GearPlaces|FullyQualifiedName~GearThings|FullyQualifiedName~CellThings|FullyQualifiedName~Lamp"`
  — fails to compile on the new names.
- [ ] **Step 3: Implement** the signatures above.
- [ ] **Step 4: Run the Logic tests, the strict build, and Stryker** on the five Logic files (temporary config).
  Expected: green, 0 warnings, ≥ 80 %.
- [ ] **Step 5: Commit** "The seventeen places of 7.3 as a rule, and a test tool and a test suit as kinds of thing".

### Task 2: one player's places and its move (pure, Logic); the boxes in the rules

**Files:**
- Create: `src/Gametest.Logic/Things/Gear.cs` (`Gear`, `GearMove`, `GearRefusal`), `cluster/presets/gear-valley.json`
- Modify: `src/Gametest.Rules/CrateLook.cs` (`Name`), `src/Gametest.Rules/Preset.cs` (`"tool"`, `"suit"`),
  `src/Gametest.Rules/BackpackText.cs` (`IsCell` in `Charges` and `Lamp`), `src/Gametest.Rules/BotCheck/BotTally.cs`
  (`IsCell`)
- Test: create `tests/Gametest.Logic.Tests/Things/GearTests.cs`, `tests/Gametest.Rules.Tests/GearValleyPresetTests.cs`
  (loads the file as `LampValleyPresetTests` does); modify `CrateLookTests.cs`, `PresetTests.cs`, `BackpackTextTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces:
  - `public readonly record struct GearMove(int Thing, GearPlace From, GearPlace To, uint DoneAt);`
  - `public enum GearRefusal : byte { None = 0, DoesNotGoThere = 1, PlaceTaken = 2, Busy = 3 }`.
  - `public sealed class Gear` (single-threaded, one per member):
    - `public GearPlace PlaceOf(int thing)` — `None` for a thing in no place; `public int In(GearPlace place)` — 0 when
      empty.
    - `public GearMove? Moving { get; }`
    - `public IReadOnlyList<(int Thing, GearPlace Place)> Placed { get; }` — in place order.
    - `public GearRefusal Start(int thing, ThingKind kind, GearPlace to, uint turn, int turnsPerSecond)` — in this
      order: `Busy` when a move is under way; `None` and no move when `to` is where the thing is; `DoesNotGoThere` when
      `to` is a place and `!GearPlaces.Goes(kind, to)`; `PlaceTaken` when `In(to)` is another thing; else `Moving` =
      `(thing, PlaceOf(thing), to, turn + MoveSeconds(from, to) × turnsPerSecond)` and `None`. A thing below 1, or `to`
      neither `None` nor a place, throws `ArgumentOutOfRangeException`.
    - `public GearMove? Finish(uint turn)` — when a move is under way and `turn >= DoneAt`, applies it (the old place
      emptied, the new one filled unless `None`), clears `Moving` and returns it; else null.
    - `public void Forget(int thing)` — empties its place and drops a move of it.
    - `public void Cancel()` — drops the move.
    - `public bool Set(int thing, ThingKind kind, GearPlace place)` — at once, for a hand-over or a save: true when
      placed; false, and the thing in no place, when it does not go there or the place holds another.
  - `CrateLook.Name`: `Tool` → `test tool`, `Suit` → `test suit` (so `Label(TestTool)` is `test tool, 2.5 kg`).
  - `Preset`: recipe `"tool"` → `GearThings.TestTool`, `"suit"` → `GearThings.TestSuit`; the refusal text ends "it can
    be first, heavy, pack, cassette, tool or suit."; a `chargeWh` on either is refused as on a crate.
  - `cluster/presets/gear-valley.json`: name `gear-valley`, seed 1, clock `10:00` fixed, weather clear not turning;
    places (−110 000, 0) and (−110 000, 200), heading −9000; things `{ "xCm": -110100, "zCm": 0, "recipe": "tool" }`
    (1 m ahead of the first window) and `{ "xCm": -109850, "zCm": 0, "recipe": "suit" }` (1.5 m behind it); one
    checkpoint `{ "frame": 120, "name": "gear-valley" }`.

- [ ] **Step 1: Write the failing tests.**
  - `GearTests` (`turnsPerSecond` 10 throughout):
    - `TakingAToolInHandTakesThirtyTurns`: `Start(5, Tool, Tool, 100, 10)` is `None`, `Moving` is (5, None, Tool, 130);
      `Finish(129)` null and `PlaceOf(5)` `None`; `Finish(130)` returns the move, `PlaceOf(5)` `Tool`, `In(Tool)` 5,
      `Moving` null.
    - `PuttingItBackTakesThirtyTurnsToo`: from the tool in hand, `Start(5, Tool, None, 200, 10)` → `DoneAt` 230; after
      `Finish(230)`, `PlaceOf(5)` `None` and `In(Tool)` 0.
    - `PuttingOnTheSuitTakesAHundredTurns`: `Start(6, Suit, ChestPlate, 0, 10)` → `DoneAt` 100.
    - `ASecondMoveIsBusy`: during the tool's move, `Start(6, Suit, ChestPlate, 101, 10)` is `Busy`, and so is a second
      `Start(5, Tool, Tool, …)`.
    - `AThingGoesOnlyWhereItsKindGoes`: `Start(5, Tool, MainWeapon, 0, 10)` and `Start(7, Crate, Belt, 0, 10)` are
      `DoesNotGoThere`; no move is under way after either.
    - `AFullPlaceIsTaken`: tool 5 in hand by `Set`; `Start(8, Tool, Tool, 0, 10)` is `PlaceTaken`.
    - `WhereItAlreadyIsIsNoMove`: `Start(5, Tool, None, 0, 10)` for a thing in no place is `None` with `Moving` null.
    - `ForgettingAThingEmptiesItsPlaceAndItsMove`: tool 5 in hand, suit 6 moving; `Forget(6)` drops the move;
      `Forget(5)` empties `Tool`.
    - `SetRefusesWhatDoesNotGoOrFit`: `Set(5, Tool, Tool)` true; `Set(8, Tool, Tool)` false and `PlaceOf(8)` `None`;
      `Set(7, Crate, Belt)` false.
    - `PlacedIsInPlaceOrder`: suit 6 in `ChestPlate` and tool 5 in `Tool` give [(6, ChestPlate), (5, Tool)].
    - `BadArgumentsThrow`: thing 0, `(GearPlace)18`.
  - `CrateLookTests`: `Label(GearThings.TestTool)` is `test tool, 2.5 kg`; `Label(GearThings.TestSuit)` is
    `test suit, 8.3 kg`.
  - `PresetTests`: `"tool"` and `"suit"` parse to the two recipes with no charge; `"suit"` with `chargeWh` 5 throws
    `InvalidDataException`; `"spade"` throws with the new text.
  - `BackpackTextTests.AToolIsNotACellOnTheChargeLine`: `Charges([TestTool, Pack], [0, 500])` is
    `cells: cell pack 0.50 of 1 kWh`; `Lamp(true, 0, [(1, TestTool)], [0])` is `lamp: out, no cell carried`.
  - `GearValleyPresetTests`: the name and places facing west; thing 1 `TestTool`, thing 2 `TestSuit`, `Charges` empty;
    from place 1 thing 1 is nearest within reach (100 cm) and thing 2 within reach (150 cm); from place 2 neither (224
    and 250 cm); the fixed 10:00 and clear weather that does not turn.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter FullyQualifiedName~Gear`
  and `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~CrateLook|FullyQualifiedName~Preset|FullyQualifiedName~BackpackText"`.
- [ ] **Step 3: Implement**, and add the preset file.
- [ ] **Step 4: Run all test projects, the strict build, and Stryker on `Gear.cs`.** Expected: green, 0 warnings, ≥ 80 %.
- [ ] **Step 5: Commit** "A player's places and its one move, and the test tool and test suit in the rules and a preset".

### Task 3: the wire, version 15

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 15, `PlaceThing`, union tag 21, `BackpackNow` keys 4–7,
  `ThingRefusal` 7–10), `src/Gametest.Rules/Protocol/Internal.cs` (`HandOver.Places`)
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`

**Interfaces:**
- Produces: exactly the wire of the Global Constraints. `HandOver`'s constructor gains `byte[]? Places = null` after
  `DrawnWh`; `GetHashCode` takes its length with the other lengths.

- [ ] **Step 1: Write the failing tests** (`CodecTests`):
  - `ProtocolVersionIsFifteen` (replaces `ProtocolVersionIsFourteen`).
  - `PlaceThing(5, 17)` round trips as an `IMessage` with both fields.
  - A `BackpackNow` with `Places` [0, 17], `MovingThingId` 6, `MovingTo` 3, `MovingTurnsLeft` 100 round trips with
    all four; one built as before (no keys 4–7) decodes with `Places` null and 0, 0, 0.
  - A `HandOver` with `Carried` [5, 6] and `Places` [17, 3] round trips and is valid; one from before decodes `Places`
    empty and is valid; `Places` [17] with two carried, [18, 0], and [17, 17] are not valid; [0, 0] is; two hand-overs
    differing only in `Places` are not equal.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~Codec`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots, which decode the union).
  Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "A client may put a carried thing in a place, and the backpack tells each thing's place,
  protocol version 15".

### Task 4: the cell keeps each member's places

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`, `src/Gametest.CellServer/CellHost.cs`
- Test: create `tests/Gametest.Rules.Tests/CellGearTests.cs`

**Interfaces:**
- Consumes: Tasks 1–3.
- Produces on `Cell`:
  - Each member has a `Gear`.
  - `public ThingRefusal? TryPlace(int playerId, int thingId, byte place, uint turn)` — null for a player that is not a
    member (ignored). Refusals, in order: `place` above 17 → `DoesNotGoThere`; `thingId` 0 and `place` 0, or `thingId`
    0 and no carried thing in no place, not pending and not moving, whose kind goes there → `NothingGoesThere` (else
    that thing, first in carried order); not carried by the member → `NotYours`; pending → `NotFree`; into the
    backpack (`place` 0) when `FitFor` says it does not fit → `TooHeavy` / `TooBig`; the `Gear.Start` refusals mapped
    to `DoesNotGoThere`, `PlaceTaken`, `Busy`. `ThingRefusal.None` when a move started or the thing is already there.
    Uses `turnsPerSecond` = the cell's `ServerTurnsPerSecond` (10).
  - `public IReadOnlyList<(int PlayerId, BackpackNow Message)> FinishMoves(uint turn)` — each member whose
    `Gear.Finish(turn)` ended a move, with its new `BackpackOf`.
  - `public GearPlace PlaceOf(int playerId, int thingId)`.
  - `BackpackOf` (a member's `BackpackWith`) fills `Places` (per known carried id), and `MovingThingId`, `MovingTo`,
    `MovingTurnsLeft` (`DoneAt − Turn`, at least 0) from `Gear.Moving`; the public `BackpackWith(carried, refusal)` of a
    held hand-over leaves them at their defaults.
  - `FitFor` counts, of the receiver's carried things, only those in no place or moving into the backpack, plus the
    incoming ones (Ruling 6). `CarriedG` still counts everything.
  - `Settle` of a booked put-down or gift: `Gear.Forget(id)` for the giver. `TakeThings`: a thing no longer carried is
    forgotten from the member's gear.
  - `Release` and `SaveOf` fill `HandOver.Places` from `Gear.PlaceOf` (a move under way is not carried: the thing is at
    its `From`); `Adopt` and the take-up from a save call `Gear.Set` for each non-zero place, with the kind from the
    recipe (Ruling 8).
  - The six "not a crate" checks of Review Focus 1 use `CellThings.IsCell`.
- Produces in `CellHost`: a `PlaceThing` from a client calls `TryPlace`; a non-null result sends `BackpackOf(player,
  refusal)` reliably to that player (the start of a move is told with `None`). In `TurnAsync`, right after
  `DrawLamps`, `FinishMoves(turn)`'s messages go out reliably, and each ended move logs `gear: player <id> put thing
  <t> in place <p>`.

- [ ] **Step 1: Write the failing tests** (`CellGearTests`; a member 1 that picked up the test tool 5 and the test suit 6
  laid by a preset, as `CellThingsTests` does, with the ledger's answers settled; `Tick` each turn):
  - `TakingTheToolInHandTakesThreeSeconds`: `TryPlace(1, 5, 17, t)` is `None`; `BackpackOf(1)` has `MovingThingId` 5,
    `MovingTo` 17, `MovingTurnsLeft` 30 and `Places` [0, 0]; `FinishMoves` of t + 29 sends nothing; of t + 30 one
    `BackpackNow` with `Places` [17, 0] and `MovingThingId` 0; `PlaceOf(1, 5)` is `Tool`.
  - `ThingZeroTakesTheFirstThatGoesThere`: `TryPlace(1, 0, 17, t)` moves 5; `TryPlace(1, 0, 3, …)` after it ends moves 6.
  - `EveryBadRequestIsARefusalWithABackpack`: place 18 and 255 → `DoesNotGoThere`; thing 5 into 15 → `DoesNotGoThere`;
    thing 9 not carried → `NotYours`; thing 0 into 17 while carrying only crate 2 → `NothingGoesThere`; thing 0 into 0 →
    `NothingGoesThere`; a second request during a move → `Busy`; a second tool into a full tool hand → `PlaceTaken`;
    a player not a member → null. None throws.
  - `AWornSuitLeavesTheBackpackButStillWeighs`: with the suit worn, `CarriedG(1)` is 2486 + 8342 = 10 828 as before,
    and picking up a `CrateRecipe.First` crate (52 500 ml) laid in reach is booked (12 + 52.5 l), where with the suit
    in the backpack (57 + 52.5 l) it is refused `TooBig`.
  - `PuttingBackIntoAFullBackpackIsRefused`: suit worn and that crate picked up (64.5 l in the backpack);
    `TryPlace(1, 6, 0, t)` is `TooBig` and the suit stays worn. A thing moving into the backpack counts there: with the
    crate on the ground, during the suit's move back, picking up the crate is refused `TooBig`.
  - `AThingPutDownFromTheHandLeavesTheHand`: tool in hand, `TryPutDown(1, 5, t)` booked and settled: `PlaceOf(1, 5)`
    `None`, `Places` of the next backpack without it. The same during the tool's move: the move is gone and
    `FinishMoves` sends nothing for it.
  - `AGiftFromTheHandLandsInTheOtherBackpack`: given to member 2 in reach: member 2's `Places` [0].
  - `ALedgerAnswerWithoutTheThingEmptiesItsPlace`: tool in hand; `TakeThings` of an answer that holds tool 5 by no one
    leaves member 1's gear empty.
  - `PlacesGoWithAHandOver`: tool in hand, suit worn; `Release(1).Places` is [17, 3]; a second `Cell` that `Adopt`s it
    has `PlaceOf(1, 5)` `Tool` and `PlaceOf(1, 6)` `ChestPlate`.
  - `AMoveUnderWayIsDroppedAtAHandOver`: during the tool's move, `Release(1).Places` is [0, 0]; after `Adopt`, no move
    is under way and the tool is in the backpack.
  - `AHandOverWithAPlaceThatDoesNotFitPutsTheThingInTheBackpack`: `Adopt` of a hand-over with crate 2 at place 17 leaves
    it in no place.
  - `PlacesComeBackFromASave`: `SaveOf(1).Places` is [17, 3]; a fresh cell that takes up member 1 from that save has
    the same places.
  - `ALampWithAToolBeforeTheCellDrawsFromTheCell`: carrying tool 5 then pack 18 with the lamp wanted, `LampOf(1)` is 18
    (Review Focus 1); `Release(1).ChargesWh` is 0 for the tool.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~CellGear`.
- [ ] **Step 3: Implement** `Cell`, then wire `CellHost` as in the Interfaces.
- [ ] **Step 4: Run all test projects and the strict build** (every older `Cell*Tests` passes unchanged). Expected:
  green, 0 warnings.
- [ ] **Step 5: Commit** "The cell keeps each player's places: a move takes its seconds, and the places go with a
  hand-over and a save".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form, and the full form once. Expected green, with every line as in batch 25.2 (the bots
  place nothing; `things: crates 19`; measurements 4, 5 and 6 as before);
- runs the test match with `PRESET=gear-valley` and a scratch timeline (not committed): `pick_up` at frames 10 and 40,
  checkpoint at 180. Expected labels `test tool, 2.5 kg` and `test suit, 8.3 kg` before the pick-ups, and at 180 the
  HUD's `backpack 10.8 of 30 kg, 57 of 65 l`; the frame goes in the PR body;
- draws the two-close frames: byte-identical; checks coverage;
- opens PR 26.1 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset gear-valley`, a box one metre ahead of the first window and one
   1.5 m behind it, *when* I look at them, *then* their labels read "test tool, 2.5 kg" (ahead) and "test suit, 8.3 kg"
   (behind).
2. *Given* that, *when* I press **E** twice, *then* the backpack line says "backpack 10.8 of 30 kg, 57 of 65 l": both
   boxes are things I carry, like the crates.
3. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* every
   line reads as in batch 25's second pull request, and the last line is `bot check: green`: the places changed
   nothing for the bots.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
The figures feel: … (a test tool of 2.5 kg and 12 l, a test suit of 8.3 kg and 45 l)
```

Below the sentences: "Taking the test tool in hand comes in the next pull request; the server's rule for it is here."
Then the table of the seventeen places, the table of the AI's first figures labelled as the AI's first, the bot
check's lines, the Rulings, and "No locked path; nothing to approve."

---

## PR 26.2: the hands and the backpack on screen (`batch26/pr2-hands`)

### Task 5: the words and the picks (pure)

**Files:**
- Create: `src/Gametest.Rules/GearText.cs`
- Modify: `src/Gametest.Rules/ThingPick.cs` (`ForHand`, `ForWear`), `src/Gametest.Rules/BackpackText.cs` (`Refusal`
  7–10)
- Test: create `tests/Gametest.Rules.Tests/GearTextTests.cs`; modify `ThingPickTests.cs`, `BackpackTextTests.cs`

**Interfaces:**
- Consumes: `GearPlace`, `GearPlaces`, `CellThings.KindOf`, `CrateLook.Name`, `BackpackNow.Places`.
- Produces:
  - `public static class GearText` (invariant culture; a null or short `places` reads 0; a null recipe throws
    `ArgumentException`):
    - `public static string PlaceName(GearPlace place)` — the words of the Global Constraints; `None` throws
      `ArgumentOutOfRangeException`.
    - `public static string Hands(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<byte>? places)` — empty when nothing
      is carried; else `hands: main weapon <name or empty>, sidearm <…>, tool <…>`.
    - `public static string Worn(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<byte>? places)` — empty when nothing
      is in a place outside the hands; else `worn: ` and `<place> <name>` for each, in place order, joined by `, `.
    - `public static string InBackpack(IReadOnlyList<CrateRecipe> carried, IReadOnlyList<byte>? places)` — empty when
      nothing is carried; `in the backpack: nothing` when everything is placed; else `in the backpack: ` and the names
      of the things in no place, in carried order, joined by `, `.
    - `public static string Moving(CrateRecipe recipe, GearPlace from, GearPlace to, int secondsLeft)` — to a hand:
      `taking the <name> in hand: <s> s`; to another place: `putting on the <name>: <s> s`; to the backpack from a hand:
      `putting the <name> in the backpack: <s> s`; to the backpack from another place: `taking off the <name>: <s> s`.
    - `public static int SecondsLeft(int turnsLeft, long msSince)` — `ceil((turnsLeft × 100 − msSince) / 1000)`, never
      below 0 (100 = `TurnClock.TurnMilliseconds`).
  - `ThingPick.ForHand(IReadOnlyList<int> carried, IReadOnlyList<byte>? places)` → `(int ThingId, byte Place)`: the
    thing in place 17 → (it, 0); else (0, 17). `ThingPick.ForWear(…)` → the first carried thing in a place 1–14 →
    (it, 0); else (0, 3) (Ruling 12).
  - `BackpackText.Refusal`: 7 `it does not go there`, 8 `that place is taken`, 9 `busy with another`, 10 `nothing to
    put there`.

- [ ] **Step 1: Write the failing tests.**
  - `GearTextTests` (T = `GearThings.TestTool`, S = `GearThings.TestSuit`, C = `CrateRecipe.First`):
    - `Hands([], null)` is empty; `Hands([T], [0])` is `hands: main weapon empty, sidearm empty, tool empty`;
      `Hands([C, T], [0, 17])` is `hands: main weapon empty, sidearm empty, tool test tool`; `Hands([T], null)` reads
      the tool as in the backpack.
    - `Worn([T, S], [17, 0])` is empty; `Worn([T, S], [17, 3])` is `worn: chest plate test suit`.
    - `InBackpack([], null)` is empty; `InBackpack([T, C, CellThings.Pack], [0, 0, 0])` is `in the backpack: test tool,
      crate, cell pack`; `InBackpack([T], [17])` is `in the backpack: nothing`.
    - `Moving(T, None, Tool, 3)` is `taking the test tool in hand: 3 s`; `Moving(T, Tool, None, 2)` is `putting the test
      tool in the backpack: 2 s`; `Moving(S, None, ChestPlate, 10)` is `putting on the test suit: 10 s`;
      `Moving(S, ChestPlate, None, 1)` is `taking off the test suit: 1 s`.
    - `SecondsLeft(30, 0)` 3, `SecondsLeft(30, 1)` 3, `SecondsLeft(30, 2000)` 1, `SecondsLeft(30, 2001)` 1,
      `SecondsLeft(30, 3000)` 0, `SecondsLeft(30, 9000)` 0.
    - `PlaceName` of each of the seventeen is the word of the Global Constraints (a `Theory`); `None` throws.
  - `ThingPickTests`: `ForHand([5, 6], [0, 3])` is (0, 17); `ForHand([5, 6], [17, 3])` is (5, 0); `ForWear([5, 6],
    [17, 3])` is (6, 0); `ForWear([5], [17])` is (0, 3); with `places` null, (0, 17) and (0, 3).
  - `BackpackTextTests`: the four new words; 11 is empty.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~GearText|FullyQualifiedName~ThingPick|FullyQualifiedName~BackpackText"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words for the hands, what is worn, what is in the backpack, and a move's seconds left".

### Task 6: the client shows the hands and the backpack, and H and U move things

**Files:**
- Modify: `client/project.godot` (actions `hand` and `wear`), `client/Match.cs`
- Test: modify `tests/Gametest.Rules.Tests/InputMapTests.cs`

**Interfaces:**
- Consumes: Task 5, `PlaceThing`, `BackpackNow.Places/MovingThingId/MovingTo/MovingTurnsLeft`.
- `Match.cs`:
  - `BackpackKeys`: the press edge of `hand` sends `PlaceThing` of `ThingPick.ForHand(carried ids, places)` and prints
    `match: hand`; of `wear`, `ThingPick.ForWear` and `match: wear`.
  - `ShowBackpack` keeps the newest `Places` and the move (with `Time.GetTicksMsec()` at its arrival); the backpack
    line's measures are those of the things in no place; `carriedG` still sums every carried thing (the client's speed
    must match the server's `CarriedG`).
  - Three new labels in the bottom-left stack, font 24, hidden at start, in `OnWelcome`'s reset, and while empty:
    `inBackpackLine` (`OffsetTop` −192, `OffsetBottom` −156), `handsLine` (−228, −192), `wornLine` (−264, −228); and
    `movingLine` centred under the refusal line (`OffsetTop` 156), visible while `MovingThingId` ≠ 0, its text
    `GearText.Moving(…, GearText.SecondsLeft(turnsLeft, ms since arrival))` refreshed each frame.
  - Prints `match: <line>` when the hands, worn or backpack line changes, and `match: <move words without the
    seconds>` once when a move starts.

- [ ] **Step 1: Write the failing tests** (`InputMapTests`): `hand` is key 72 and `button 0`, `wear` is key 85 and
  `button 8` (`InlineData` rows beside the backpack actions); "every action has a key", "every action has a gamepad
  control" and "no two actions share a gamepad control" pass with them.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~InputMap`.
- [ ] **Step 3: Implement**: add the two actions, then change `Match.cs`.
- [ ] **Step 4: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "H takes the test tool in hand in three seconds and U puts on the test suit, shown on the HUD".

**The controller then, not an implementer:**
- runs the bot check, small form: green, every line as in PR 26.1;
- draws the two-close frames: byte-identical (nothing carried, every new line hidden);
- draws three scratch runs of `gear-valley` with scratch timelines (not committed), 60 frames a second:
  - A: `pick_up` at frame 10, `hand` at 60; checkpoints 120 and 360. Expected at 120 `taking the test tool in hand:
    <n> s` with n 2 or 3, `hands: main weapon empty, sidearm empty, tool empty`, `in the backpack: test tool`; at 360
    `hands: main weapon empty, sidearm empty, tool test tool` and `in the backpack: nothing`, no moving line;
  - B: as A, then `hand` again at 400; checkpoint 640: `in the backpack: test tool`, `tool empty`;
  - C: `pick_up` at 10 and 40, `wear` at 80; checkpoints 300 and 900. Expected at 300 `putting on the test suit: <n> s`
    with n from 6 to 8; at 900 `worn: chest plate test suit`, `in the backpack: test tool` and `backpack 2.5 of 30 kg,
    12 of 65 l`;
  the frames go in the PR body; the moving line and the three lines do not overlap the suit, backpack, charge and lamp
  lines at 1280 × 720;
- with the cluster of this PR and a scratch preset (not committed) placing the first window 3 m west of the border of
  `across-the-border` with the test tool at its feet: picks it up, takes it in hand, walks across; expected the cell
  server's hand-over line, and after it the hands line still `tool test tool`; then presses H on the far side and the
  tool goes back in 3 s. The log lines go in the PR body (Review Focus 4);
- opens PR 26.2 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset gear-valley`, the test tool one metre ahead of the first window
   and the test suit 1.5 m behind it, *when* I pick up the test tool with **E**, *then* the HUD says "in the backpack:
   test tool" and "hands: main weapon empty, sidearm empty, tool empty".
2. *Given* that, *when* I press **H**, *then* the HUD says "taking the test tool in hand: 3 s", counting down to 1, and
   then "hands: main weapon empty, sidearm empty, tool test tool" and "in the backpack: nothing": I take a tool in hand
   from the backpack in a few seconds.
3. *Given* the tool in hand, *when* I press **H** again, *then* the HUD says "putting the test tool in the backpack:
   3 s", and after it "in the backpack: test tool" and "tool empty".
4. *Given* the tool in the backpack, *when* I press **H** and walk forward at once, *then* the tool still comes in hand
   after three seconds; and *when* I press **H** twice quickly, *then* the second press says "busy with another".
5. *Given* that, *when* I turn round, pick up the test suit with **E** and press **U**, *then* the HUD says "putting on
   the test suit: 10 s", and after it "worn: chest plate test suit", and the backpack line says "backpack 2.5 of 30
   kg, 12 of 65 l": what I wear is not in the backpack.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
5. holds / does not hold: …
The figures feel: … (3 s into or out of the hand, 10 s to put on or take off)
```

Below the sentences: the scratch frames, the border crossing's lines, the table of the AI's first figures, the
Rulings, and "No locked path; nothing to approve."

---

## Questions only the owner can answer (for the morning report)

1. **The lamp and the hands (Ruling 9).** Batch 23 said the lamp would move into the hands in batch 26. (A) The lamp
   stays every player's own until batch 30 gives the test tool its two abilities — the AI's recommendation: moving it
   now changes the bot check's lamp bots and batch 23's sentences for a tool that does nothing else yet; (B) the lamp
   lights only while the test tool is in the hand, made in a third pull request of this batch.
2. **The test suit (Ruling 2).** (A) One box worn in the chest plate place — as built, the AI's recommendation for
   now; (B) one box that fills all eight armour places at once, a whole suit; (C) eight boxes, one for each armour
   part.
3. **The times (Ruling 4)** are first figures: 3 s into or out of a hand, 10 s for any other place. The owner changes
   them by playing; the reply form's last line asks.

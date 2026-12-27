# Inventory 1: Sixteen Slots and What the Lift Gives Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task (the owner has chosen it for every plan). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A backpack of sixteen slots in place of 65 litres, two heavier tools, and a lift that gives each what fits while the rest lies in the open silo for anyone to fetch.

**Architecture:** The law of the slots is one static class in `Gametest.Logic`, asked by the cell server and by the screen. Where a thing lies in the bag is the client's own and is neither sent nor saved. The rest of the ore stays in the silo's own ledger account; a fetch is one new booking behind the messages that already empty a backpack.

**Tech Stack:** C#/.NET 10, xUnit, MessagePack, Godot 4 client. No new package.

**Spec:** `docs/superpowers/specs/2026-12-26-inventory-design.md`, part 6, row 1 of part 12, and the played sentences.

## Global Constraints

- The backpack: **16** slots, **30 000 g**. In one slot: ore **50**, cell packs **5**, everything else **1**. Papers and crates: nothing new; a crate is one slot and its weight until H6.
- A slot asks for the kind and nothing more. Weight is asked before slots, so a thing that breaks both is too heavy.
- Breaching tool density **1609** (5001 g), cutting torch **1592** (5999 g). No size, wall or seed changes, so no form is redrawn. Together 11 000 g, so beside both there is room for exactly **475** ore.
- The limit of two from the locker (`Locker.MostAlong`) stays. No buoy is moved. The figures of `FootSignature` and `CarriedLoad` stay.
- No saved format changes: `SavedSilo`, `SavedPlayer`, the ledger's tables and the numbers of the wire's messages and codes are as they are.
- All text the player reads comes from `src/Gametest.Rules/Gui/GuiWords*.cs` or `src/Gametest.Rules/BackpackText.cs`. A card has at most 30 words for one who is new and 12 once known; at most three things on the screen.
- The style lock (`OneStyleTests`): sizes and colours only in `client/Gui/GuiStyle.cs`, only `GuiView` draws, marks only of the kinds there are, no number but 0, 0.5, 1 and 2 in the other files. This plan adds no name to its list.
- Never edited: `.github/`, `.claude/`, any `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`, `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`, `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. `docs/game-concept.md` is not touched.
- Every build, test run, Godot and cluster goes through `/home/fredrik/.cache/gametest-work/heavy CMD…`, never inside another; two clients with `HEAVY_ALONE=1 HEAVY_GB=11`, at most 15 minutes. `docker ps` before a cluster: none while the owner plays. At most **12 pushes** for the pull request; commits are free.
- English; dates in full; no names of AI models. Commits end with `Co-Authored-By: Claude Code <noreply@anthropic.com>`.

## Review Focus

1. **Two who fetch in the same turn, or one whose answer was lost.** One gets the ore and the other hears that somebody was first; a booking sent again and answered Duplicate counts once. (Task 4: `OfTwoWhoFetchAtOnceOneGetsIt`, `ALostAnswerTakesItOnce`)
2. **A cell server falls between the lift and the fetch.** The next one has the save's older figure, and must come to the ledger's, also when that is 0, without giving the lift's share again. (Tasks 3 and 4: `AnOpenSiloFollowsTheLedgerDownToNothing`, `ATakeOverAfterAFetchGivesNothingTwice`)
3. **E at the lift is still down when the lift is done.** The hold must neither take the rest nor start the lock's repair over it. (Task 5: `AHoldThroughTheLiftTakesNothing`)
4. **A bag that is already too full**, as one carried over from before the tools were heavier: it keeps all, shows all, takes no more, and everything can still be put down. (Task 1: `AnOverfullBagTakesNoMore`; Task 6: `MoreThanSixteenAreAllShown`)
5. **The picture and the law count slots alike.** An arrangement made by hand may never need a slot more than the server counts, or a bag that looks full takes more, or the other way. (Task 6: `ItNeverUsesMoreSlotsThanTheLaw`)

---

## What the code says that the spec does not

Settled here, so that nobody settles it twice:

| The spec, or what follows from it | The code | Settled |
|---|---|---|
| "each takes what fits" of 500 | `FitFor` counts only what lies **in** the bag. With one tool in the hand and one in the bag all 500 fit (25 to 26 kg), and what one is heard with is 31 kg | Kept. "475, 25 are left" needs both tools in the bag. H cannot empty the hand while the other tool is in the bag: it swaps. The play guide goes round that |
| "25 are left" | Freeing the tank fast loses 100 ore, so a share is 450, and beside both tools that fits | Kept. The guide has the tank freed the safe way |
| "half a silo besides: 31 to 32 kg" on the buoys | The bag alone stops at 30 kg; 31 is one tool in the hand and 500 ore, 32 a cell pack too | The spec's figures stand, with that said in the table |
| "43.5 m: slips by half a metre" | True of the figures, but the real gaps' middles are 43.9 to 44.3 m, and `BuoyLineTests` asks for a margin of 1 m | The test asks for the narrowest real gap without the margin, and the table says "in the very middle only". In play one is heard |
| the rest "is a holder like any other" | `take-ore-<silo>-<player>` can be booked once per player, and `SettleSiloOre` stops when the silo is done | A key of its own for a fetch, and the copy follows the ledger after the lift (Tasks 3 and 4) |
| "E takes more" | A thing on the ground that fits comes before a finished silo: the tool just put down fits again and takes E from the ore | The ore comes first (Task 5) |
| "with this 24 kg" | In this pull request nothing outside the bag can be pointed at while it is open | Only "without this" here; "with this" comes with the locker beside the bag (pull request 6). On the ground the card says "too heavy, 1.0 kg over" |
| "a second crate does not fit" (tests) | It did not for its litres. By weight five crates fit, by slots sixteen | Follows from the spec. The five played crate scenarios stand |
| Any two things of the locker fit beside a share (`LockerTests`) | Tool and torch and 500 ore are 31 kg | The test says what holds now |

**Limits, said and kept:** the old screen (F3) says how much is left but has no key to fetch it. A booking dropped by a full outbox is never answered, as for backpacks today. A lifter who has more room than its half does not get the other's rest by itself; it stands first with E.

---

## File Structure

| File | What it is for | Task |
|---|---|---|
| `src/Gametest.Logic/Things/Backpack.cs`, `BackpackFit.cs`, new `Packed.cs` | the law of slots and weight | 1 |
| `src/Gametest.Logic/Outposts/Ore.cs` | ore loses its volume | 1 |
| `src/Gametest.Logic/Things/GearThings.cs`, `Outposts/BuoyLine.cs` | the two weights, the line's table | 2 |
| `src/Gametest.Rules/Cell.cs`, `Outposts/Cell.SiloOre.cs` | the lift asks; the copy follows the ledger | 3 |
| new `src/Gametest.Rules/Outposts/Cell.SiloRest.cs`; `Ledger/ThingBookings.cs`; `src/Gametest.CellServer/CellHost.cs`, `CellHost.Distress.cs` | fetching the rest | 4 |
| `src/Gametest.Rules/Gui/GuiNow.cs`, `GuiNowSilo.cs`, `GuiKeys.cs`, `GuiWords*.cs`, `GameSays.cs`, `GuiMatchTown.cs` | card, word and key at the open silo | 5 |
| new `src/Gametest.Rules/Gui/BagSlots.cs`, `BagHand.cs`; `GuiState.cs`, `ClientSees.cs`, `GuiMatch.cs`, `GuiItem.cs` | where a thing lies, and what the open bag says | 6 |
| `client/Gui/GuiLayout.cs`, `GuiStyle.cs`, `MatchScreen.cs`, `GuiCheck.cs`; `client/Match.cs`, `MatchGui.cs` | the sixteen squares, the pointer, the drag | 7 |
| `plays/<number>.json` and `.md`; this file | the owner's play | 8 |

Tests: new files mirror the new sources. `tests/Gametest.Rules.Tests/Gui/shown.txt` and `counted.txt` are ordinary files; each task that changes a word renews them from what the tests write (`shown-now.txt`, `counted-now.txt`), and **reads the difference**: only what the task is about may have changed.

---

### Task 1: The law of the sixteen slots

**Files:**
- Create: `src/Gametest.Logic/Things/Packed.cs`
- Modify: `src/Gametest.Logic/Things/Backpack.cs`, `BackpackFit.cs`; `src/Gametest.Logic/Outposts/Ore.cs`; `src/Gametest.Rules/Protocol/Messages.cs:668`; `src/Gametest.Rules/Cell.cs` (`FitFor`), `Outposts/Cell.Emptying.cs` (`WhatFits`); `src/Gametest.Rules/BackpackText.cs`; `src/Gametest.Rules/Gui/GuiWords.cs` (`TooMuch`, `Load`, `DoesNotFitWhy`), `GuiWordsParty.cs` (`Refusal`), `GuiNow.cs` (`Loose`, `CanTakeOut`), `GuiMatchDistress.cs`; `client/Match.cs` (`ShowBackpack`)
- Test: `tests/Gametest.Logic.Tests/Things/BackpackTests.cs`, `Outposts/BuyerTests.cs`; `tests/Gametest.Rules.Tests/BackpackTextTests.cs`, `CellGearTests.cs`, `CellSwapTests.cs`, `CellThingsTests.cs`, `Gui/GuiNowTests.cs`, `Gui/shown.txt`

**Interfaces:**
- Produces:

```csharp
// A thing as the backpack counts it: its kind and its weight.
public readonly record struct Packed(ThingKind Kind, int WeightG) { public static Packed Of(CrateRecipe recipe); }

public static class Backpack
{
    public const int MaxWeightG = 30_000;
    public const int Slots = 16;
    public const int OreInOneSlot = 50;
    public static int InOneSlot(ThingKind kind);                                        // Pack 5, else 1
    public static int SlotsUsed(IReadOnlyList<Packed> packed, int ore);                 // each kind rounded up, plus the ore
    public static BackpackFit Fits(IReadOnlyList<Packed> packed, Packed thing, int ore = 0);
    public static int RoomForOre(IReadOnlyList<Packed> packed, int ore);                // 0 or more
    public static BackpackFit WhyNoMoreOre(IReadOnlyList<Packed> packed, int ore);      // Fits while one more fits
    public static int WeightG(IReadOnlyList<CrateMeasures> carried);                    // unchanged
}
public enum BackpackFit { Fits = 0, TooHeavy = 1, NoSlot = 2 }                          // was TooBig
// ThingRefusal.TooBig becomes NoSlot, still 3 on the wire
```

- [ ] **Step 1: Write the failing tests.** In `BackpackTests` the tests of litres go and these come (small crates of 96 g: `new CrateRecipe(100, 100, 100, 6, 300, 1)`):

```csharp
private static readonly Packed Small = Packed.Of(new CrateRecipe(100, 100, 100, 6, 300, 1));
private static readonly Packed Pack = Packed.Of(CellThings.Pack);
private static Packed[] Many(Packed thing, int count) => [.. Enumerable.Repeat(thing, count)];

[Fact]
public void SixteenThingsFitAndASeventeenthHasNoSlot()
{
    Assert.Equal(BackpackFit.Fits, Backpack.Fits(Many(Small, 15), Small));
    Assert.Equal(BackpackFit.NoSlot, Backpack.Fits(Many(Small, 16), Small));
}

[Theory]
[InlineData(1, 1), InlineData(5, 1), InlineData(6, 2), InlineData(30, 6)]
public void FivePacksAreOneSlotWhateverTheirCharge(int packs, int slots) => Assert.Equal(slots, Backpack.SlotsUsed(Many(Pack, packs), 0));

[Theory]
[InlineData(0, 0), InlineData(1, 1), InlineData(50, 1), InlineData(51, 2), InlineData(750, 15)]
public void FiftyOreAreOneSlot(int ore, int slots) => Assert.Equal(slots, Backpack.SlotsUsed([], ore));

[Fact]
public void AFullBagTakesOneMoreInAPileThatIsBegun()
{
    Assert.Equal(BackpackFit.Fits, Backpack.Fits([.. Many(Small, 15), Pack], Pack));
    Assert.Equal(30, Backpack.RoomForOre(Many(Small, 15), 20));
    Assert.Equal(BackpackFit.NoSlot, Backpack.WhyNoMoreOre(Many(Small, 15), 50));
}

[Fact]
public void WhatIsTooHeavyAndHasNoSlotIsTooHeavy() =>
    Assert.Equal(BackpackFit.TooHeavy, Backpack.Fits(Many(Small, 16), new Packed(ThingKind.Tool, 30_000)));

[Fact]
public void AnEmptyBagHolds750Ore()
{
    Assert.Equal(750, Backpack.RoomForOre([], 0));
    Assert.Equal((0, BackpackFit.TooHeavy), (Backpack.RoomForOre([], 750), Backpack.WhyNoMoreOre([], 750)));
    Assert.Equal(BackpackFit.Fits, Backpack.WhyNoMoreOre([], 749));
}

[Fact]
public void AnOverfullBagTakesNoMore()
{
    Assert.Equal(0, Backpack.RoomForOre(Many(Small, 18), 0));
    Assert.Equal(0, Backpack.RoomForOre([new Packed(ThingKind.Tool, 11_000)], 500));
    Assert.Equal(BackpackFit.NoSlot, Backpack.Fits([.. Many(Small, 17), Pack], Pack));
}
```

  In `BackpackTextTests`: `Line` for a tool of today and a suit reads `"backpack 10.8 of 30 kg, 2 of 16 slots"`; with ore 750 alone `"backpack 30.0 of 30 kg, 15 of 16 slots"`; empty stays empty. `Refusal(3)` is `"no room"`. In `GuiNowTests`: `TooMuch` gives `"too heavy, 0.9 kg over"` where it gave `"0.9 kg too heavy"`, and `"no room, one slot short"` for a seventeenth thing. In `CellThingsTests`: `ASecondFirstCrateIsTooBig…` becomes `ASixthFirstCrateIsTooHeavyAndNothingIsBooked` (six are 34.8 kg), and a new `ASeventeenthThingHasNoSlotAndNothingIsBooked`; the uses of `TooBig` in `CellGearTests` and `CellSwapTests` get a bag filled to sixteen, and say `NoSlot`.

- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Logic.Tests --filter BackpackTests`. Expected: FAIL, `Packed` and `Slots` do not exist.
- [ ] **Step 3: Implement.** `SlotsUsed` groups by kind and rounds each up. `RoomForOre` is the least of the weight's room and `free slots × 50 + what the begun pile lacks`, never below 0. `BackpackText.Line` takes `IReadOnlyList<CrateRecipe>` (its callers have them). `Ore.VolumeMl` and `Ore.MillilitresEach` have no user left: remove them, and their row. The doc comments' tables get the new figures, "the owner changes them by playing", dated 26 December 2026. The words:

| Where | Was | Is |
|---|---|---|
| `GuiWords.TooMuch` | `0.9 kg too heavy` / `19 l too big` | `too heavy, 0.9 kg over` / `no room, one slot short` (from two on: `no room, 2 slots short`) |
| `GuiWords.DoesNotFitWhy` | "It needs more room in your backpack. Put something down first." | the same for no slot; for weight "It is too heavy with what you carry. Put something down first." |
| `GuiWordsParty.Refusal` | "Too big for the backpack" | "No free slot in the backpack" |
| `GuiWordsParty` facts of a refusal | none | for too heavy and no slot: "put something down first" |

- [ ] **Step 4: Run** both test projects whole. Expected: PASS, after `shown.txt` is renewed: only lines with litres, "too heavy" and "TooBig" differ. The new sentence for weight gets its line in `counted.txt`: `still "too heavy"`.
- [ ] **Step 5: Mutants** of `Things/Backpack.cs` and `Things/Packed.cs` as CI runs them. Expected: at least 60 % each; add the missing case rather than lower it.
- [ ] **Step 6: Commit** `The backpack counts sixteen slots in place of litres`

### Task 2: Two heavier tools, and the line of buoys reckoned again

**Files:**
- Modify: `src/Gametest.Logic/Things/GearThings.cs`, `Outposts/BuoyLine.cs` (the table), `Outposts/Ore.cs` (the reason for 40 g), `FootSignature.cs` only its comment on the stroll
- Test: `tests/Gametest.Logic.Tests/Things/GearThingsTests.cs`, `Outposts/BuoyLineTests.cs`, `Outposts/BuyerTests.cs`, `Outposts/LockerTests.cs`; `tests/Gametest.Rules.Tests/CrateLookTests.cs`, `CellGearTests.cs`, `BackpackTextTests.cs`, `Gui/GuiTruthTests.cs`, `Gui/shown.txt`

**Interfaces:**
- Consumes: `Packed`, `Backpack.RoomForOre` (Task 1)
- Produces: `GearThings.TestTool = new(400, 200, 150, 10, 1609, 5)`, `GearThings.CuttingTorch = new(500, 200, 150, 10, 1592, 7)`

- [ ] **Step 1: Write the failing tests.**

```csharp
[Fact] // GearThingsTests
public void TheToolWeighsFiveKilogramsAndTheTorchSix()
{
    Assert.Equal(5_001, CrateMeasures.Of(GearThings.TestTool).WeightG);
    Assert.Equal(5_999, CrateMeasures.Of(GearThings.CuttingTorch).WeightG);
    Assert.Equal((12_000, 15_000), (CrateMeasures.Of(GearThings.TestTool).VolumeMl, CrateMeasures.Of(GearThings.CuttingTorch).VolumeMl));
}

[Fact] // BuyerTests, in place of AShareOfTheSiloFitsBesideTwoTools
public void BesideOneToolAShareOfTheSiloFitsAndBesideTwo475()
{
    var (tool, torch, pack) = (Packed.Of(GearThings.TestTool), Packed.Of(GearThings.CuttingTorch), Packed.Of(CellThings.Pack));
    Assert.Equal((624, 600, 475), (Backpack.RoomForOre([tool], 0), Backpack.RoomForOre([torch], 0), Backpack.RoomForOre([tool, torch], 0)));
    Assert.Equal(575, Backpack.RoomForOre([torch, pack], 0));
    Assert.Equal((12, BackpackFit.TooHeavy), (Backpack.SlotsUsed([tool, torch], 475), Backpack.WhyNoMoreOre([tool, torch], 475)));
}
```

  `CrateLookTests`: the labels read `"breaching tool, 5.0 kg"` and `"cutting torch, 6.0 kg"`. `BackpackTextTests`: tool and suit read `"backpack 13.3 of 30 kg, 2 of 16 slots"`. `LockerTests`: one tool with a cell pack and 500 ore fits, two tools do not, and 475 do.
  `BuoyLineTests`: `TwoToolsKg = 11`, `AndAPackKg = 12`, `OneToolAndHalfTheSiloKg = 26`, `BothAndHalfTheSiloKg = 31`; `NarrowestHalfGapCm` is half the least distance between two neighbours, **4 386**. `slips` is `HeardCm(…) < NarrowestHalfGapCm`, and the cases:

| Pace | kg | After sunset | Heard, cm | Slips |
|---|---|---|---|---|
| Walk | 11 / 12 / 31 | no | 2 900 / 3 000 / 3 900 | yes |
| Walk | 11 | yes | 4 350 | yes |
| Walk | 12 / 26 / 31 | yes | 4 500 / 5 400 / 5 850 | no |
| Stroll | 11 / 12 | yes | 3 600 / 3 750 | yes |
| Stroll | 26 / 31 | yes | 4 500 / 4 800 | no |
| Creep | 12 / 31 | yes | 1 200 / 1 500 | yes |
| Run | 11 | no / no, in rain | 8 800 / 4 400 | no |
| Walk | 31 | yes, in rain | 2 925 | yes |

  The test that 25 is the lowest sound for the stroll stays, with `OneToolAndHalfTheSiloKg`: that is the load it holds for. (A run in the day's rain with two tools now is heard, at 44 m; it was not. That is one line more in the table.)

- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Logic.Tests --filter "GearThings|BuoyLine|Buyer|Locker"`. Expected: FAIL on 2486 and 3391 g.
- [ ] **Step 3: Implement** the two densities and the tables. `BuoyLine`'s table takes over the cases above, says of 43.5 m "slips in the very middle of a gap and nowhere else", and that 31 kg is one tool in the hand, one in the bag and 500 ore. The creep's row at 31 kg: 77 m at 1.27 m/s, some 43 s more than walking.
- [ ] **Step 4: Check that no form changed.** `heavy dotnet test tests/Gametest.Rules.Tests --filter "GearForm|CrateLook"`, and `git diff --stat` shows nothing under `baselines/` or `measures/`. A mesh test that goes red means that the density reaches the form: stop and say so.
- [ ] **Step 5: Run** both test projects whole; renew `shown.txt` (weights only). Expected: PASS.
- [ ] **Step 6: Commit** `The breaching tool weighs 5.0 kg and the torch 6.0, and the buoys' table follows`

### Task 3: The lift gives what fits

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs:697-712` and its doc comments on `TakesOre` and `Taken`; `src/Gametest.Rules/Outposts/Cell.SiloOre.cs`; `src/Gametest.Rules/JobText.cs:296-303`
- Test: `tests/Gametest.Rules.Tests/CellTakeOreTests.cs`, `Outposts/CellSiloOreTests.cs`, `CellSiloSaveTests.cs`, `Saving/SiloTakeOverTests.cs`, `JobTextTests.cs`

**Interfaces:**
- Consumes: `Backpack.RoomForOre`, `Cell.FitFor`'s way of counting what is in the bag and on its way there
- Produces: `private int RoomForOreOf(int playerId)` in `Cell.cs`; `FitFor` and it share `private Packed[] PackedOf(int playerId, int except = 0)`. After a lift `Cell.SiloOre` and `JobNow.Ore` are what is left. `Cell.Taken` has only those who got some.

- [ ] **Step 1: Write the failing tests** in `CellTakeOreTests` (give a member a thing with the reply that `CellGearTests` uses; `LiftNext` gets a parameter for the vessel's way, so that 1000 are left when it is `WorkWay.Safe`: casing to turn 400, vessel to 1300, lift to 1500):

```csharp
[Fact]
public void WithBothToolsInTheBagOneTakes475AndTheRestLiesInTheSilo()
{
    var (cell, taken) = Lifted(vessel: WorkWay.Safe, carries: [(1, GearThings.TestTool), (1, GearThings.CuttingTorch)]);

    Assert.Equal([(1, 475, true), (2, 500, true)], taken.Select(t => t.Take));
    Assert.Equal((25, 25), (cell.SiloOre, cell.JobOf(2)!.Ore));
    Assert.Equal([ThingBookings.TakeOre(1, 475), ThingBookings.TakeOre(2, 500)], cell.OreTakes(1500));
}

[Fact] public void AToolInTheHandIsNotInTheBagAndAllOfTheShareFits();       // the torch in place 17: 500 and 500, 0 left
[Fact] public void WhatOneCannotTakeIsNotGivenToTheOther();                 // Heavy with 1, 900 left: 63 and 450, 387 stay
[Fact] public void WhoHasNoRoomAtAllIsNotToldThatItTook();                  // 750 ore with 1: Taken has only 2, no booking of 0
[Fact] public void AThingOnItsWayIntoTheBagHasItsRoomAlready();             // a pick-up not yet answered counts
```

  In `CellSiloSaveTests`: a save after such a lift has `Ore = 25` and `HeldOre = [475, 500]`, is valid, and comes back the same. In `CellSiloOreTests`:

```csharp
[Fact]
public void AnOpenSiloFollowsTheLedgerDownToNothing()
{
    // Taken up from a save with 25 left, while the ledger says that 25 were fetched since.
    // The takes booked again are answered Duplicate; the next answer to what each holds says 0 in the silo.
    Assert.Equal(0, cell.SiloOre);
}
[Fact] public void AShutSiloStillIgnoresALedgerWithNothingInIt();           // not filled yet: as before
[Fact] public void AnAnswerAskedBeforeTheTakeWasSettledChangesNothing();
```

  `JobTextTests`: with 475 held and 25 left the old line ends `"on one anchor point, 25 left in the silo"`; with 0 left it is as before.

- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Rules.Tests --filter "CellTakeOre|CellSiloOre|SiloSave|SiloTakeOver|JobText"`. Expected: FAIL: 500 where 475 is asked.
- [ ] **Step 3: Implement.** At the lift each hand takes `Math.Min(shares[i], RoomForOreOf(lifters[i]))`, and `SiloOre` falls by the sum. `carried` stays the lift's share only: a fetch never raises it, for `SavedSilo.HeldOre` is what a server that takes over books again under the once-only key. `SettleSiloOre`: while the silo is done and `TakesOre`, the copy is set to the ledger's figure up or down, 0 included, when nothing is on its way and the answer was asked after `siloOreAt`; before that as today.
- [ ] **Step 4: Run** the Rules tests whole. Expected: PASS.
- [ ] **Step 5: Commit** `The lift gives each what fits, and the rest stays in the open silo`

### Task 4: Anyone fetches the rest

**Files:**
- Create: `src/Gametest.Rules/Outposts/Cell.SiloRest.cs`; `tests/Gametest.Rules.Tests/Outposts/CellSiloRestTests.cs`
- Modify: `src/Gametest.Rules/Ledger/ThingBookings.cs`; `Outposts/Cell.Outpost.cs` (`HoldingsOnTheirWay`), `Cell.Emptying.cs` (`OutOfABackpack` also counts a fetch), `Cell.SiloOre.cs` (a fetch is on its way); `ThingPick.cs` (`Take`); the doc comments in `Protocol/DistressMessages.cs`; `src/Gametest.CellServer/CellHost.cs` (~500, ~1046, ~1648), `CellHost.Distress.cs` (`EmptiedLine`)
- Test: also `tests/Gametest.Rules.Tests/ThingPickTests.cs`, `Ledger/ThingBookingsTests.cs`, `Outposts/DistressWorld.cs` (a way to open the silo)

**Interfaces:**
- Consumes: `RoomForOreOf` (Task 3)
- Produces:

```csharp
public (BookRequest? Booking, Emptied? Told) TryFetchOre(int playerId, BookedBy by, uint turn);   // Cell
public bool SettleFetch(string key, BookOutcome outcome, uint turn, bool resent = false);         // Cell
public bool OreFetched { get; }                                                                   // since the last Work: a save now
public static BookRequest FetchOre(int player, int ore, int inside, BookedBy by, uint turn);      // ThingBookings
// key fetch-ore-1000000-<player>-<server>-<fence>-<turn>, Expects [thing:1000000 has inside ore]
// The client asks with EmptyBackpack(Silo.ThingId); the answer is Emptied. ThingPick.Take(Silo.ThingId) gives that message.
```

- [ ] **Step 1: Write the failing tests.** `CellSiloRestTests`, on `DistressWorld` with a silo opened and 25 ore in it, one with room beside it:

```csharp
[Fact]
public void WhoHasRoomTakesTheRestAndTheLedgerHasIt()
{
    Assert.Null(world.Fetch(1));
    world.Run(3);
    Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 25), Answer(world, 1));
    Assert.Equal((0L, 500L), (world.Ore(LedgerAccount.Thing(Silo.ThingId)), world.Ore(LedgerAccount.Player(1))));
    Assert.Equal(0, world.Cell(1).SiloOre);
}
```

| Test | Asserts |
|---|---|
| `WhoHasRoomForTenTakesTenAndHearsOfTheRest` | `Took, 10, OreLeft 15, Stays Room`; a second fetch by the same player after putting a thing down is booked too |
| `ItIsAsMuchForOneWhoLiftedNothing` | a third player takes it |
| `OfTwoWhoFetchAtOnceOneGetsIt` | the second hears `OneAtATime` on the same server; with the ledger emptied from elsewhere, `SomebodyWasFirst`, and the copy follows within 30 turns |
| `ALostAnswerTakesItOnce` | `Unanswered`, sent again, `Duplicate`: 25 on the player, once |
| `WithoutRoomItSaysSoAndNothingIsBooked` | `NoRoom, OreLeft 25, Stays Room` |
| `NotBeforeTheLiftNorFromAfarNorByOneWhoIsDown` | `NotHere` from 3.6 m; nothing at all for a shut silo, `TakesOre` false, and one that is down |
| `WhileTheLiftsOwnTakeIsOnItsWayItWaits` | `OneAtATime` |
| `ATakeOverAfterAFetchGivesNothingTwice` | a save from before the fetch taken up by another server: the player has 500 in the ledger, the silo 0 |
| `WhoLeavesTheCellWaitsForIt` | `HasPendingThings` until it is answered |
| `ItWorksInAWorldWithoutTheOutpost` | the same first test on a cell with neither `Outpost` nor `Distress` |

- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Rules.Tests --filter "CellSiloRest|ThingBookings|ThingPick"`. Expected: FAIL to build.
- [ ] **Step 3: Implement** after the pattern of `Cell.Emptying.cs`: nothing changes before the ledger has booked it; then `SiloOre` falls, the member's ore grows, `HoldingsAt` and `siloOreAt` are the turn, the answer goes into the list that `EmptiedToTell` empties. Refused: `siloOreAt` is the turn, so that the next answer sets the copy. The host sends `EmptyBackpack(Silo.ThingId)` to `TryFetchOre`, settles beside `SettleDistress`, saves the silo in the turn of a fetch, and logs `ore: player 1 fetched 25 ore from the silo, 0 left`.
- [ ] **Step 4: Run** the Rules and the Services tests whole. Expected: PASS.
- [ ] **Step 5: Commit** `Anyone fetches what the lift left in the silo`

### Task 5: What the screen says at the open silo

**Files:**
- Modify: `src/Gametest.Rules/Gui/GuiItem.cs` (`GuiDo.FetchOre`), `GuiNow.cs` (`OfCard`), `GuiNowSilo.cs`, `GuiKeys.cs` (`WorksAt`), `GuiState.cs` (`Word.Left`), `GameSays.cs` (`Told`), `GuiMatchTown.cs` (`IsEmptied`), `GuiWords.cs`, `GuiWordsParty.cs`, `GuiWordsDistress.cs`, `GuiStates.cs`; `client/MatchGui.cs` (`Do`)
- Test: `tests/Gametest.Rules.Tests/Gui/GuiNowTests.cs`, `GuiKeysTests.cs`, `GameSaysTests.cs`, `GuiMatchTests.cs`, `GuiEveningTests.cs`, `CountedTests`/`counted.txt`, `shown.txt`, `ClientWiringTests.cs`

**Interfaces:**
- Consumes: `Backpack.RoomForOre`, `WhyNoMoreOre`; `SiloHere.Ore` and `.Holds`; `ThingPick.Take(Silo.ThingId)`
- Produces: `GuiDo.FetchOre`; `Word.Left` (ore left in the silo when the lift was done); `GuiWords.Said(Word word, BackpackFit noMore = BackpackFit.Fits)`

- [ ] **Step 1: Write the failing tests.** Of a state with the lift done, 475 held, both tools in the bag and `Silo.Ore = 25`:

| Case | Card or word | E |
|---|---|---|
| room (one tool put down, and lying there) | "Take 25 ore", `25 ore inside` | `FetchOre`; **not** "Pick up the cutting torch" |
| room for 10 | "Take 10 ore", `25 ore inside`, "What does not fit stays here." | `FetchOre` |
| no room, no goal | "The silo is open", `25 ore inside`, `too heavy for more`; "Put something down first: [G]." | none |
| no slot | the same with `no slot for more` | none |
| no room, a goal | the way home, as today; Alt adds `25 ore inside` | none |
| room, and the lock to mend | "Take 25 ore" | `FetchOre` |
| no room, and the lock to mend | the repair, as today | as today |
| 0 left, or a server that does not say what one holds | exactly today's lines | as today |
| the word at the lift, 25 left | "You took 475 ore", `25 are left: too heavy`; "Put something down and take it, or come back." | |
| the same for the one with room | "You took 500 ore", `25 are left` | |
| the word at the lift, 0 left | "You hold 500 ore", as today | |

```csharp
[Fact]
public void AHoldThroughTheLiftTakesNothing()
{
    // E goes down at the lift and is held while the lift is done and the rest can be fetched.
    Assert.Equal(GuiDo.None, key.Look(down: true, atTheRest, state, 21_000));
    Assert.False(key.Works);
    Assert.Equal(EHeld.Waits, key.Held);                         // the card says "let go, then"
    _ = key.Look(down: false, atTheRest, state, 21_100);
    Assert.Equal(GuiDo.FetchOre, key.Look(down: true, atTheRest, state, 21_200));
}

[Fact]
public void AFetchIsSaidOnce()
{
    // JobNow.Carried grows by the fetch: only Emptied speaks of it. After Told(475, left 25), Told(500, left 0) says nothing.
}

[Fact] public void ASiloWithOreLeftIsNotEmptied();                // GuiMatchTown: no OutpostNow, job done, Ore 25
```

- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Rules.Tests --filter "Gui"`. Expected: FAIL to build on `FetchOre`.
- [ ] **Step 3: Implement.** In `OfCard` the new line stands after a backpack that can be emptied and before giving, working and picking up. `EKey.WorksAt` answers false for it. `GameSays.Told` says `OreTaken` only when the job goes from not lifted to lifted, with what was added and `Left`. "No backpack within reach" becomes "Nothing within reach", which also fits the silo. In `GuiStates` the moments with a lift done get `Ore = 0` (they have the silo's whole 1000 today, which nothing read), and there are two new ones: "the ore is yours, and some is left" and "room for what is left". `Do(FetchOre)` in the client is `AskFor(Silo.ThingId)` with the stoop, as for a backpack. New sentences in `counted.txt`: "Put something down first: [B]." is `still "too heavy for more"`; "Put something down and take it, or come back." is `still "are left"`; "What does not fit stays here." is there already.
- [ ] **Step 4: Run** the Rules tests whole, and build the client. Expected: PASS.
- [ ] **Step 5: Commit** `The open silo says what is left, and E takes it`

### Task 6: Where a thing lies, and what the open bag says

**Files:**
- Create: `src/Gametest.Rules/Gui/BagSlots.cs`, `BagHand.cs`; `tests/Gametest.Rules.Tests/Gui/BagSlotsTests.cs`, `BagHandTests.cs`
- Modify: `src/Gametest.Rules/Gui/GuiState.cs`, `ClientSees.cs`, `GuiMatch.cs` (`ChosenIn`, `ChooseNext`, `Own`), `GuiNow.cs` (`OfBag`), `GuiItem.cs`, `GuiWords.cs`, `GuiStates.cs`
- Test: `GuiNowTests.cs`, `GuiMatchTests.cs`, `KnownStillSaysTests.cs`, `counted.txt`, `shown.txt`

**Interfaces:**
- Produces:

```csharp
public sealed record BagSlot(int Index, ThingKind? Kind, IReadOnlyList<int> Ids, int Ore);   // Kind null: ore
public sealed class BagSlots
{
    // The filled slots, in order. A thing keeps its slot for as long as it is in the bag; a new one goes on a begun pile,
    // else in the first free slot. Kept while the game runs; not sent, not saved.
    public IReadOnlyList<BagSlot> Look(IReadOnlyList<ThingCarried> inBag, int ore);
    public bool Move(int from, int to);                          // on a filled slot the two change places
}
public sealed class BagHand                                      // the mouse button in the open bag
{
    public void Down(int? slot);
    public (int From, int To)? Up(int? slot);                    // null for a click, for outside, and after LetGo
    public void LetGo();
}
// ClientSees.Slots (IReadOnlyList<BagSlot>) and ClientSees.ChosenSlot (int) take ChosenId's place.
// GuiState.Slots (IReadOnlyList<BagSlotHere>), BagSlotHere(int Index, CrateRecipe? Recipe, int Count, int ChargeWh),
// GuiState.ChosenSlot (int?); Carried.Chosen goes. A state without Slots gets them in the order of Carried.
// GuiItem.Slot (int?): the square an item stands in. GuiItem.Rest (float?): where the line would go to.
public static ThingCarried? ChosenIn(ClientSees sees);           // the first thing of the chosen slot, else of the first filled
public static int ChooseNext(ClientSees sees, bool up);          // a slot
```

- [ ] **Step 1: Write the failing tests.**

```csharp
[Fact]
public void AThingStaysWhereItWasPutWhenOthersGo()
{
    _ = slots.Look([Tool(1), Torch(2), Suit(3)], 0);
    Assert.True(slots.Move(1, 15));
    Assert.Equal([0, 2, 15], Indexes(slots.Look([Tool(1), Torch(2), Suit(3)], 0)));
    Assert.Equal([2, 15], Indexes(slots.Look([Torch(2), Suit(3)], 0)));
    Assert.Equal([0, 2, 15], Indexes(slots.Look([Torch(2), Suit(3), Tool(9)], 0)));      // a new one, first free
}

[Fact]
public void ItNeverUsesMoreSlotsThanTheLaw()
{
    // 2 000 random steps, seed 1: in, out, more and less ore, moves. After each:
    Assert.Equal(Backpack.SlotsUsed(packed, ore), slots.Look(inBag, ore).Count);
    Assert.Equal(inBag.Select(t => t.Id).Order(), shown.SelectMany(s => s.Ids).Order());
    Assert.Equal(ore, shown.Sum(s => s.Ore));
}
```

| Test | Asserts |
|---|---|
| `FivePacksLieInOneSlotAndASixthInTheNext` | `Ids` of 5 and 1; taking one of the five fills up from the sixth, so one slot is left |
| `OreFillsTheBegunPileAndComesOffTheLast` | 475 is nine of 50 and one of 25; 450 leaves the nine where they are |
| `TwoChangePlaces`, `NothingMovesFromAnEmptySlotNorPastTheLast` | `Move` true and false |
| `MoreThanSixteenAreAllShown` | indexes 16 and on; they come home when there is room |
| `ItIsForgottenWithTheBag` | a thing gone and back has the first free slot |
| `BagHand`: press on 2 and let go on 7 is `(2, 7)`; on 2 is null; `LetGo` between is null | |

  In `GuiNowTests` the open bag with tool, torch and 475 ore, torch chosen:

| Item | Says |
|---|---|
| heading | `[B] Backpack`, `30.0 of 30 kg, 12 of 16 slots`, `Progress` 1.0, `Rest` 0.80 (24.0 of 30) |
| each filled slot, `Slot` set, no key | "Breaching tool" · "Cutting torch" · "Ore" with `50` (the last `25`); a pile of packs "Cell pack" with `5`; one of a thing has no number |
| the chosen one's own line, last | `[E] Cutting torch`, `take in hand, 3 s`, `without this 24.0 kg`; a cell its charge; ore its weight and no key |

  With an empty bag the heading says `empty` and there is no line. The explanation is "Mouse: point, or drag to move. You can only use what you carry.", judged `how`. No item has more than 12 words once known: where the chosen line has more, "without this" goes first (`InFewWords`).

- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Rules.Tests --filter "BagSlots|BagHand|GuiNow|GuiMatch"`. Expected: FAIL to build.
- [ ] **Step 3: Implement.** Single things are remembered by id; each pile kind and the ore as an ordered list of slots, cut and grown at its end. The rows of the locker and the bank (`OfRows`) have no `Slot` and stay a list. E acts on the first thing of a pile. With the ground's thing or the mouse on an empty square the choice stays where it was.
- [ ] **Step 4: Run** the Rules tests whole; renew `shown.txt` and `counted.txt`; read that only bags changed. Expected: PASS.
- [ ] **Step 5: Commit** `A thing in the bag stays where it was put, and the line says what it weighs`

### Task 7: The sixteen squares, the pointer and the drag

**Files:**
- Modify: `client/Gui/GuiLayout.cs` (`Bag`), `GuiStyle.cs` (`GuiSizes`), `MatchScreen.cs`, `GuiCheck.cs`; `client/Match.cs` (~1422 and ~1458), `MatchGui.cs`
- Test: `tests/Gametest.Rules.Tests/Gui/OneStyleTests.cs` (unchanged, must stay green), `ClientWiringTests.cs`; `tools/gui-check.sh`

**Interfaces:**
- Consumes: `GuiItem.Slot`, `.Rest`, `BagSlots`, `BagHand`
- Produces: `MatchScreen.SlotAt(Vector2 at) : int?`, `MatchScreen.Point(Vector2? at)`; `GuiSizes.SlotAtLeast = Px(120)`, `GuiSizes.SlotHigh = Px(104)`, `GuiSizes.BagWidth = Px(1024)`

- [ ] **Step 1: Write the failing tests** in `ClientWiringTests`, in its own way of reading the source: motion with the bag open goes to the pointer and not to `Look`; the left button asks `BagHand`; `hand_over`, `release_mouse` and a closed bag call `LetGo`; `GuiDo.FetchOre` is handled. In `GuiCheck.Crowded` the full bag becomes sixteen slots with the longest names, and one of eighteen is added.
- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Rules.Tests --filter "ClientWiring|OneStyle"`. Expected: the new ones FAIL.
- [ ] **Step 3: Draw it.** When the bag's items have slots: the heading as now; the weight line as long as the rows, a hairline with the filled part over it, white to `Rest` and dimmed from there to `Progress`; then the squares, 8 × 2 where eight of `SlotAtLeast` have room, else 4 × 4, every line of them a hairline `LineMark`; the name in small text in the square's upper part, a word to a line, and the number at its lower right; the chosen square's four corners as `CornerMark`s; under the squares the chosen one's own line with its key. The pointer is an `ArrowMark` of the size there is. No picture of a thing: the lock lets no texture in, and names are words that are read. Rows without a slot are drawn as today.
- [ ] **Step 4: Steer it.** The mouse stays captured, so nothing about leaving and taking a window changes. With the bag open its motion moves the pointer inside the squares, at first on the chosen one, and the camera stands still; W, A, S and D walk on. A filled square under the pointer is the chosen one. The button down and up on another square moves; nothing is sent. The wheel goes from filled square to filled square.
- [ ] **Step 5: Measure.** `heavy tools/gui-check.sh out/gui-slots` after 05:00 UTC (it takes up to forty minutes; between 00:30 and 05:00 no job is over ten). Expected last line: `gui: green, …`. **Look at the pictures** at 1920×1080 and 1152×648 and at one of 960×1080, the half window of a test match: every name whole inside its square, no word on a line, the line's two tones told apart on sand at noon.
- [ ] **Step 6: Commit** `The open bag is sixteen squares that one points at`

### Task 8: Played through by the AI, and laid ready for the owner

**Files:**
- Create: `plays/<number>.json`, `plays/<number>.md` (the number of the draft pull request; made with `dotnet run --project src/Gametest.PlayGuide`, `plays/143.json` the nearest to copy for the quiet screen's words)
- Modify: `docs/superpowers/plans/2026-12-25-evening-sentences.md:105`: the line for `gear-hands` says 5.0 kg from this pull request on
- Test: the play guide's rules in `tests/Gametest.Rules.Tests`

- [ ] **Step 1: Everything once.** Rebase on `main` when the evening is there. `heavy dotnet build` and the three test projects whole; the mutants of `Backpack.cs` and `Packed.cs`. Expected: no warning, all green.
- [ ] **Step 2: Rehearse the match** with preset **`silo-two`** (no new preset: it has the torch by the left place and the breaching tool by the right, and no repair), two clients and a cluster as one `HEAVY_ALONE=1 HEAVY_GB=11` job, after `docker ps`. The guide's way, about six minutes:

| | Left | Right |
|---|---|---|
| 1 | takes the torch in hand, casing **fast**, cools the cut | takes the tool in hand |
| 2 | ore tank the **safe** way, 90 s: fast loses 100 ore, and then all of it fits | lock fast, freezes the counter |
| 3 | [H]: the torch back in the bag | [H]: the tool back in the bag, then [R] gives it to Left |
| 4 | [B]: two squares, points at the torch, drags it to the last square | |
| 5 | both lift, fast: "You took 475 ore", "25 are left: too heavy" | "You took 500 ore"; does **not** press E |
| 6 | [G] puts down the first thing carried, the torch; "Take 25 ore", [E]: "You took 25 ore", "nothing is left" | |

  In the log: `take` 475 and 500 booked, `ore: player 1 fetched 25 ore from the silo, 0 left`. The film's stills are looked at, not only the log.
- [ ] **Step 3: The take-over.** The same start; after the lift the silo's cell server is stopped, and Left fetches from the next. Expected: 500 on player 1 and 0 in the silo in the ledger, and no line said twice.
- [ ] **Step 4: The pull request**, a draft until its checks are green. The body: the four sentences and the form for the reply, `Sentences: sentences/inventory-slots.feature`, the guide's page, the table "For the owner's hand" below with links that open each file for editing, and last `🤖 Generated with [Claude Code](https://claude.com/claude-code)`. The check "owner plays" is red until the file is on `main`; no other check and no test hangs on `sentences/`.
- [ ] **Step 5: Commit** `The play guide for the sixteen slots, rehearsed on Linux`

---

## For the owner's hand (locked files)

Only `sentences/`. No test reads these texts, so nothing but the check "owner plays" waits for them.

| File | Line now | Line then |
|---|---|---|
| `sentences/gear-hands.feature`, *The two boxes are labelled*, line 6 | `Then their labels read "breaching tool, 2.5 kg" and "test suit, 8.3 kg"` | `Then their labels read "breaching tool, 5.0 kg" and "test suit, 8.3 kg"` |
| the same, *Two things weigh together*, line 31 | `Then the backpack line says "backpack 10.8 of 30 kg, 57 of 65 l"` | `Then the backpack line says "backpack 13.3 of 30 kg, 2 of 16 slots"` |
| `sentences/silo-together.feature`, *The two that lift share the ore*, line 24 | `Given both lifting` | `Given both lifting, each with one tool` |

The third is still true as it stands in its own preset, where each has one tool; the words are added because it no longer holds for every bag.

New, `sentences/inventory-slots.feature`:

```gherkin
Feature: Sixteen slots, and what the lift gives

  Scenario: A thing stays where I put it
    Given the preset silo-two, and both tools in my backpack
    When I press B and drag the cutting torch to the last square
    Then it lies there, also when I have closed the backpack and opened it again

  Scenario: I see what a thing weighs before I press
    Given the backpack open with both tools in it
    When I point at the cutting torch
    Then the line grows shorter, and it says "without this 5.0 kg"

  Scenario: The lift gives me what fits
    Given both tools in my backpack, and the ore tank freed the safe way
    When we have lifted together
    Then it says "You took 475 ore" and "25 are left: too heavy"

  Scenario: I fetch the rest
    Given 25 ore in the open silo, and no room for it
    When I put a tool down and press E at the silo
    Then it says "You took 25 ore" and "nothing is left"
```

**The evening's drafts** (`sentences/first-expedition.feature`, *We share the ore*, "You hold 500 ore" in both windows) still hold when nobody has both tools in the bag at the lift. They are played on the evening's own build, before this one.

**The style lock** needs no new name and no yes: squares are hairlines, the choice is corners and the pointer an arrow, all kinds that are there.

**The owner decides:** whether the two lines of `gear-hands` are changed on this plan's word or played again (preset `gear-valley`, F3 for the old screen, two minutes); and, after the evening, whether both tools after sunset are to be heard between the buoys at the usual pace, which in play they now are.

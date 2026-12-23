# The first expedition: design of stage E's rules (E1, E2, E3, E5, E7)

**Status:** built on the owner's yes of 23 December 2026 to stage E and to the
[roadmap](2026-12-23-christmas-roadmap.md) (track 6). Every figure below is the AI's first.

## The place

On the rules' own ground, in the valley of the silo. Nothing of the ground is changed.

| | East, north (m) | |
|---|---|---|
| The outpost, a circle of 60 m | −1850, 330 | on the western rise, 65 m up, firm ground |
| The border between the cell servers | −1500 | on the slope, 350 m from the outpost |
| The buoy | −1200, 0 | the valley's bottom; it exists |
| The silo | −1100, −3 | it exists |

It is 820 m from the board to the silo: 2 min 45 s at a walk, 3 min 10 s with a full share of ore. The straight way
passes the buoy at 38 m. An empty walker is heard at 24 m and a loaded one at 36 m, so by day both get past. After
sunset sound carries half as far again (B-stage's own table): the loaded walker is heard at 54 m. **The same path
that was free on the way out is not on the way home.** One goes round, creeps, or is noticed. What being noticed
costs is not decided; it is the first question after the play.

Presets: `expedition` starts at 16:40 on the face, so the sun sets 13 minutes in. Small presets for each step start
closer to what is played.

## The rules

**E1, zones.** Two: *town* (the circle) and *free land* (all else), from the place alone, so every cell server says the
same. The player's own state carries the zone every turn. In town no shot is fired, by or at anyone there; the
shooter is told. A mark is not violence and stays.

**Ore weighs.** Today it weighs nothing: C4 counts crates and tools only, and the ore stays with the cell that holds
the silo. Now 1 ore is 40 g and lies in the backpack: 500 ore is 20 kg, 10 % slower and 40 % louder. It follows the
player over the border and into the save. The lift never refuses for weight; picking up more does.

**E2, the buyer.** An actor with a treasury: `actor:buyer`, 20 cells booked at the world's start. She buys at most 100
ore at each weighing. Her price is 60 Wh an ore when her store is empty and 5 Wh less for each full 100 she has, never
below 30: she sells on to the foundry, which pays 80, and gives less the more she has lying. When she cannot pay for
one ore she does not buy. The town pays on account (8.2), so the pay weighs nothing.

**E3, the order.** The foundry wants 400 ore at 80 Wh, *because* its store holds none and the harvester in the valley
fell silent with its silo full. Both are true in the ledger. The pay is set aside when the order is hung up, so an
order can always be paid. One player takes it. The taker delivers at most 100 at each weighing and is paid at once;
the order tells what is delivered and what is short, and stays the taker's until it is full.

**E5, the locker.** Each player has one, with four things: the breaching tool, the cutting torch, a cell pack for the
lamp, and a suit. At most two things go with you; the rest stays, and stays yours. The tools answer different
disturbances and the lamp needs the pack, so two is a choice.

**E7, the whole.** `expedition`: two at the outpost, four legs out and home, one ledger. The lift needs two hands. The
concept lets a crane or a drone take the other place (3.8); neither exists, so `expedition-solo` is **not built**, and
one person plays both windows.

## Where each thing lies

- **The ledger is the truth** for ore, cells, the buyer's treasury and store, the order and the lockers. New accounts:
  `actor:<name>`, `order:<id>` (the pay set aside, and the paper while no one has it), `locker:<player>`. New sources:
  `world-capital`, `world-written`. New sink: `filled`.
- **A booking may have several legs** under one key, all or none: ore one way and cells the other. This is what keeps a
  sale from being half done when a server dies between.
- **The order's paper is an asset of one**, held by the board, the taker or, when full, the sink. So the taker is as
  safe as any thing, and no second store can disagree. The contracts service keeps its skeleton; it gets work when
  orders arise by themselves (stage K).
- **The cell server** keeps copies, judges reach and price, sends one booking for each press, and changes its copy when
  the ledger answers. It asks the ledger every two seconds, as for things. A stale copy can only get a refusal.
- **Taking the ore** gets a key of the silo and the player instead of the turn, so a server that takes over can book it
  again without doubling. Today a server killed between the lift and the booking loses it.
- **Saved:** ore and cells with the player. The outpost itself needs no save.

## Messages

From the client: `SellOre`, `TakeOrder`, `DeliverOre`, `MoveLocker(thing, out)`. To it: the zone in `You`; ore and
cells in `BackpackNow`; `OutpostNow` (price, treasury, order, own locker) to those in town when it changes; `Told`
(what came of a press, with ore and pay). The protocol's number goes up with each step.

## What is asked of the interface and the outpost

- Four places, from `Outpost` in `Gametest.Logic`: board, counter, locker, gate. Each has a reach of 3 m, and no two
  overlap. `Outpost.Nearest` says what E is about.
- The words, from `OutpostText`: the zone, the order with its because, price and treasury, the locker's rows, and what
  E does now. Nothing is worked out in the client.
- **E** acts on the nearest: takes or delivers at the board, sells at the counter, opens the locker, where 1 to 4 move a
  thing. A crate at the feet comes after these. Alone with none of them near, E picks up as before.
- The outpost's builder may move the four within the circle; the circle itself is a rule.

## Figures

| | |
|---|---|
| Ore | 40 g, 20 ml each; 1000 in the silo |
| A weighing | 100 ore |
| Buyer | 60 Wh, −5 for each 100 in store, floor 30; treasury 20 cells |
| Order | 400 ore at 80 Wh: 32 cells |
| Reach of a place | 3 m |
| Taken from the locker | 2 things |
| Start | 16:40 |

Two who open the silo without haste carry home 1000 ore: 400 to the order, about 380 to the buyer before her cells are
gone, and some 220 that no one can pay for today. That is meant to be seen.

## Left out

- What the buoy does when it hears you; customs (6.5); any combat.
- The buyer's own sale to the foundry, wages, new orders by themselves: her treasury does not fill again.
- Handing an order back, deadlines, bonds. Handing ore to another.
- E4, E6 and E8 follow after E7 if there is time.

# The first expedition: design of stage E's rules (E1, E2, E3, E5, E7)

**Status:** built on the owner's yes of 23 December 2026 to stage E and to the
[roadmap](2026-12-23-christmas-roadmap.md) (track 6). Every figure below is the AI's first.

## The place

On the rules' own ground, unchanged, in the silo's valley.

| | x, z (m; −z is north) | |
|---|---|---|
| The outpost, a circle of 60 m | −1850, 330 | on the western rise, 65 m up, firm ground |
| The border between the cell servers | −1500 | on the slope, 350 m from the outpost |
| The buoy | −1200, 0 | the valley's bottom; it exists |
| The silo | −1100, −3 | it exists |

It is 820 m from the board to the silo: 2 min 45 s at a walk, 3 min 10 s with a full share of ore. The straight way
passes the buoy at 38 m. An empty walker is heard at 24 m and a loaded one at 36 m, so by day both get past. After
sunset sound carries half as far again (B-stage's own table): the loaded walker is heard at 54 m. **The same path
that was free on the way out is not on the way home.** One goes round, creeps, or is noticed. The window tells when and
where; what being noticed costs is not decided, and is the first question after the play.

`expedition` starts at 16:40, so the sun sets 13 minutes in; it rains until 17:10. Each step has a small preset of its
own.

## The rules

**E1, zones.** Two: *town* (the circle) and *free land* (all else), from the place alone, so every cell server says the
same. The player's own state carries the zone every turn. In town no shot is fired, by or at anyone there; the
shooter is told. A mark is not violence and stays.

**Ore weighs.** Until now it weighed nothing: C4 counted crates and tools only, and the ore stayed at the silo's cell. Now 1 ore is 40 g and lies in the backpack: 500 ore is 20 kg, 10 % slower and 40 % louder. It follows the
player over the border and into the save. The lift never refuses for weight; picking up more does.

**E2, the buyer.** An actor with a treasury: `actor:buyer`, 20 cells booked at the world's start. She buys at most 100
ore a weighing. Her price is 60 Wh an ore when her store is empty and 5 Wh less for each full 100 she has, never
below 30: she sells on to the foundry, which pays 80, and gives less the more she has lying. When she cannot pay for
one ore she does not buy. The town pays on account (8.2), so the pay weighs nothing.

**E3, the order.** The foundry wants 400 ore at 80 Wh, *because* its store holds none and the harvester in the valley
fell silent with its silo full. Both are true in the ledger. The pay is set aside when the order is hung up, so an
order can always be paid. One player takes it. The taker delivers at most 100 a weighing and is paid at once; the
order tells what is delivered and what is short.

**E5, the locker.** Each player has one, with four things: the breaching tool, the cutting torch, a cell pack for the
lamp, and a suit. At most two things go with you; the rest stays, and stays yours. The tools answer different
disturbances and the lamp needs the pack: a choice.

**E4, the bank.** A full cell handed in is a credit on the account, and any credit comes out as a full cell: the charge
moves between cell and account, the casing between hand and vault. A used cell is not taken.

**E7, the whole.** `expedition`: all six legs. The lift needs two hands. The concept lets a crane or a drone take the
other place (3.8); neither exists, so `expedition-solo` is **not built**, and one person plays both windows. After the
first deal the window shows what the evening gave.

## Where each thing lies

- **The ledger is the truth** for ore, cells, the buyer's treasury and store, the order and the lockers. New accounts:
  `actor:<name>`, `order:<id>` (the pay set aside, and the paper while no one has it), `locker:<player>`, `vault`. New sources:
  `world-capital`, `world-written`. New sink: `filled`.
- **A booking may have several legs** under one key, all or none: ore one way and cells the other. So no sale is half
  done when a server dies.
- **The order's paper is an asset of one**, held by the board, the taker or, when full, the sink. So the taker is as
  safe as any thing, and no second store can disagree. The contracts service gets work when orders arise by
  themselves (stage K).
- **The cell server** keeps copies, judges reach and price, sends one booking for each press, and changes its copy when
  the ledger answers. It asks the ledger every two seconds, as for things. A stale copy can only get a refusal.
- **Taking the ore** is keyed by silo and player, not by turn, so a server that takes over books it again without
  doubling. Before, a server killed between lift and booking lost it.
- **Saved:** ore and cells with the player. The outpost itself needs no save.

## Messages

From the client: `SellOre`, `TakeOrder`, `DeliverOre`, `MoveLocker(thing, out)`, `AtBank`. To it: the zone in `You`; ore and
cells in `BackpackNow`; `OutpostNow` (price, treasury, order) and `LockerNow` to those in town when they change; `Told`
(what came of a press). The protocol's number goes up with each step.

## What is asked of the interface and the outpost

- Five places, from `Outpost`: board, counter, locker, bank, gate, each with a reach of 3 m. `Outpost.Nearest` says what E is
  about.
- The words, from `OutpostText` and `EveningLog`: the zone, the order with its because, price and treasury, the
  locker's rows, what E does now, what the evening gave. Nothing is worked out in the client.
- **E** acts on the nearest: takes or delivers at the board, sells at the counter, opens the locker or
  the bank, where the numbers act. With none of them near, E picks up as before.
- The outpost's builder may move the five within the circle; the circle itself is a rule.

## Figures

| | |
|---|---|
| Ore | 40 g, 20 ml each; 1000 in the silo |
| A weighing | 100 ore |
| Buyer | 60 Wh, −5 for each 100 in store, floor 30; treasury 20 cells |
| Order | 400 ore at 80 Wh: 32 cells |
| Reach of a place | 3 m |
| Taken from the locker | 2 things |
| Start; the rain ends | 16:40; 17:10 |

Two who open the silo without haste carry home 1000 ore: 400 to the order, 377 to the buyer before her cells are gone,
and 223 that no one can pay for today. That is meant to be seen.

## Left out

- What the buoy does when it hears you; customs (6.5); any combat.
- The buyer's own sale to the foundry, wages, new orders by themselves: her treasury does not fill again.
- Handing an order back, deadlines, bonds; handing ore to another; logging out (E6), bots with a trade (E8).

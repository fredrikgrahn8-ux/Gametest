# The first expedition: design of stage E's rules (E1, E2, E3, E4, E5, E7)

**Status:** built on the owner's yes of 23 December 2026 to the
[roadmap](2026-12-23-christmas-roadmap.md) (track 6). Every figure is the AI's first.

## The place

On the rules' own ground, in the silo's valley.

| | x, z (m; −z is north) | |
|---|---|---|
| The outpost, a circle of 60 m | −1850, 330 | on the western rise, 65 m up, firm ground |
| The border between the cell servers | −1500 | on the slope, 350 m from the outpost |
| The valley buoy | −1200, 0 | 38 m from the straight way |
| The silo | −1100, −3 | it exists |

It is 820 m from the board to the silo: 2 min 45 s at a walk, 3 min 10 s with a full share of ore.

**The line.** In `expedition` alone 14 more buoys lie across the valley, half way home, 88 m apart: the middle of a gap is
44 m from two. A walker with two tools is heard at 27 m by day; after sunset sound carries half as far again.
**The same path that was free on the way out is not on the way home.**

| Home after sunset with 500 ore, heard at 54 m | It costs |
|---|---|
| Straight through at a walk | nothing, and you are heard |
| Creeping through the gap: heard at 15 m | half a minute |
| Round either end | 720–800 m: some 3 minutes |
| Carrying at most 130 ore, at a walk | no choice today: ore cannot be laid down |
| Hurrying home before 18:00: heard at 36 m | haste at the silo |

Rain does not come back, and the rules have no wind. A buoy's light turns orange when it hears someone; those within 300 m
are told whom, and the evening's lines count the times. Nothing more happens: the first question after the play.

**The evening's clock** stands at 17:10, in rain, until the first player leaves town, however long they read. Then the
rain gives over at 17:25, near the silo, and the sun sets 8 minutes out. The world module keeps it and tells every
cell server.

**The comrade.** T asks the other window's player to come along: it walks some metres behind in your steps, creeping where
you crept, at its own load's speed. No rule knows of it. It stops at T, when you take its window, when it works or is down,
and when it cannot get there.

## The rules

**E1, zones.** *Town* (the circle) and *free land* (all else), from the place alone, so every cell server says the same.
In town no shot is fired, by or at anyone there; the shooter's own window says so.

**Ore weighs.** 1 ore is 40 g: 500 ore is 20 kg, 10 % slower and 40 % louder. The lift never refuses for weight; picking up more does.

**E2, the buyer.** `actor:buyer`, with 20 cells booked at the world's start. At most 100 ore a weighing, at 60 Wh with an
empty store and 5 Wh less for each full 100 she has, never below 30: she sells on to the foundry, which pays 80. When she
cannot pay for one ore she does not buy.

**E3, the order.** The foundry wants 400 ore at 80 Wh, *because* its store holds none and the harvester in the valley fell
silent; the board says what the ledger has in both. The pay is set aside when the order is hung up. One player takes it and
is paid for each weighing. When its taker has been gone for 5 minutes it hangs there again, less what was delivered.

**E5, the locker.** Each player has one, with a breaching tool, a cutting torch, a cell pack and a suit. Two things go with
you: in town no third is picked up, wherever it lay (the bank's cells are money, not things); what is found outside may
always be carried home.

**E4, the bank.** A full cell handed in is a credit: its charge moves to the account and its casing to the vault. Credit
comes out as whole cells, sealed anew; less than one stays. A used cell is not taken. Concept 8.2 wants a sealed cell in
the vault for each credit; here the charge is on the account and nowhere else.

**E7, the whole.** The lift needs two hands, and no crane or drone exists to be the other (3.8), so `expedition-solo` is
**not built**: one person plays both windows and walks once.

## Where each thing lies

- **The ledger is the truth.** New accounts: `actor:<name>`, `order:<id>` (the pay, and the paper while no one has it),
  `locker:<player>`, `vault`. New sources: `world-capital`, `world-written`, `starting-kit`. New sink: `filled`.
- **A booking may have several legs** under one key, all or none, and may say what it reckoned on (the store, the pay
  left): a server with an old copy books nothing.
- **The cell server** judges reach and price, sends one booking for each press, and changes its copy when it is answered.
- **Ore taken or lost** is keyed by silo and player or step, not by turn: a server that takes over does not double it.
- **Who is who:** each window keeps a random key and is the same player when it comes again, until the gateway restarts.

**Known limits.** Whoever connects without a known key is new and gets a starting kit with one cell: no end to it until
there are accounts (16.12), but counted. The key goes unencrypted. A window that was killed is let in as itself after 5 s.

## Messages

From the client: `SellOre`, `TakeOrder`, `DeliverOre`, `MoveLocker`, `AtBank`. To it: the zone in `You`; ore and cells in
`BackpackNow`; `OutpostNow` and `LockerNow` to those in town when they change; `Told` (what came of a press); `BuoyCalls`.

## What is asked of the interface and the outpost

- Five places, from `Outpost`: board, counter, locker, bank, gate, each with a reach of 3 m. **E** acts on the nearest; in
  the locker and the bank the numbers act.
- The words, from `OutpostText`, `EveningLog` and `ComradeTalk`. 
- The five may be moved within the circle.

## Figures

| | |
|---|---|
| Ore | 40 g, 20 ml each; 1000 in the silo |
| Buyer | 60 Wh, −5 for each 100 in store, floor 30; treasury 20 cells |
| Order | 400 ore at 80 Wh: 32 cells |
| Start; the rain ends | 17:10; 17:25 |

Two who open the silo without haste carry home 1000 ore: 400 to the order, 377 to the buyer, and 223 that no one can
pay for today.

## Left out

- What the buoy does when it hears you; customs (6.5); any combat.
- The buyer's own sale to the foundry, wages, new orders by themselves, deadlines.
- Handing over or laying down ore; logging out (E6), bots with a trade (E8).

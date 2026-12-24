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

It is 820 m from the board to the silo: 2 min 45 s at a walk.

**The line.** In `expedition` alone 14 more buoys lie across the valley, half way home, 88 m apart: the middle of a gap is
44 m from two. A walker with two tools is heard at 27 m by day; after sunset sound carries half as far again.

| Home after sunset with 500 ore, heard at 54 m | It costs |
|---|---|
| Straight through at a walk | you are heard |
| Creeping through the gap: heard at 15 m | half a minute |
| Round either end | 720–800 m: some 3 minutes |

A buoy's light turns orange when it hears someone; those within 300 m are told whom, and the evening's lines count the
times. Nothing more happens.

**The evening's clock** stands at 17:10, in rain, until the first player leaves town. Then the
rain gives over at 17:25, near the silo, and the sun sets 8 minutes out.

**The comrade.** T asks the other window's player to come along: it walks some metres behind in your steps, creeping where
you crept, at its own load's speed. It stops at T, when it works or is down, and when it
cannot get there.

## The rules

**E1, zones.** *Town* (the circle) and *free land* (all else), from the place alone, so every cell server says the same.
In town no shot is fired, by or at anyone there.

**Ore weighs.** 1 ore is 40 g: 500 ore is 20 kg, 10 % slower and 40 % louder.

**E2, the buyer.** `actor:buyer`, with 20 cells booked at the world's start. At most 100 ore a
weighing, at 60 Wh with an empty store and 5 Wh less for each full 100 she has, never below 30.

**E3, the order.** The foundry wants 600 ore at 80 Wh, *because* its store holds none and the harvester in the valley fell
silent; the board says what the ledger has in both. The pay is set aside when the order is hung up. One player takes it and
is paid for each weighing, whoever at the board delivers it; another reads that before the press, and
may not in the second after it was taken. When its taker has been gone for 5 minutes it hangs there again, less what was
delivered. Outside town the window keeps whose order one last read of, and the way: to the silo, or home to the board.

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
  left, who has the order): a server with an old copy books nothing.
- **The cell server** judges reach and price, sends one booking for each press, and changes its copy when it is answered.
- **Ore taken or lost** is keyed by silo and player or step, not by turn: a server that takes over does not double it.
- **Who is who:** each window keeps a random key and is the same player when it comes again, until the gateway restarts;
  numbers then begin above the ledger's highest. The same key twice: the older window is let go and the newer waits 3 s.
- **Closing the window is no way home:** one comes back where the server last judged one to be, and as one was, downed too.
  When nothing is known one starts in town.
- **Solid:** the silo and the outpost's walls stop steps, sight and shots, from one list that the window keeps by too.
- **A comrade's half step** is taken over only by a new press of F or K (the owner's rule of 24 December 2026). A key held
  since before it lay free, from one's own step or from waiting beside, passes it by, for a free one.
- **Told of others:** who works at which step, and what the hands hold, as eyes see it; an alarm (3 km) and a shot
  (1.5 km) as ears do: to 10 degrees and 250 m, never where or who.

**Known limits.** Whoever has no known key is new and gets a starting kit: no end to it until there are accounts (16.12), but
counted. The key goes unencrypted, to whoever answers first; who has it is the player. Two who lay theirs down outside and
take each other's carry out all eight things: a question for the owner. Closing the window still ends a fight, for the body
goes with it; and who is downed stays so, until the distress signal of 7.6 is built. After coming back the window says 0 ore
for 2 s.

## Messages

From the client: `SellOre`, `TakeOrder`, `DeliverOre`, `MoveLocker`, `AtBank`. To it: `OutpostNow`, `LockerNow`, `Told`,
`OrderNow`, `BuoyCalls`, `LetInSoon`, `Heard`.

## What is asked of the interface and the outpost

- Five places, from `Outpost`: board, counter, locker, bank, gate, each with a reach of 3 m. **E** acts on the nearest; in
  the locker and the bank the numbers act.

Two who open the silo without haste carry home 1000 ore: 600 to the order, 377 to the buyer, and 23 left over.
The figures are the AI's, all in `EveningFigures`; a world keeps those it was started with.

## Left out

- What the buoy does when it hears you; customs (6.5); any combat.
- The buyer's own sale to the foundry, wages, new orders by themselves, deadlines.
- Handing over or laying down ore; a share of the pay; bots with a trade (E8).

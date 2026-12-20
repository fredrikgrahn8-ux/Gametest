# Batches 21 to 37: the rest of things and the ledger, and field work — roadmap

Written 20 December 2026, for the owner to review once, as #55 was. After the owner's yes, the AI writes each batch's
detailed task plan just before building it, and builds the batches in order without asking again, overnight and on.
Its own decisions, and the questions only the owner can answer, are collected in a report each morning.

## Where we are

On 20 December 2026 the roadmap of batches 7 to 20 (#55) is built. Its pull requests up to #71 are merged; #72 to
#80 and #82 wait for the owner's play and merge, and #56 and #57 for the owner's merge over the lock. The status
of every begun step is in `docs/steps.md`; what the owner has asked for next is in `docs/next-roadmap-proposals.md`.

What is left before stage E (the first expedition) is the rest of stage C (C4 to C9) and the whole of stage D
(field work, D1 to D12). This roadmap is those 18 steps, and it stops there.

## The batches

| Batch | Step | What the owner gets | Pull requests |
|---|---|---|---|
| 21 | C4 | a full backpack is heard sooner and slows me down | 1 |
| 22 | C5 | cells as things: the 1-cell pack and the 10-cell cassette, with a charge I can read | 2 |
| 23 | C6 | a tool that draws a cell's charge burns money, and the ledger's sum falls by exactly that | 1 |
| 24 | C7 | the saving service: a cell server killed while I carry a crate, replaced from the last save (measurement 6) | 3 |
| 25 | C8 | the fencing number: a stale cell server's bookings are refused, and it stops itself | 2 |
| 26 | C9 | the seventeen places and the three in the hands; one tool and one suit to put in them | 2 |
| 27 | D1, D2 | a job's steps shown before the work; hold to work, release to look around | 2 |
| 28 | D3 | fast, quiet or safe in every step, each with its time and what it is heard as | 1 |
| 29 | D4 | fast has a fixed price shown in advance, and the price is booked | 1 |
| 30 | D5 | the tool in hand gives two named abilities | 1 |
| 31 | D6 | disturbances from the thing's own numbers and the chosen way | 2 |
| 32 | D7 | tools swapped from the backpack in a few seconds | 1 |
| 33 | D8 | the progress lies in the thing: anyone can go on, a half step is done over | 1 |
| 34 | D9 | do it all safely, until something disturbs it | 1 |
| 35 | D10 | several hands: steps side by side, and one that needs two | 2 |
| 36 | D11 | breaching whole: the abandoned harvester's silo of the example in 3.8 | 2 |
| 37 | D12 | repair: the broken lock brought back in steps, with its maximum lowered | 1 |

In all, 17 batches and about 26 pull requests. Last time 14 batches and 28 pull requests took about a day and a
night, so this is about the same.

**One chain, in order,** stacked on the top of the present chain (#82), as before. The owner merges in order.

**The rules of the earlier batches hold for every pull request:** never a merge; at most 12 pushes; a broken link
ends the chain; a locked path only with the yes asked for below; live runs only on the AI's own isolated networks,
never while the owner plays; every pull request has its sentences, or "Nothing to play:", and the reply form; the
owner's notes are carried by `tools/owner-notes.sh`; `docs/steps.md`'s status is updated after each play session.

---

## Batch 21: carried weight is heard (C4)

The backpack's weight (batch 20) feeds the signature (batch 12): load raises sound and vibration and lowers the top
speed, by one labelled table. The buoy in the valley then hears a loaded walker sooner. A preset puts two full
crates in reach of the valley buoy, so the owner plays: *the buoy hears me sooner with a full backpack.*

## Batch 22: cells as things (C5)

Two new recipes, the **1-cell pack** and the **10-cell cassette**, things like the crate (17.1). Each carries a
**charge** in kWh, which is its value (8.2). Charge is booked in the ledger as the asset `cells` held by the thing,
so a cassette in a backpack is money in a backpack. 22.1: the recipes and the charge in the ledger. 22.2: the
client shows a held cell's charge (*I hold a cassette and read its charge*).

## Batch 23: burning a cell is a sink (C6)

A hand tool (the test tool of batch 26 comes later; here a plain "lamp") draws charge from a carried cell while
used. The draw is summed in the cell server and booked to the sink `burned` in a lump every few seconds, with the
key against double delivery. The bot check gains a line: the ledger's sum falls by exactly what was burned.

## Batch 24: the saving service (C7, measurement 6)

24.1: a saving service (a module of the service host, PostgreSQL) keeps each cell's last saved state: players'
places and what lies on the ground; the cell server saves every few seconds and on hand-over. 24.2: a cell server
that is killed is replaced, and the new one loads the last save (16.10, course 3). This also mends the proposal
"the economy service restarts and the crates are not placed again". 24.3: measurement 6 in the bot check: how many
seconds a player loses when their cell server is killed, and that nothing carried is lost.

## Batch 25: the fencing number refuses a stale server (C8)

Proposal 1 of `docs/next-roadmap-proposals.md`, from batch 19's question 1 (concept 16.10). 25.1: the ledger keeps
the newest fencing number of each cell server and refuses a booking with an older one; the refused server stops
itself. 25.2: the bot check lets the frozen cell server wake after it has been replaced, and is red if anything it
sends is booked; the hand-over carries crates across the border while it happens (measurements 4 and 5). The
drill `drill/23-one-sided-transfer`, approved on 19 December 2026, is made here, from `main` once #75 and #76 are
merged.

## Batch 26: the seventeen places (C9)

26.1: the seventeen slots of 7.3 as a rule (eight armour parts, four layers and carriers, two modules, three places
in the hands), with one **test tool** and one **test suit** as plain boxes. 26.2: the client shows the hands and
the backpack; taking a tool in hand from the backpack takes a few seconds (*I take a tool in hand from the backpack
in a few seconds*).

## Batches 27 to 37: field work (stage D)

Stage D is built on one thing, **the silo** of the abandoned harvester in 3.8, drawn as a plain box (rule 4: no
look before a trial), standing in the valley within the buoy's hearing. Each batch adds one rule of 3.8 to the work
on it, in the order of `docs/steps.md`. Batch 36 then plays the example of 3.8 whole, two players, from casing to
vessel; batch 37 repairs the lock that was broken. Every step's sound and vibration go through the signature of
batch 12, so the buoy across the valley hears *fast* and does not hear *quiet*.

---

## What the owner is asked, once, with this roadmap

1. **The table of the tools' abilities (D5, D7).** Concept 3.8 says it is not written, and the last roadmap
   stopped before stage D for that reason. The AI proposes the smallest table that lets stage D be played: two
   tools, two named abilities each, and the disturbances they answer, labelled as the AI's first draft:

   | Tool | Ability 1 | Ability 2 | Answers |
   |---|---|---|---|
   | Breaching tool | *Freeze the Counter* (3.8's example) | *Read the Lock* | the lock's countdown to an alarm |
   | Cutting torch | *Cool the Cut* | *Brace* | pressure rising; a casing that binds |

   The owner says yes to it as a first draft, changes it, or writes it; the table then goes in the concept or
   in `docs/next-roadmap-proposals.md` as the owner chooses.
2. **The AI's first figures,** as last time: load against sound and speed, the cells' charges, the tool's draw,
   the save interval, every step's time and signature, the price of fast. In one labelled table each; the owner
   changes them by playing.
3. **New things as plain boxes:** the cell pack, the cassette, the lamp, the test tool, the test suit and the silo.
   No look and no trial; no approve is asked for them.
4. **Measurement 6 (batch 24):** its result is a line in the bot check. If the owner wants a floor for it, the
   owner adds it to `thresholds/bot-check.json`; the AI writes the exact line.
5. **No locked path** is touched by this roadmap. If a batch finds that one must be (for example `ci.yml` for a
   new job), it stops at that pull request and asks.

## What this roadmap does not do

- **It does not start stage E.** E (zones, a buyer, the bank, the expedition) comes after the owner has played D11.
- **No combat, no NPCs, no vehicles:** the silo's "crawler on the ridge" of 3.8 is the second player.
- **No balancing.** The figures are first guesses; balancing waits until more is in place, as the owner said on
  19 December 2026.
- **The owner's other notes** in `docs/next-roadmap-proposals.md` (the sun at the horizon, faster locking, the
  smaller faults found while building) are not in this roadmap; they wait for the roadmap after.

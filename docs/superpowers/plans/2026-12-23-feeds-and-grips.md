# Magazines and Grips Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two more places in the weapons' library, feed and grip, so that the weapons are told apart by what takes the eye most, and stop looking like one weapon with four kits. The owner on 22 December 2026: "the magazines look very alike, we can imagine that they are fed from the side of the weapon even, or other creative variants; let us be a little bold, it is after all sci-fi."

**Architecture:** The frame gives away its magazine well and grip to two new slots, `Feed` and `Grip`, with joints like the other four. A feed says where it goes in (below, side, top, behind the grip, along the barrel), how it comes out, and where the empty case leaves. The standard's own magazine and grip become the first part of each slot, bit for bit.

**Spec:** the owner's words above; `docs/game-concept.md` 7.3 (magazine is an accessory; energy weapons draw cells), 7.7 (slots), 8.2 (1-cell packs and 10-cell cassettes), 17.2 (the form follows the numbers), 17.4 (the silhouette shows the weapon's type and cannot be changed); `look/carbine.md`.

## What is frozen, and is not touched

Length, butt, both hands' points, the sight line and the weight, all from the recipe. The magazine's *place* is not frozen. The standard carbine that the owner approved stays as it is. A carbine still reads as a long gun with a stock, a grip and a magazine (`look/carbine.md` 1), and a rifle as a rifle.

## Global Constraints

- Every feed can be taken out and put in by a hand, without passing through an arm, the sight's line or the other hand; and the empty case has a free way out. A cell leaves none.
- Every part works on both weapons, or says by its joint why not. No hidden counts, no faction names, permanent keys. A line pasted before this still opens the same weapon.
- Every form has a reason that one can see: how it holds many, how it feeds, why it lies there. No glow, no text.
- Triangles, times, wear and tests as in the family's plan. On the bench only. A draft.

## Task 1: Outlines first, and the owner chooses

- [x] Eight feeds and five grips as simple bodies on the standard carbine, the heavy one and the rifle: the outline in one grey from the side, and in the figure's hands from the front and from the player's place. No wear, no detail; thrown away afterwards. One sheet, each with a number, a name and one line on how it works.

| # | Feed | How it works | What it changes |
|---|---|---|---|
| 1 | short, straight | as today, half as long | sleeker, quicker |
| 2 | **from the left side** | a short magazine straight out; the case leaves downward | a wholly new outline from in front and behind |
| 3 | **along the back** | flat, on top under the sight, rounds lie across and turn on their way in | the underside is clean; seen by the player from behind |
| 4 | **behind the grip** | goes up into the stock | the front is clean, and the weight lies at the shoulder |
| 5 | drum | round, under the receiver | heavy, for much firing |
| 6 | **screw along the barrel** | a long tube under the handguard, turned as it empties | smooth and closed; long and slim |
| 7 | **strip box on the right**, worked like a pump | flat packs pushed through and out on the other side | mechanical and strange; what is spent is seen sticking out |
| 8 | **cell** | the 1-cell pack of the backpack, in a socket | for the energy weapons; the same thing as the lamp's |

| # | Grip | |
|---|---|---|
| 1 | today's | |
| 2 | upright, for close work | |
| 3 | a hole through the stock for the thumb | goes with the wooden and the smooth stock |
| 4 | a frame with a wrapped cord or hide | light and mended by hand |
| 5 | a closed guard round the whole hand | for thick gloves and cold |

**The owner answers with the numbers worth building.** Nothing is built before that.

**Answered on 23 December 2026: all of them.** "I like all of them really, and would like to have all of them built." So all ten feeds of the outlines (`feeds-report.md`: 1 short box, 2 from the left side, 3 tray along the back, 4 behind the grip, 5 drum, 6 screw under the body, 7 strips pushed through, 8 cell in a socket, 9 open rack, 10 split pair) and all four new grips (2 upright, 3 thumb hole, 4 frame and cord, 5 closed guard), beside today's two.

What follows from "all":

- **Not every part on every weapon.** The outlines' table says where one cannot sit; the joint says why, in words, on the bench. A mix that cannot be is never made, not by "surprise me" either.
- **4 and grip 3 need the hand laid anew** (about 34 degrees outward was free in the trial, ready and aiming; at rest it still touched). That hold belongs to the part and changes no other weapon's picture.
- **8 is a cell, so its weapon shoots no rounds:** with it the port, the charging handle and the case's way out give way to a smooth cover. It is the form only; energy weapons as rules are not begun.
- **The carbine's most triangles** go from 4,500 to 6,500 in `CarbineTarget`, since two slots are new and cord and open rounds are dear. The standard stays as it is. What is far off is drawn simpler where the bench already has levels; the least that does the work is still the aim.
- **On top of #140**, so that the owner still starts one draft and has it all.

## Task 2: The two slots, without a change

- [x] Tests first: all older mixes the same to the bit; a feed and a grip made only in a test fit every mix; joints, rooms and the ways out held by rules; old lines read as before.

## Task 3: All of them, in three parts

- 3a: feeds 1, 2, 5, 9, 10; grips 2, 4, 5
- 3b: feeds 3, 6, 7
- 3c: the hand's other hold, then feeds 4 and 8 and grip 3


- [x] Each with wear by cause, looked at three times, in the hands too: the hands' hold must close on every grip, and the left arm be free of a feed from the side.

## Task 4: Examples and hand-over

- [x] The six examples get feeds and grips of their own (the standard keeps its own).
- [ ] A fresh eye says whether they are now different weapons or one with kits; review; draft.

**Built on 23 December 2026.** What differs from above: the rifle's most triangles went from 5,000 to 7,000 as the carbine's did. A bolt that is pulled by hand cannot fetch from behind the grip, so 4 is for the carbine only. The hand's other hold is
chosen by itself where it frees an arm (2 on short carbines). The six examples have feeds and grips of their own, but for the standard; three new ones, *close*, *cell* and *field*, show the pair, the cell and the strips. An older
line that told all its parts still opens what it did.

## Left for later
How many rounds, how fast a change goes, what a side feed does to how one lies in cover: rules, and the owner's. The change itself as a movement.

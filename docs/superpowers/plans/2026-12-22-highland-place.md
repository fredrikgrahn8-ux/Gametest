# A Place and Proper Light Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Status:** approved by the owner on 22 December 2026 (the trial; the place; CC0 surfaces from ambientCG and Poly Haven).

**Goal:** One place in the Fjord World's wind-battered highlands, about a hundred metres across, where the silo stands as if it had stood there for years: ground that is worth looking at, light that comes back from it, air that has depth. Seen on the test bench, before anything in the match is changed.

**Why now:** Three fresh eyes (AI sessions that had never seen the silo) read it rightly. The last two said that the empty desert makes everything look like "a test scene" and "a model on a table", and the third put that first of all that was false. The weapons and the machine are ahead of the world they stand in. What is done for the ground and the light lifts everything at once: weapons, figures, crates, silo, and each thing that comes after.

**It is a trial and not the planet.** The full generation (concept 14.2: rock, water, climate, biomes over 60 by 60 km) belongs to stage N. Here one place is made from a whole-number seed by a small function. What comes along into the game one day is how grass, gravel and rock look and follow the slope, the stones' generator, the light, the haze and the sky, and what they cost. Where a thing lies on this one place is for the trial only.

**Architecture:** A view of its own on the bench: ground from a height function of the place's own, drawn as one mesh (Terrain3D is not needed for a hundred metres and would hide what the surface costs), a far ring of highland behind it, the match's sun and hours, and four layers that can each be switched on and off with their own milliseconds. The silo, the crates and the figure come from the views that exist.

**Spec:** `docs/game-concept.md` 4.2 (wind-battered highlands: vast grass steppes, red cliffs, impact craters; the gas giant's rings), 14.3 (same granite and light over the planet), 17.1 ("true and spare: real proportions, real materials, simple light"; the light is worked out on the spot), 17.3 (ground: Terrain3D and FastNoiseLite; surfaces from ambientCG and Poly Haven, CC0), 17.5 (stones drawn in bulk), 17.10 (30 pictures a second on the target machine). The hand-over's rule 3: nothing hard is built that can be taken ready-made.

## Four layers, each with a switch and its own milliseconds

| Layer | What is seen | Taken ready-made |
|---|---|---|
| 1. The ground's surface | short steppe grass, worn earth, gravel and granite that follow slope and hollow, red rock where it breaks through; grain near, no smear far away | CC0 surfaces from ambientCG or Poly Haven |
| 2. What grows and lies on it | tufts of grass bending in one wind, granite stones in sizes and heaps, a red cliff's edge on one side, lichen and moss on the lee side | grass and stones drawn in bulk by Godot; the stones and the cliff from small generators |
| 3. What has happened there | wheel tracks to the silo, trodden ground at the hatch, grass that has grown round the feet, burn marks and slag under the hole | drawn in the ground's surface, not as loose decals |
| 4. Light and air | light thrown back from the ground into the shade, soft dark where things touch the ground, haze that makes the ridges far away, a high sky with thin cloud and the gas giant's ring, faint | Godot's own means; the cheapest that is good enough |

## Global Constraints

- The rules do not move: what hides, who is seen and how far, stay as they are. **Stones, cliffs and grass on the bench give no cover**; whether they do in the match is a rule of the owner's.
- 30 pictures a second at 1920 x 1080 on the owner's machine with a figure, a weapon and the silo in view. Each layer says what it costs, and the owner's own figure decides.
- Day and dusk with the match's own hours; the sky's ring and cloud change nothing in what can be seen of a player. What carries meaning (signature, markers, orange) is seen as well as before.
- Surfaces: CC0 only, each with its source written down; at most 100 MB together. Each downloaded file is untrusted until checked.
- On the bench only. No change to `Match.cs`. No locked path. A draft.

**Stop and tell the owner if:** the four layers together cannot hold 30 pictures a second; or a surface that is good enough is not found as CC0.

## Review Focus

1. The figure, the weapon, the silo and orange seen as well against grass and haze as against sand, by day and at dusk.
2. Shimmer: grass, stones and far ground when the camera turns; there is no smoothing in the match.
3. The surfaces' repeats, seen from the rise and at the feet.
4. Memory and the first start: textures compressed for the card, no freeze over what the other views have.
5. A layer switched off and on many times; the view closed while it is being made.

## Tasks

- [ ] **1. The place and its light.** Ground, far ring, silo, two crates and the figure with a weapon; the four switches, those not yet made greyed out; milliseconds for each. Light and air first, since they give most for least: light back from the ground, contact shadows, haze, sky with ring and cloud; three settings. Starts where a player would come over the rise.
- [ ] **2. The ground's surface.** The CC0 surfaces chosen, checked, shrunk and listed in `client/surfaces/SOURCES.md` with address, licence and size.
- [ ] **3. Grass, stones and the red cliff.**
- [ ] **4. Tracks and marks round the silo,** and the silo's sand becomes earth and grass.
- [ ] **5. A fresh eye** gets pictures with all layers and with none, and says what kind of place it is, what happened there and what level it looks like. At most three rounds; review; draft on top of #138, with the reply form:

```
Seen <date> on <machine>.
A place I want to walk into: yes / no
It is highland, and cold: yes / no
What gives most of the four switches: …
What disturbs most: …
A frame: … ms with all, … ms with none
```

## Left for later, each with a yes of its own

- The place's surfaces and light in the match, in place of the sand; what gives cover.
- The other three sub-biomes, and the generation that decides what lies where (stage N).
- Weather drawn: rain, snow, fog (the rules have them since B7).
- Numbers and marks on crates and machines (the owner's yes of 22 December 2026), and grips and magazines of their own for the weapons (after this).

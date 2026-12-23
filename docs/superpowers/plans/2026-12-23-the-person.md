# The Person Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Status:** approved by the owner on 23 December 2026, with yes to all five recommendations below. The owner that day: "You may write a plan for the person, but I want you to read the game concept and the steps, so that we build toward the end goal with characters."

**Goal:** A real person in a real suit on the bench: the concept's own base body, and one suit in three weight classes built of the seventeen slots, so that nothing made here has to be made again when the steps come to it.

**Architecture:** Three layers that the finished game also has. (1) A base body from MPFB2, one skeleton, the movements we already have. (2) A table of seventeen zones: what each slot covers, in which order the layers lie, what is hidden under what. (3) The parts: cloth whose folds are simulated once in Blender and stored as a picture of form, and hard parts made from recipes by the same library, materials and wear as the weapons. At the end the parts are merged into one form for each person.

**Tech Stack:** .NET 10, Godot 4.7.1 .NET, Blender 5.3.1 (on this machine), MPFB 2 (a Blender add-on; a tool, never in the game), Quaternius movements (in the repository).

**Spec:** `docs/game-concept.md` 2.5 (looks and name only, no choice to regret), 7.3 (seventeen slots, three weight classes, appearance tells), 11 and 14.6 (the powers' and the planets' styles), 17.1 to 17.5 (recipes; trial and stop rule; suit, characters, movements; the maker's mark; one form a character), 17.10 (12 characters in full detail, 12,000 triangles each), 18.1 risks 2 to 4. `docs/steps.md` C9, F4, G9, G10, G11, G12, L7, L8, O1.

## How this fits the steps

`docs/steps.md` has a step for just this: **G9, the suit's trial: "the generators for one suit in three weight classes, on the body. I approve or refuse the suit's stills."** Rule 4 of the order lets a kind's trial come before the rest of its kind, and nothing here enters the match. So G9 is brought forward as a draft, and the others are prepared for and not begun:

| Step | What this plan leaves ready for it |
|---|---|
| C9, seventeen places for gear | all seventeen zones in one table, though not all have a part |
| F4, the suit takes the damage first | the weapons' wear on the suit, as a number from new to spent |
| G9, the suit's trial | **this plan** |
| G10, class and weapon read from afar | tried here at 30, 60 and 120 m by somebody who has seen nothing |
| G11, a crowd of 30, 100 and 300 | one form a person, and three levels of detail; the crowd is not measured |
| G12, a whole suit of one class seals tight | each part knows its class, and the heavy one has seams that close |
| L7 and L8, the maker's mark, material is surface | hard parts are recipes with material and finish, as the weapons are |
| O1, creation | the body keeps its sliders in the tool; two people are baked from them |

**Order in the queue:** after the magazines and grips, on top of them, since both touch how the hands hold. Tasks 0 and 1 change no file of theirs and can go beside.

## What is frozen, and is not touched

The match, its figure, its measures and its speeds. The new person has the same height, eye height, arm reach and foot fall as today's, within what the rules count with; the hands' points and the sight line of every weapon stand. Skin, face and build affect nothing (2.5).

## Global Constraints

- **Taken ready-made:** body, skin, eyes, hair from MPFB and its system assets, CC0 by their makers' own words; movements from Quaternius, CC0. Each with source, licence and size in a SOURCES.md. Nothing from the user-made collections, where licences vary. Downloads at most 300 MB on this machine, at most 40 MB more in the repository. Untrusted until checked.
- **12,000 triangles for a person in full detail,** suit included and weapon apart. Today's body alone has 14,300, so what is covered is taken away and not only hidden.
- At most 33 ms in *middle* at the highland's rise, silo and hatch with one person, and a figure for twelve. The hatch has 1 ms to spare today: where it does not hold, the person gets simpler, and not the place.
- "True and spare": real proportions, real materials, no glow, no text, no names of factions on the bench. **Orange means "here one takes hold", and the suit has none.**
- The silhouette shows the weight class and cannot be changed by colour or mark (17.4).
- No real person's likeness: faces come from the sliders.
- On the bench only. A draft, never merged before the queue is through. No locked path. Strict build, 0 warnings, tests narrow.

**Stop and tell the owner if:** MPFB does not run here, or its body cannot play our movements or hold a weapon; a licence is not what it was said to be; or the suit fails its trial twice (then the concept's stop rule: free ready-made parts in the same slots).

## Review Focus

1. Cloth through plate, or skin through cloth, in walk, run, crouch, aim and with the arm raised.
2. A face that looks dead or unpleasant near by: eyes, mouth, the skin's shine.
3. A light person and a heavy one that cannot be told apart from afar.
4. The hands: a new hand has other fingers, and every grip must be closed on again.
5. What stays behind when the view is closed.

---

### Task 0: Does the road hold? (a day's trial, thrown away)

- [ ] MPFB run from a script in Blender 5.3 without a window; one body exported; bound to Godot's humanoid profile; stands, walks and runs with our four movements; holds the carbine and the rifle in all three poses, each palm within 5 mm of its point.
- [ ] A piece of cloth simulated on it, its folds stored as a picture on a simple form, seen in the game's light.
- [ ] A report: works or not, triangles, MB, ms, and pictures. If the add-on needs an older Blender, a portable one is used from its own folder.

### Task 1: Outlines first, and the owner chooses

- [ ] The three weight classes as simple grey forms on the new body, three proposals of each: from the side, from behind as the player sees them, and small as at 60 m, with the carbine and the rifle. One page with numbers, a name and a line on why each part is there.
- [ ] Three heads: open face with hood and headset, helmet with raised visor, sealed helmet.

**The owner answers with numbers. Nothing is built out before that.**

**Answered on 23 December 2026:** suits 1 waxed coat, 2 carrying frame, 3 wool cape, 4 roof plates, 5 shield in front, 6 yoke and 7 barrel; all seven heads, A to G; higher sights for sealed helmets. "I agree about 7. The helmet must be made anew so that it does not look like a diver; otherwise it was the best one. So we need more variations of heavy suits."

What follows:

- **Task 1b: heavy once more.** The barrel with new helmets, and new ideas for heavy beside it, as outlines, before any heavy is built. 8 and 9 were not chosen; what was good in them (weight low, a frame that walks) may come back in another form.
- **The trial (task 7) is held with one suit of each class**, as the concept says: no kind is built out before its trial (17.2). First 1, 5 and the heavy that is chosen in 1b. When the trial is approved, 2, 3, 4 and 6 follow as parts of the same table.
- **The rule for the outline at 60 m holds for all:** light has cloth that hangs below the hip, medium never has, heavy always has thick legs. 2 needs such cloth, and 4 to 6 must keep free of it.
- *(Replaced by the picture in the glass, above.)* **Higher sights:** the weapons' library gets a foot that raises any sight, enough for a sealed helmet's shell (3 to 5 cm). Without it, one in a sealed helmet cannot lay the cheek to the stock, and the bench says so. That it is also a rule in the match is the owner's yes in principle, and is built with the suit's rules (stage F and G), not here.
- **Task 1b, answered on 23 December 2026:** heavy suits 7a (foundry hood), 7c (miner's shell) and 13 (tile stove). "I like the creativity of the new suits, but it is a little too extreme with portable doors, cranes and third legs. We should still keep to the basic armour parts that we have chosen." So **a suit is made of the seventeen slots' parts and nothing more:** no doors, cranes, extra limbs or machines carried. A frame that bears the weight is allowed where it is a part of the armour (hip ring, bars along the legs). 7a is built first, as recommended, since none was marked.
- **How a sealed helmet aims: a picture in the glass.** The 3 to 5 cm below was wrong: the chin meets the stock, and a sight would have to stand 9 to 12 cm up. So no raised foot is built. A small camera sits on the weapon's rail, and the picture is shown in the helmet's pane. Open helmets are measured when they are built.
- **Head G** is made anew with 7. C, E and G in their first form are kept only as the outlines they are.

### Task 2: The person

- [ ] Two people, a woman and a man, from the sliders: natural build, weathered, not young heroes. Skin, eyes with moisture and shadow under the lids, brows, two kinds of hair, hands.
- [ ] Blinks, and the eyes follow where the head looks: small things that make a face alive. No talk, no expressions.
- [ ] Looked at from 0.5, 2 and 10 m in the highland's day and dusk; a fresh eye says what year's game it looks like. Today's answer is 2005 to 2010.

### Task 3: The seventeen zones

**Files:** `src/Gametest.Rules/Bodies/GearZones.cs` and tests; a picture of the zones on the bench.

- [ ] The table as data: slot, zone of the body, layer, how far out it lies at most, what it hides. All seventeen, the two modules and the three in the hands too.
- [ ] Tests: no two layers share a room; every hidden piece of skin is named by a part; every choice of parts gives a person without a hole.

### Task 4: The cloth

- [ ] Undersuit, jacket and trousers as the light class wears them, and what is seen of them under the heavier. Folds from a simulation at elbow, knee, waist and shoulder; seams, thickness at edges, pockets with a reason.
- [ ] Bends in all movements without the balloon look that three fresh eyes named.

### Task 5: The hard parts, in three weight classes

- [ ] Helmet, shoulders, chest, arms, gloves, legs, boots, belt, harness and backpack as recipes: the class gives thickness and coverage, the material gives surface. Light is mostly cloth with a few plates; medium has plates where one kneels, crawls and is hit; heavy has a frame that bears the weight and stands on its own feet.
- [ ] Parts of different classes can be mixed. Each part says why it is there. Wear by cause, as on the weapons: knees, elbows, where the stock and the straps rub.
- [ ] The backpack's cell socket is the same thing as feed 8's cell and the lamp's.

### Task 6: One form, and what it costs

- [ ] The parts merged into one form and one surface when gear is changed, in the background; three levels of detail; far off the silhouette. Measured for one and twelve people in the highland.

### Task 7: The trial

- [ ] On the bench, **Person**: two people, three classes, parts mixed by slot, wear from new to spent, the hour; in the highland place too.
- [ ] A fresh eye names class and weapon at 30, 60 and 120 m from the outline. Another says what is false.
- [ ] Whole-branch review; draft with the reply form:

```
Seen <date> on <machine>.
A person, and not a doll: yes / no
I tell light, medium and heavy apart from afar: yes / no
The suit belongs in the highlands: yes / no
The suit's trial (G9): I approve / I refuse / once more
What disturbs most: …
A frame: … ms with one person, … ms with twelve
```

## Left for later, each with a yes of its own

- The person in the match, in place of today's figure (after the queue), and who sees what of whom.
- The four powers' styles and the planets', as settings of the same recipes: Meridian smooth and full of sensors, the Iron Union welded, the Outland League light and camouflaged, the Strait Guild like ordinary clothes. Not strict sets: the owner's note of 22 December 2026 on the weapons holds here too.
- The cloak with its movement and its weather; the suit's two modules as things one sees.
- Creation (O1): sliders in the game, more builds and ages, hair, scars. The crowd (G11). The sealed suit as a rule (G12).
- Movements of our own: kneeling at the silo, lifting together, being downed.
- The people of the towns, and the animals.

## The five answers

All were answered on 23 December 2026 as recommended: a field suit of no power; faces seen in light and medium and hidden in heavy; two people, a woman and a man in middle age; MPFB and its free assets may be downloaded, at most 300 MB on this machine and 40 MB in the game; G9 comes now as a draft on the bench.

1. **Whose suit first?** Recommended: an ordinary field suit for the highlands that belongs to no power. It shows the three classes most clearly, and the powers' styles are later settings of it.
2. **Faces: seen or hidden?** Recommended: seen in light and medium, sealed in heavy.
3. **How many people?** Recommended: two, a woman and a man in middle age. Sliders for all wait for step O1.
4. **May MPFB and its free assets be downloaded** and used as a tool on this machine? At most 300 MB here and 40 MB in the game.
5. **May the trial of step G9 come now,** as a draft on the bench, before the steps ahead of it?

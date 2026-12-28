# Combat suits: a kit of parts

**Status:** a proposal, in progress. The owner said yes on 25 December 2026 to building it for the bench: first three suits, one for
each weight class, which show whether the style holds and can be repeated; then what of them suits the hunter's coat; then a new
proposal for the whole bank of suits. All three were shown in clay, and on 26 December 2026 the medium one got its first paint, on the man; the owner found it good, asked
for more wear and for the light and the heavy, and then all three were painted. On 26 December 2026 the owner also said what they are now: good placeholders, to be finished as they stand, while a plan
for better clothes is written. So they are finished for the man and the woman, and are seen in a match only with a preset that asks for it (see "Limits"). Figures marked * are the AI's own.

**What it builds on.** 28 ideas for suits.
They are one kit, not 28 suits: the same cloth, belt, pack and instrument under all, with other parts on. So it is built as parts,
on the slots of 7.3, and a suit is a list of parts.

**What we decided ourselves***

- **A soldier before a space traveller.** The owner looked at the first clay on 25 December 2026: the light and the medium helmet were alike, they
  should be nearer a modern soldier than a space suit, with simple goggles strapped on the helmet, and the heavy one had lost its
  character. So the lock ring at the neck, the hard masks and the leaning panes are gone. What tells that it is not Earth is what they carry: air on
  the back, a hose to the instrument on the chest, and cloth that is filled and closed all the way to the gloves.
- **Pressed sheet, cut corners, few bolts.** A part has one flat field and two slanting sides, made in a workshop with a press, a
  cutter and a drill. No sculpted muscles, no shining shells. Rivets in rows only on a helmet that is put together of pieces.
- **No skin is seen on any of them.** With an open face the light suit was a soldier of today, whatever was on the rest of it, so it has the medium's closed head since 26 December 2026. Light and medium are told apart
  by what is on the body, and the heavy one by its face of plate.
- **Nothing is quite the same on both sides.** The hose is on the right, a lamp on the left and an aerial on the right; the right shoulder is cut
  away for the stock. The light suit has its one shoulder plate on the left, the side one turns to what one aims at.

## The three suits

| | Light | Medium | Heavy |
|---|---|---|---|
| **In one line** | Cloth carries it; one plate on the left shoulder | The same cloth with a plate on every limb | Plates all round, and a frame that carries them |
| **Head** | The medium's, with a filter on the left cheek and a hose from it to the instrument | A longer shell down over the nape with plates riveted on it, covers over the ears, goggles worn down, plate at the jaw | Closed: a brow, eyes that slant in toward the nose and a narrow jaw of folded plate, in a shell with a crest; a guard round the neck that belongs to the breastplate |
| **Trunk** | Padded front and back of dark canvas | Breastplate, two bands over the belly, groin plate | The same thicker, three bands, a wider groin plate |
| **Limbs** | Tape over the long seams, sheet rings that lock the right upper arm and both calves, soft pads on knees and the left elbow, a cap and a plate on the right arm | Plates on shoulder, upper arm, elbow, forearm, thigh, knee, shin, instep | Three layers on the shoulder, thicker plates all round, and a motor at hip, knee and ankle |
| **Back** | Hard pack with a rim, and one bottle of air | Air drier and two bottles | Power pack with a fan and a duct on each side |
| **Told far off by** | Cloth that hangs below the hip | A hard, close outline with nothing loose | Square shoulders with no neck, a high pack, thick legs that stand apart |

**What each pays with** (7.1, 7.3). Heavy: the fan and the ducts are what is heard and seen as heat, it cools the slowest and the
frame drains cells. Medium: neither quiet nor strong, but the most places to fasten something. Light: withstands a hit or two. Only heavy
is closed as it stands. The other two are closed by a sealed hood (a loose part, not built): a whole suit in one class seals tight (7.3).

## The heads

Made of the same parts (`tools/suits/heads.py`). The first in each row is what the suit has; the others are recipes that can be made, and have no files in the client.

| | First | Others |
|---|---|---|
| **Light** | `suit_light.py`: the medium's first head with a filter | `suit_light_b.py`: an open face, with goggles pushed up on the brow, rails, cups, chin strap and microphone, and the filter beside the mouth |
| **Medium** | `suit_medium.py`: riveted, with a brow plate resting on the goggles, a strap over the crown where the shell's halves meet, and a plate on the left cheek | `suit_medium_b.py`: half mask of plate from ear to ear with slots, goggles down |
| **Heavy** | `suit_heavy.py`: folded, with a heavy brow, eye slits that slant in, a keel down to a small chin, upright slots and a filter low on the left; on the right, where a stock lies, the face is open under a strip below the eye, over a ribbed pad | `suit_heavy_b.py`: riveted, a face of plate with a keel, one framed slit, holes to breathe through, hinges at the ears |

The light suit began as `suit_light_loose.py`, without tape, rings and filter and with a soft bag, and with two more heads: a lamp and an aerial (`_b`), and an old steel bowl mended with rivets (`_c`). With any
of the three it looked like a soldier of today near at hand. It is kept as what the light suit is built on, and nobody wears it.

A heavy head without a window, with two eyes of glass, was tried twice and left out: two round eyes on a smooth face look comical, not dangerous. A medium head
with two tubes to see in the dark was dropped by the owner: it looks strange to wear by day.

## The parts

Names are those in `tools/suits/armour.py`. The figures are triangles for one, and "x 2" that there is one on each side. The column for light is the suit it began as.

| Slot (7.3) | Part | Light | Medium | Heavy | Triangles |
|---|---|---|---|---|---|
| Undersuit, worn as chest plate and leg guards | Filled cloth in channels, with rings at the joints | yes | yes | thicker | 714 + 640 |
| Chest plate | Collar of padded cloth | yes | yes | yes | 160 |
| | Chest instrument: air, heat, cells | yes | yes | yes | 18 |
| | Padded carrier, front and back | yes | | | 90 + 76 |
| | Breastplate and backplate | | yes | thicker | 90 + 52 |
| | Bands over the belly | | 2 | 3 | 62 each |
| | Throat plate and nape guard | | yes | higher | 48 + 88 |
| Helmet | Shell, cut high, long or closed | high | long | closed | 192 |
| | Cloth over nose and mouth, up under the shell | yes | yes | yes | 160 |
| | Goggles: frame, glass, strap, clip | yes | yes | | 48 + 16 + 96 + 18 |
| | Cups or covers over the ears | cups | covers | covers | 38 x 2 |
| | Chin strap and nape straps, microphone | yes | | | 72 + 18 x 2, 60 |
| | Rails | yes | | | 24 x 2 |
| | Crest; brow plate; cheek plates | | yes | crest | 48; 56; 24 |
| | Half mask of plate | | b | | 112 |
| | Brow, half jaw, keel, strip, lip, pad, face behind them, panes, filter | | | yes | 60 + 62 + 32 + 28 + 22 + 70 + 24 + 4 x 2 + 100 |
| | Face plate with its slit, two hinges | | | b | 112 + 36 + 12, 120 x 2 |
| | Lamp; aerial | loose b | | | 162; 58 |
| Shoulder guards | Shoulder plate | left | both | both, larger | 76 each |
| | Bands under it | | | 2 a side | 48 each |
| Arm guards | Elbow: pad or cap | pad | cap | cap | 76 x 2 |
| | Upper arm plate | | yes | | 42 x 2 |
| | Forearm plate | | yes | larger | 62 x 2 |
| | Wrist screen, left | yes | yes | yes | 18 |
| Leg guards | Knee: pad or cap | pad | cap | cap | 76 x 2 |
| | Thigh plate and shin plate | | yes | larger | 64 + 76, x 2 |
| | Housings on the outside of the leg | | | yes | 42 + 42, x 2 |
| | Groin plate | | yes | larger | 42 |
| | Leg frame: hip plate, three motors, three bars | | | yes | 524 x 2 |
| | Thigh pocket, left | yes | | | 18 |
| Gloves | Gloves and the rings they lock to | yes | yes | yes | 468 + 120 x 2 |
| Boots | Boot, sole, laced shaft | yes | yes | yes | 493 x 2 |
| | Plate over the instep | | yes | yes | 42 x 2 |
| Belt | Belt and clasp | yes | yes | yes | 114 |
| | Pouches | 3 | 5 | | 18 each |
| | Holster and sidearm, right thigh | yes | yes | | 38 |
| Harness | Shoulder straps with latches | yes | yes | | 48 x 2 |
| | Air hose over the right shoulder | 1 | 1 | | 168 |
| Backpack | Bag, air drier, or power pack with fan and ducts | bag | drier | power pack | 18 / 38 / 422 |
| | Bottles of air | 1 | 2 | | 126 each |
| | Pad between the pack and the back | yes | yes | yes | 18 |
| Cloak | Short split tail behind | yes | | | 260 |
| With each plate | The straps that hold it | yes | yes | yes | 48 each |

**Loose parts,** which go on any class and are built in the second round: ragged cape over the left shoulder, sealed hood, scarf, net.

## Which parts make which idea

The 28 ideas that the kit was planned from. L, M and H are the class. Every one stands on the common ground: suit, collar, belt,
boots, gloves.

| | The idea | Made of |
|---|---|---|
| L1 | One who has mended an old breastplate | breastplate, loose light head c, bag |
| L2 | Hides under a net | carrier, shoulder plate, net |
| L3 | Load harness and little else | shoulder straps, pouches, instrument, no helmet |
| L4 | Wanderer wrapped in cloth | cape, scarf, goggles, shoulder plate |
| L5 | Technician with instruments and lamps | carrier, instrument, loose light head b, wrist screen |
| L6 | Guard at a gate | carrier, helmet, bag |
| L7 | Patrol with a clear pane | small breastplate, loose light head b |
| L8 | Border guard with radios | carrier, pouches, antenna |
| L9 | Carrier with room for much | carrier, pouches on belt and thigh |
| L10 | **The light suit as built** | see above |
| L11 | The same for bad weather | light suit, the hunter's coat to below the knee, two bottles, hood |
| M1 | Cape over closed plates | medium suit, cape |
| M2 | Closed shell with a hose over the chest | medium suit without the thigh plates |
| M3 | Plates from scrap | medium suit, scarf; another wear in the paint |
| M4 | Watcher at night | medium suit with loose light head b's lamp, net |
| M5 | Many magazines | carrier, limb plates, pouches |
| M6 | Thick vest and a large instrument | breastplate, collar, instrument, both hoses |
| M7 | Wanderer with a gas mask | scarf, medium head b, cape, shoulder and knee plates |
| M8 | Technician | medium suit with head b, wrist screen |
| M9 | Patrol far out | carrier, limb plates, scarf |
| M10 | Ranger with a lamp | breastplate, lamp, forearm and shin plates |
| M11 | **The medium suit as built** | see above |
| H1 | Engineer in steel from head to foot | heavy suit with head b |
| H2 | Salvager in a ragged cape | heavy suit, cape, hood |
| H3 | Quiet and hidden | heavy suit without frame and power pack, net, hood |
| H4 | **The heavy suit as built** | see above |
| H5 | Leads from the front | heavy suit, an aerial on the pack |
| H6 | Goes first through a door | heavy suit, the shield in front that is already chosen (suit 5) |

**Left out, and why**

- **A helmet that is somebody else's.** The first plan left out every slit, tube and rivet for that reason. The owner wanted that character
  back, so they are in, in our own forms: a keel, a frame and a hinge round the slit, a brow over the eyes, no T and no skull. Of the
  seven, heavy b stands nearest to what others have made, since a riveted face with one slit is an old form.
- **Letters, badges, names and flags:** marks belong to the players (14.6).
- **Another weapon:** we have our own.
- **Forest camouflage:** our land is moss, rust, bone and blue-grey rock, and a pattern does not show at 30 m. The net does the work.
- **Bone as armour:** one plate may be dyed like bone. Real bone says "savage", and those who live here are not.

## Beside what is already chosen

Suits 1-7, 7a, 7c and 13 and the heads A-G are left as they are, files and all. Nothing is built further on them until the bank is
gone through together. As far as can be told now*:

| Chosen before | With the kit |
|---|---|
| 1 waxed coat, 3 wool cape | Stand alone: everyday clothes, not combat suits. The cape can go over any class |
| 2 carrying frame | The same idea as the heavy leg frame. Could take its motors and bars from the kit |
| 4 plates like roof tiles, 6 yoke over the shoulders | Could be other shoulders and another breast for the medium class |
| 5 shield in front | A part that joins the heavy class (H6) |
| 7 barrel with soft rings, 7a foundry hood, 7c miner's shell, 13 cast blocks over quilt | Stand alone. All four are heavier and stranger than the kit |
| Heads A hood with headset, B brimmed hat | Stand alone, for the light class and everyday |
| Heads C raised visor, D brimmed helmet | C is near the light head with its goggles up. D stands alone |
| Heads E sealed narrow, F sealed with a brim, G sealed wide | Stand alone: suits for bad air. The kit has no ring for them any more |

## The style, in rules

Another suit can be built from these. Each is measured on the three as they are now.

1. **How much is plate.** Seen from all round, light is 9 % plate and metal, medium 42 % and heavy 64 %. The rest is cloth, canvas, straps
   and glass. This, and not colour, is what makes the class.
2. **The form of a plate.** One flat field down its middle, between a fifth and a half of its width, and one or two slanting faces on each side of it. It
   narrows at both ends to between 35 and 90 % of its width, and its corners are cut, never round. The heavy shoulder plate alone is bent in more
   steps, for so large a plate showed its corners near at hand.
3. **Its edge.** Turned in by 9-16 mm, on the heavy suit's arms and legs 18-22 mm: that is how thick it looks. 7-10 mm in from the edge runs a pressed
   step, 1.6 mm high.
4. **Its grooves.** Two and two, one on each side of the flat field, 2.6-2.8 mm wide and 1.6-1.8 mm deep. Breast, shoulders, caps and the lower belly band have them;
   the heads have single ones where a shell is laid in pieces.
5. **Its bolts.** Heads 10-12 mm across, one to four in a plate, six in the breast. Only where something is fastened. On helmets they are 7-11 mm and stand
   along the edge of what they hold.
6. **Its place.** 7-12 mm outside the cloth, on the heavy suit's legs up to 16 and its shoulders 30 mm. Plates never meet over a joint: those
   above and below it end 60-105 mm from it, and a cap that goes with the lower limb covers it.
7. **The cloth.** Filled in channels 58 mm apart and 3 mm deep. Within 85 mm of a knee or an elbow the channels become rings, 20 mm apart.
8. **What fastens it.** Dark flat straps, 18-36 mm wide and 3.5 mm thick, close to the cloth, one to a plate on a limb (two on the heavy forearm); canvas ones of 46-50 mm over the
   shoulders. Nothing is glued on: if one asks how a
   part stays where it is, one can see it.
9. **What all of them have.** The same cloth over nose and mouth going down into a collar, rings at the gloves, the instrument on the chest
   (158 x 88 mm), the wrist screen on the left arm, the belt, and air or power on the back.
10. **Not the same on both sides.** Hose and aerial right, lamp left; the right shoulder's plate reaches 38 % less far forward.
11. **The head is close.** The shell stands 24-28 mm outside the head and its crown as much over it; nothing on a head but an aerial, a lamp, a tube
    or a filter stands out farther than 45 mm. The light shell ends over the ears, the medium one goes 80 mm under the eyes at the nape and the
    heavy one 92 mm. What is before the face hangs in the ear covers or the brow, and one can see which.
12. **Class at 30 m.** Told by the outline, standing, the man:

    | | Light | Medium | Heavy |
    |---|---|---|---|
    | Width over the shoulders | 511 mm | 566 mm | 655 mm |
    | Depth at the chest with the pack | 493 mm | 521 mm | 616 mm |
    | Depth at the shoulders with the pack | 375 mm | 444 mm | 536 mm |
    | What breaks the outline | tail behind, pouches at the hip, bare neck under the helmet | nothing below the belt but plates | high pack, square shoulders, bars along the legs |

13. **Three sizes of detail.** Large: the faces of a plate. Middle: step, grooves, straps, latches. Small: bolts, ribs, stitches. A part that has only two
    of them is not done.
14. **What we never do.** Letters, badges, names. Muscles in metal. A T or a skull before the face. Spikes. Plate that shines. A
    part with no use. Skin: under everything there is always the suit.

**What the coming clothes have to do otherwise.** The owner, after playing the three on 28 December 2026: the heavy one looks thick. The same base suit for all; weight is shown by more and heavier plates. These three are
placeholders and stay as they are: the heavy one's cloth is still 16 mm thicker than the others'.

The next six are followed by all three, as they are painted since 26 December 2026.

15. **Its colours.** One paint for all plate, a grey green like stone with moss on it, and dark grey cloth beside it. Nothing is white or cream, and nothing is
    black beside something pale. How much light each sends back when whole and dry, with the undersuit as 1:

    | | Colour | Beside the undersuit |
    |---|---|---|
    | Plate, 42 % of what is seen | `#4a4b41` | 2.2 |
    | Canvas: straps, pouches | `#484236` | 1.8 |
    | Knitted: over nose and mouth | `#3b3831` | 1.3 |
    | Undersuit | `#31322f` | 1 |
    | The light one's canvas: carrier, pack, pouches | `#1d1f1f` | 0.4 |
    | Bare steel: bottles, instrument, clasp | `#2e3233` | 1.0 |
    | Rust and primer | `#402e27` | 1.0 |
    | Leather, gloves, rubber | `#2b2825`, `#282624`, `#222221` | 0.5-0.7 |

    Worn, plate goes to `#77746a` and the undersuit to `#5d5c53`. The brown is the only warm colour and the glass the only thing that shines.
16. **It has been mended,** and never the same on both sides. A part is changed for one off another suit (blue grey), only primed (brown), patched with a piece of bolted
    sheet, or welded; cloth is patched with blue-grey cloth and big stitches. A patch is never brown: from afar it looks like bare skin.

    | | Changed | Only primed | Patched | Welded | On the cloth |
    |---|---|---|---|---|---|
    | Light | the patch on the old helmet | | | the shoulder plate | right knee, behind the left thigh, and a pale one on the carrier |
    | Medium | left thigh and elbow | right shin | breast, right thigh | right shoulder | behind the left thigh |
    | Heavy | right shoulder and shin | bands under the left shoulder | breast, left thigh | left shoulder and forearm | |

17. **It is worn where it is touched and hits something,** and nowhere evenly. Each plate has its own place: a forearm its long edges and the end at the hand; an elbow and a knee
    their middle; a shin its ridge and its foot; a shoulder its top; a breastplate its rims and two lines from the right shoulder to the left hip, where a weapon's sling lies; a brow, a neck
    guard and a pack the edges where hands take hold. What nothing comes at keeps its paint.
18. **Three sizes of wear.** Large, seen at 10 m: patches of 20-60 mm where the paint has gone and the sheet is brown and dull, darker than the paint and never pale. Middle: chips of 5-15 mm along
    edges, and runs of rust under them and under bolts. Small: scratches and grit. Bright steel is nowhere.
19. **Dirt, sun and rain.** Dirt has stayed from the ground up to about 0.35 m, in tongues and in every hollow; mud reaches 0.46 m on plate and 0.42 m on cloth, dust higher. Cloth has gone pale over the
    shoulders and on the front of the thighs. Rain makes all of it darker, plate and cloth alike, as the hunter's coat.
20. **What tells the classes apart by colour** is little, and comes after form and amount of plate: the light one's canvas is much darker than its cloth, so that at 30 m a dark chest between
    paler arms is what is seen, where the medium has a pale one; the heavy one's sheet is a little darker and greyer and is worn a half more at the shoulders.

## Limits

| | Light | Medium | Heavy | Limit |
|---|---|---|---|---|
| Triangles in the suit, man / woman | 7 580 / 7 309 | 7 731 / 7 460 | 8 821 / 8 549 | |
| As worn, with the head | 11 453 / 11 183 | 11 604 / 11 334 | 8 821 / 8 549 | 12 000 |
| Pictures | one set | one set | one set | one set a class |
| On disk for one person, man / woman | 6.8 / 6.7 MB | 7.3 / 7.2 MB | 8.3 / 8.2 MB | |

- Counted in the finished files on 27 December 2026, as `SuitFilesTests` counts them. The head and the eyes are 3 873 triangles for the man and 3 874 for the woman; in the heavy suit's closed helmet neither is drawn.
- **Hair is not drawn under any of them,** since cloth goes up under the shell all round. Until 27 December 2026 it was drawn although nobody saw it, 831 triangles for the man and about 1 980 for the woman, and the medium suit was over the limit with it.
  The hunter's coat has hair that is seen, and is 11 573 for the man and 11 728 for the woman.
- Megabytes with pictures of 4096. Three suits on two people are 44.5 MB.
- Three levels of detail: all, 40 % and 13 %, as for the other suits.
- **In a match** they are seen only with a preset that has `"clothes"`, such as `clothes-medium` and `clothes-light`: the suit of each player by number. The server tells it in a message of its own after the welcome, and nothing in the rules changes.
  It goes away when a suit is a thing that is put on.
- **Looked at in clay, on the man and the woman:** standing, aiming, sitting, two moments of a run, walk, jog, creep, kneeling at work, and lying
  on the back and on the side.
- **The cloth was mended on 26 December 2026,** for all three: each leg's cloth keeps to its own side and is one even arch where the legs meet, so nothing is drawn like a web between them or lies there in rags; the seat
  and the crotch are laid out filled instead of hanging in creases; the straps lie on a lifted thigh instead of in it; the caps lie closer; the cloth over the mouth is free of the
  chin. The light and the heavy have since been looked at standing, walking and kneeling, not in the other poses.
- **Caps and plates lie on the cloth itself,** not on the hull of all its folds, and a cap goes seven parts with the lower bone and three with the upper: on a bent joint its middle is 6-24 mm off the cloth, where it was up to 47.
- **Known faults in the form.** Kneeling, the foot of the shin plate goes a little into the ground, and the medium's pouch at the hip cuts into the thigh plate's edge. Where the trousers go into the boots there is a dark uneven edge, which the hunter has too. The shoulder band and the air hose go partly into the body when it bends far
  forward, and the heavy suit's belly does when it creeps. Near at hand one sees that the helmet's outline has corners. Lying on the back, the pack goes into the ground: the poses are made for a back without one. Bent far forward, the heavy
  jaw meets the throat plate.
- **Farther out than the slots' zones allow:** the heavy throat plate and nape guard (about 100 mm from the neck; the zone is 60), the heavy leg frame
  (the zone is 45 mm at the hip) and the ducts beside the power pack. A cape cannot go over the heavy throat plate; it goes round it.

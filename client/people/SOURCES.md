# The two people of the bench

A woman and a man of about fifty who have worked out of doors, in a plain undersuit. They are on the bench (`client/Figure.cs`, `client/PersonLook.cs`), and in the match when it is shown in the
highland's look (`client/LandPeople.cs`); in the old look the plain body is seen as before.

Beside them there is a woman of about sixty who weighs ore at the outpost's counter (`seller`, shown by `client/OutpostSeller.cs`): the woman's body with a face, a skin and hair of her own. She is in the match's picture only, and nobody plays her.

**No real person is meant.** Each face comes from sliders for age, build and form, with numbers that were chosen here (`tools/person/people.json`): no photograph, scan or likeness of anybody was
used for it, and none is to be. Where the skins' photographs come from is not said by those who made them; only the grain of the skin is left of those here, under what has been painted over it.

## What was taken

| What | Name, version and address | Licence | Size |
|---|---|---|---|
| The tool | MPFB 2.0.18, https://github.com/makehumancommunity/mpfb2, tag v2.0.18 | GPL for its code, which is not in the game; its base body, sliders, skeleton and weights are CC0 (`LICENSE.md`, part C) | 44.4 MB |
| Skins, eyes, and the place of the brows | the pack `makehuman_system_assets`, https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html | CC0 for every part of it | 75.9 MB of 280.7 taken |
| Movements | Universal Animation Library (Standard), https://quaternius.itch.io/universal-animation-library, upload 17958403, sha256 starts `cc73fc4e495b8295` | CC0 1.0 | nothing new: the pack that `client/placeholder/quaternius-body` came from |

- "All core assets are shared under Creative Commons, CC0": https://static.makehumancommunity.org/about/license.html. Read on 23 December 2026.
- Of the pack the people have in them: `middleage_caucasian_female`, `old_caucasian_female`, `middleage_caucasian_male`, `old_caucasian_male` (skins), `low-poly` with `grey_eye` and `brownlight_eye`
  (eyes), and `eyebrow001` and `eyebrow009` (only where they lie).
- Nothing from the packs that users have made: their licences vary.
- Downloaded for the trial on 23 December 2026, with each file's hash kept; nothing more has been downloaded since. All downloads: 120 MB.

## What was done

All of it by script, and it can be done again: `tools/person/README.md`.

- **The body** is MPFB's, from sliders, with today's figure's joint names, rest pose, hips and ball of the foot, so that the same movements fit. A bone for each eye and each upper lid. The shut eye is MPFB's own slider for it,
  made into a turn of the lid's bone.
- **Fewer triangles**, in three levels, with the light of the whole form on them. Hidden skin was never exported.
- **The skin** has the grain of two of MPFB's pictures, with their light and their shorn hair taken out. Brows, stubble, lines, spots, vessels, the hair's roots, form, dryness and hollows are drawn by `skin.py`.
- **The hair** is made here (`hair.py`). MPFB's own is not used. A shell over the scalp, small locks of single strands laid over that and out over the hairline, and for her a coil at the nape. It stands at most 1.5 cm from the head but for the coil, and a hat can press it down.
- **The undersuit** is made here, from the body's form.
- **The eye** is a cap of a ball with MPFB's picture on it.

## The files

| File | What |
|---|---|
| `woman.glb`, `man.glb`, `seller.glb` | form and skeleton, all three levels |
| `*_skin.webp`, `*_skin_form.webp` | the colour of head and hands; and their form (red, green), dryness (blue) and hollows (alpha) |
| `*_hair.webp`, `*_hair_form.webp` | strands and where they end; and which way they lie (red, green) and how high in the lock (blue) |
| `*_eye.webp` | the ball of the eye |
| `moves.res` | five movements that the four in `locomotion.tres` lack: the fall (`Death01`, whole), the kneeling (`Fixing_Kneeling` at 2.0 s, a pose), and the calm walk (`Stroll`: `Walk_Formal_Loop` with the arms of `Walk_Loop` and a longer step, for some 1.2 m/s where the clips go 1.0), and the jog and the run (`Trot` and `Run`: the arms of `Jog_Fwd_Loop` and `Sprint_Loop`, with legs and hips worked out anew for more and shorter steps and less time in the air). Made by `tools/quaternius/extract.gd` with `moves` first |
| `woman.json`, `man.json`, `seller.json`, `today.json` | what the weapon holds need to know of each body. `today.json` is today's figure's, with the numbers its holds were made with |

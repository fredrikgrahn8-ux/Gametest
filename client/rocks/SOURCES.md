# The scanned rock of the highland place

Seven photo-scanned models from Poly Haven, for the red cliff, the stones and the gravel on the bench's Place (`client/PlaceRocks.cs`, `client/materials/highland_rock.gdshaderinc`).

**Licence:** each page says "CC0 1.0 Universal - public domain dedication" (https://creativecommons.org/publicdomain/zero/1.0/; Poly Haven's
own words: https://polyhaven.com/license). No name has to be given; they are given all the same. Read and downloaded on 23 December 2026.

| Here | Name and address | Author | Size | Taken |
|---|---|---|---|---|
| the red cliff, and the block on the plain (`cliff`) | Coastal Cliff 04, https://polyhaven.com/a/coastal_cliff_04 | Rob Tuytel, Rico Cilliers | 86.8 x 24.2 x 11.0 m | 4k, 79.3 MB |
| stone `a` | Namaqualand Boulder 03, https://polyhaven.com/a/namaqualand_boulder_03 | Jenelle van Heerden, Dario Barresi | 2.4 x 3.1 x 1.5 m | 2k, 10.2 MB |
| stone `b` | Namaqualand Boulder 04, https://polyhaven.com/a/namaqualand_boulder_04 | Jenelle van Heerden | 2.5 x 2.5 x 1.9 m | 2k, 10.1 MB |
| stone `c` | Boulder 01, https://polyhaven.com/a/boulder_01 | Rico Cilliers | 1.3 x 1.8 x 1.0 m | 2k, 13.5 MB |
| stone `d`, a heap | Namaqualand Boulder 02, https://polyhaven.com/a/namaqualand_boulder_02 | Greg Zaal, Rico Cilliers | 2.5 x 1.2 x 0.9 m | 2k, 13.0 MB |
| stones `e` to `h` | Namaqualand Rocks 01, https://polyhaven.com/a/namaqualand_rocks_01 | Greg Zaal, Jenelle van Heerden | each some 0.2 m | 1k, 4.8 MB |
| stones `i` to `m` | Namaqualand Stones 01, https://polyhaven.com/a/namaqualand_stones_01 | Greg Zaal, Jenelle van Heerden | each some 0.1 m | 1k, 4.2 MB |

**What was taken:** of each the glTF with its geometry and three JPEG pictures (diff, nor_gl, arm), from Poly Haven's own file server
(`dl.polyhaven.org`). Each file's length and MD5 were held against what Poly Haven's interface says. No `.blend` and no script was taken.

**What was done to them:**

- **Fewer triangles.** From 1.5 million for the cliff to 38,800, 19,100 and 9,200 in three levels, and from some 60,000 for a boulder to 2,000, 500 and 120 or so; the small stones
  have a fourth level of some twenty. With meshoptimizer, as Godot has it. Godot makes further levels when it imports them.
- **The light of the whole scan.** Which way each point faced in the full scan, with its own normal picture over that, is drawn into one picture (`_form.webp`), as the model stands
  and not as its surface turns. So a form of a few hundred triangles is lit as the scan was, and nothing changes in the light when a level gives way to another.
- **The cliff** is cut free of the lawn on its top and of what lies under the ground here. Its left half is raised by up to 30 %, its top is no longer level, and both ends are let down into
  the ground over some twenty metres. A scan is a shell that is open behind and below: all of that rim is drawn down until it is under the turf. The lines that the ground is laid after
  (`HighlandGround`) are measured on it. The block is one of its fallen pieces, whole, and its rim is under the ground of the plain in the same way.
- **The stones** are moved to their own middle and made one metre from there to their farthest side.
- **Colour** (`_colour.webp`, with how open a place is to the sky as the fourth channel): large blotches are taken down, and what was green grass is dry turf. The cliff's mean is moved to our
  own red, with a little under half of its own differences in hue left. The stones are grey with one mean, 0.34, and get their colour, granite or red, in the shader.
- The cliff's pictures are 3072 and 2048 points along each side; the stones' six lie together in one of 3072 x 2048. Saved as WebP with loss (0.88 to 0.93).

**In the game:** 17.9 MB in the repository. Godot packs the pictures as BC7 with smaller copies when it imports them: 35 MB on the graphics card.

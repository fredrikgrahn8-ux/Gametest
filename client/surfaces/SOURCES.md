# The surfaces of the highland place

Six measured surfaces from Poly Haven, for the ground on the bench's Place (`client/materials/highland_ground.gdshader`).

**Licence:** each page says "CC0 1.0 Universal - public domain dedication" (https://creativecommons.org/publicdomain/zero/1.0/; Poly Haven's
own words: https://polyhaven.com/license). No name has to be given; they are given all the same. Read and downloaded on 22 December 2026.

| No | Here | Name and address | Author | Side of the picture |
|---|---|---|---|---|
| 0 | short steppe grass | Withered Grass, https://polyhaven.com/a/withered_grass | Charlotte Baglioni | 2.0 m |
| 1 | green in the hollows | Sparse Grass, https://polyhaven.com/a/sparse_grass | Amal Kumar | 2.0 m |
| 2 | worn earth | Brown Mud Dry, https://polyhaven.com/a/brown_mud_dry | Rob Tuytel | 1.3 m |
| 3 | gravel | Rocks Ground 01, https://polyhaven.com/a/rocks_ground_01 | Rob Tuytel | 2.0 m |
| 4 | granite | Rock Boulder Dry, https://polyhaven.com/a/rock_boulder_dry | Dimitrios Savva, Rico Cilliers | 1.8 m |
| 5 | red rock | Cliff Side, https://polyhaven.com/a/cliff_side | James Ray Cock, Jenelle van Heerden, Dario Barresi | 1.83 m |

**What was taken:** of each the five JPEG pictures of 1024 x 1024 points called Diffuse, nor_gl, Rough, AO and Displacement, from Poly Haven's own
file server (`dl.polyhaven.org`), 23 MB together. Each file's length and MD5 were held against what Poly Haven's interface says.

**What was done to them:**

- Packed in two files, one picture under the other in the order above: `ground_colour_height.webp` (colour, and the height as the fourth channel) and
  `ground_normal_rough_ao.webp` (the normal's x and y, how rough, how open). Six by two pictures of 1024 x 1024, saved as WebP with loss (0.93 and 0.95).
- Large light and dark blotches are taken down (by 35 to 75 %), so that the repeats are not seen from afar.
- Each colour's mean is moved to what such ground has out of doors, and the colours are a little weaker: the shader's `MEAN` has the six means.
- The height is stretched to the whole of its range.

**In the game:** Godot packs them as BC7 with smaller copies when it imports them: 8.4 MB on the graphics card for each file, 16.8 MB together.

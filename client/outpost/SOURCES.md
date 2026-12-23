# The outpost's surfaces and things

Eight measured surfaces from Poly Haven, for the houses and the yard on the bench's page Outpost (`client/materials/outpost.gdshader`).

**Licence:** each page says "CC0 1.0 Universal - public domain dedication" (https://creativecommons.org/publicdomain/zero/1.0/; Poly Haven's
own words: https://polyhaven.com/license). No name has to be given; they are given all the same. Read and downloaded on 23 December 2026.

| No | Here | Name and address | Author | Side of the picture |
|---|---|---|---|---|
| 0 | concrete with the marks of its boards | Concrete Layers 02, https://polyhaven.com/a/concrete_layers_02 | Rob Tuytel | 2.0 m |
| 1 | concrete from a mould, stained | Concrete Wall 006, https://polyhaven.com/a/concrete_wall_006 | Dario Barresi, Charlotte Baglioni | 2.0 m |
| 2 | the yard's slabs | Concrete Floor Worn 001, https://polyhaven.com/a/concrete_floor_worn_001 | Dimitrios Savva, Rico Cilliers | 3.0 m |
| 3 | weathered planks | Wood Planks Grey, https://polyhaven.com/a/wood_planks_grey | Rob Tuytel | 1.5 m |
| 4 | rust | Rust Coarse 01, https://polyhaven.com/a/rust_coarse_01 | Dimitrios Savva, Rico Cilliers | 2.2 m |
| 5 | where rust comes through paint | Rusty Metal 02, https://polyhaven.com/a/rusty_metal_02 | Rob Tuytel | 1.0 m |
| 6 | moss | Concrete Moss, https://polyhaven.com/a/concrete_moss | Rob Tuytel | 3.0 m |
| 7 | sheet steel | Metal Plate 02, https://polyhaven.com/a/metal_plate_02 | Rob Tuytel | 2.0 m |

**What was taken:** of each the five JPEG pictures of 1024 x 1024 points called Diffuse, nor_gl, Rough, AO and Displacement, from Poly Haven's own
file server (`dl.polyhaven.org`), 23.5 MB together. Each file's length and MD5 were held against what Poly Haven's interface says.

**What was done to them:**

- Packed in two files, one picture under the other in the order above: `surfaces_colour_height.webp` (colour, and the height as the fourth channel) and
  `surfaces_normal_rough_ao.webp` (the normal's x and y, how rough, how open). Eight by two pictures of 1024 x 1024, saved as WebP with loss (0.92 and 0.94).
- Large light and dark blotches are taken down (by 30 to 45 %), so that the repeats are not seen, and each colour's mean is moved to what the shader reckons with.
- Of number 5 only its pattern is used: the fourth channel says how rusty a point is, and the colour is grey.

**In the game:** Godot packs them as BC7 with smaller copies when it imports them: 11 MB on the graphics card for each file, 22 MB together.

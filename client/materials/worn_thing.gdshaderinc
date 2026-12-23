// What a thing that stands on the ground has beside what worn.gdshaderinc gives everything: it is built of plates, stands out in
// the sun and the rain, and is so big that a side of it would else be one flat colour (client/ThingSurfaces.cs gives the values).
// Lengths are in millimetres here too, whatever the thing's size: only the grids' cells grow with it.

// How much it is handled all over, and not only at the places that say so: a crate is, a silo is not.
uniform float handled : hint_range(0.0, 1.0) = 0.0;
// How much rain runs down it, year after year.
uniform float rained : hint_range(0.0, 1.0) = 0.0;
// How much the sun has bleached what faces up, when hard used.
uniform float fades : hint_range(0.0, 1.0) = 0.0;
// How much plates differ from each other, and one plate from place to place.
uniform float uneven : hint_range(0.0, 1.0) = 0.5;
// 1 where big plates are welded of two.
uniform float welded : hint_range(0.0, 1.0) = 0.0;
// 1 where a torch has left the steel blue and black.
uniform float burnt : hint_range(0.0, 1.0) = 0.0;
// How much of the sky's light still comes in where the sky is not seen: much on a small thing, whose own lit sides are near.
uniform float lit_within : hint_range(0.0, 1.0) = 0.45;

// How wet it is just now, 0 to 1.
uniform float rained_on : hint_range(0.0, 1.0) = 0.0;

varying vec4 borders; // down from the plate's upper border, up from its lower one, and in from either side
varying flat float lot; // the plate's own number of chance
varying flat float is_sheet; // 1 on the broad side of a flat sheet

// The ground's own earth, dry, and what the rain leaves.
const vec3 SOIL = vec3(0.178, 0.124, 0.066);
const vec3 RUN = vec3(0.03, 0.027, 0.022);

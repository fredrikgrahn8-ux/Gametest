shader_type spatial;
// The rim of what was poured on the ground, seen near by: outpost_fine with holes where it has broken away. Holes cost several times as much as all the rest, so nothing else is drawn with it. See outpost.gdshaderinc.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

#define FINE
#define CRUMBLES
#include "outpost.gdshaderinc"

shader_type spatial;
// What was poured on the ground, seen near by: outpost_fine with a rim that has broken away. See outpost.gdshaderinc.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

#define FINE
#define CRUMBLES
#include "outpost.gdshaderinc"

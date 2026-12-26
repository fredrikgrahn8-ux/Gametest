shader_type spatial;
// The outpost's houses and things, with all that there is room for: see outpost.gdshaderinc.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

#define FINE
#include "outpost.gdshaderinc"

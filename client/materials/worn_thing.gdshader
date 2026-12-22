shader_type spatial;
// The light model of surface.gdshader.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

#define PLAIN
#define THING
#include "worn.gdshaderinc"

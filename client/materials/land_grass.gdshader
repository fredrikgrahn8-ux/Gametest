shader_type spatial;
// The match's grass: see highland_grass.gdshaderinc.
render_mode blend_mix, depth_draw_opaque, cull_disabled, specular_disabled, skip_vertex_transform;

#define LAND
#include "highland_grass.gdshaderinc"

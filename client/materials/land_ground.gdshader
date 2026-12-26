shader_type spatial;
// The rules' own ground in the match, which Terrain3D draws, in the highland's surfaces: see highland_ground.gdshaderinc.
render_mode blend_mix, depth_draw_opaque, cull_back, skip_vertex_transform;

#define LAND
#define TERRAIN
#include "highland_ground.gdshaderinc"

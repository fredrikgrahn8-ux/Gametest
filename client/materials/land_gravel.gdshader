shader_type spatial;
// The match's gravel at one's feet: see highland_rock.gdshaderinc.
render_mode blend_mix, depth_draw_opaque, cull_back;

#define LAND
#define GRAVEL
#include "highland_rock.gdshaderinc"

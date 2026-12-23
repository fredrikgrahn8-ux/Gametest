shader_type spatial;
// The cloud over the highland place, on a dome that goes with the camera, so far out that every ridge is before it. It drifts with the wind.
render_mode unshaded, blend_mix, depth_draw_never, cull_front, fog_disabled, shadows_disabled;

#include "highland_cloud.gdshaderinc"

// Where the sun is and how strongly it shines, as the sky has it.
uniform vec3 to_sun = vec3(0.0, 1.0, 0.0);
uniform vec3 sun_light = vec3(1.0);

varying vec3 out_there;

void vertex() {
	out_there = VERTEX;
}

void fragment() {
	vec3 way = normalize(out_there);
	vec4 cloud = way.y > 0.0 ? cloud_along(way, TIME * 0.006, to_sun, sun_light) : vec4(0.0);
	ALBEDO = cloud.rgb;
	ALPHA = cloud.a * (1.0 - overcast);
	if (overcast > 0.0 && way.y > 0.0) {
		vec4 ragged = ragged_along(way, vec2(0.92, 0.39) * TIME * 0.0011);
		ragged.a *= overcast;
		ALPHA = ragged.a + ALPHA * (1.0 - ragged.a);
		ALBEDO = mix(cloud.rgb, ragged.rgb, ragged.a / max(ALPHA, 1e-4));
	}
}

shader_type spatial;
// Mist that lies in the hollows of the rules' ground in the match (client/LandAir.cs gives the values): a sheet that goes with the camera, lies on the ground where it stands out and is lifted over it where it sinks,
// and never higher than MIST_METRES: one who stands has at the most their legs in it. Lengths are in metres.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform, fog_disabled;

#define LAND
#include "highland.gdshaderinc"

uniform sampler2D ground_high : filter_linear, repeat_disable;
uniform sampler2D land_traits : filter_linear_mipmap, repeat_disable;
uniform sampler2D depths : hint_depth_texture, filter_nearest, repeat_disable;
// The highest that it reaches over the ground: LandWeather has the same.
const float MIST_METRES = 0.7;
// So far out the sheet goes.
const float ENDS = 230.0;

varying vec3 at;
varying float thick;
varying flat float clear_of_eye; // 0 when the eye itself is as low as the mist: then one looks along it, and would see its edge as a line

float height_at(vec2 place) {
	return textureLod(ground_high, land_at(place), 0.0).r;
}

void vertex() {
	vec3 place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float here = height_at(place.xz);
	// How deep it lies under what is round it, some way off to each side.
	float around = (height_at(place.xz + vec2(26.0, 0.0)) + height_at(place.xz - vec2(26.0, 0.0)) + height_at(place.xz + vec2(0.0, 26.0)) + height_at(place.xz - vec2(0.0, 26.0))) * 0.25;
	float drifts = textureLod(chance, (place.xz - gusts_gone * 0.5) / 96.0, 0.0).y;
	thick = clamp((around - here) * 0.55 + 0.16 + 0.5 * (drifts - 0.5), 0.0, MIST_METRES) * min(misty * 1.4, 1.0);
	clear_of_eye = smoothstep(MIST_METRES + 0.05, MIST_METRES + 0.75, CAMERA_POSITION_WORLD.y - height_at(CAMERA_POSITION_WORLD.xz));
	place.y = here + thick;
	at = place;
	VERTEX = (VIEW_MATRIX * vec4(place, 1.0)).xyz;
}

void fragment() {
	vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depths, SCREEN_UV).r, 1.0);
	float reach = max(length(behind.xyz / behind.w) - length(VERTEX), 0.0);
	// Along a low look much of it is before what one sees, and straight down little.
	float torn = texture(chance, (at.xz - gusts_gone * 0.7) / 19.0).x * 0.6 + texture(chance, (at.xz - gusts_gone * 0.9) / 6.1).w * 0.4;
	float away = length(VERTEX);
	float veil = 1.0 - exp(-reach * 0.55 * (0.35 + 1.3 * smoothstep(0.3, 0.7, torn)));
	ALBEDO = mist_colour * (0.96 + 0.12 * torn);
	ALPHA = min(misty * 1.4, 1.0) * 0.72 * veil * smoothstep(0.02, 0.3, thick) * smoothstep(0.6, 6.0, away) * clear_of_eye * (1.0 - smoothstep(0.7 * ENDS, 0.97 * ENDS, away));
}

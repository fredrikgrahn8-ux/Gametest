shader_type spatial;
// Rain round the camera on the outpost's page (client/OutpostAir.cs gives the values): thin streaks in a box that goes with the camera, each falling at its own time and place. None falls where the sky is not seen.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled, skip_vertex_transform;

uniform sampler3D around : filter_linear, repeat_disable;
uniform vec3 around_from = vec3(0.0);
uniform vec3 around_size = vec3(1.0);
uniform vec3 tone : source_color = vec3(0.6);
uniform float raining = 0.0;

const vec3 BOX = vec3(15.0, 9.0, 15.0);
const vec3 FALLS = vec3(2.3, -9.5, 1.0);

varying float seen;

void vertex() {
	// VERTEX is its place in the box, UV the streak's own corner.
	vec3 at = VERTEX * BOX + FALLS * TIME * (0.85 + 0.3 * COLOR.r);
	vec3 camera = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
	at = camera + mod(at - camera, BOX) - 0.5 * BOX;
	vec3 there = (at - around_from) / around_size;
	bool inside = all(greaterThan(there, vec3(0.0))) && all(lessThan(there, vec3(1.0)));
	float open = inside ? textureLod(around, there, 0.0).r : 1.0;
	vec3 seen_at = (MODELVIEW_MATRIX * vec4(at, 1.0)).xyz;
	vec3 way = normalize(mat3(MODELVIEW_MATRIX) * FALLS);
	vec3 aside = normalize(cross(way, normalize(seen_at)));
	float away = length(seen_at);
	seen = raining * step(COLOR.r, 0.2 + 0.8 * raining) * smoothstep(0.45, 0.7, open) * smoothstep(0.6, 1.8, away) * (1.0 - smoothstep(4.0, 7.5, away));
	VERTEX = seen_at + way * UV.y * 0.17 + aside * UV.x * max(0.0022, away * 0.0009);
	NORMAL = vec3(0.0, 0.0, 1.0);
}

void fragment() {
	ALBEDO = tone;
	ALPHA = seen * 0.3 * (1.0 - UV.y * UV.y);
}

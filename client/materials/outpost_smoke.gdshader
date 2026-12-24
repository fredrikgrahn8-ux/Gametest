shader_type spatial;
// Smoke from the outpost's flues (client/OutpostAir.cs gives the values): each puff goes up from its own flue, slows, spreads and is taken by the wind. VERTEX is the flue's mouth, UV the puff's corner, UV2 how wide the flue is and how thick
// its smoke, and COLOR the puff's number of chance and its place in the row.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;

uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
uniform vec3 tone : source_color = vec3(0.6);
uniform float wind = 1.0;

const vec3 WIND = vec3(0.92, 0.0, 0.39);
const float SECONDS = 9.0;

varying float age;
varying float thick;
varying vec2 own;

void vertex() {
	age = fract(COLOR.g + TIME / SECONDS);
	float round_ = COLOR.r * 6.28 + floor(COLOR.g + TIME / SECONDS) * 2.4;
	vec4 sway = textureLod(chance, vec2(TIME * 0.02 + COLOR.r * 0.1, VERTEX.x * 0.07), 0.0) - 0.5;
	float rises = 3.4 * (1.0 - exp(-1.9 * age)) / (1.0 + 0.5 * wind);
	vec3 at = VERTEX + vec3(0.0, rises, 0.0) + WIND * wind * (1.0 + 0.8 * sway.x) * 7.5 * age * age + vec3(sway.y, 0.4 * sway.z, sway.w) * 1.6 * age;
	float size = UV2.x * 1.3 + 1.9 * pow(age, 0.8) * (0.8 + 0.4 * COLOR.r);
	thick = UV2.y * clamp(age * 14.0, 0.0, 1.0) * pow(1.0 - age, 1.6) * mix(1.0, 0.28, smoothstep(0.0, 0.25, age));
	vec2 turned = mat2(vec2(cos(round_), sin(round_)), vec2(-sin(round_), cos(round_))) * UV;
	VERTEX = (MODELVIEW_MATRIX * vec4(at, 1.0)).xyz;
	VERTEX.xy += turned * size;
	NORMAL = vec3(0.0, 0.0, 1.0);
	own = UV + COLOR.r * 7.0;
}

void fragment() {
	float r = length(UV);
	vec4 lumps = texture(chance, own * 0.16 + age * 0.05);
	float body = (1.0 - smoothstep(0.15, 1.0, r + 0.7 * (lumps.x - 0.5) + 0.35 * (lumps.y - 0.5)));
	ALBEDO = tone * (0.86 + 0.3 * lumps.z);
	ALPHA = clamp(body * thick * 0.5, 0.0, 1.0);
}

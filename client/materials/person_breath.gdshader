shader_type spatial;
// A breath in cold air (client/PersonAir.cs gives the values): a small cloud before the mouth that grows, thins and is gone. The square always faces the eye.
render_mode specular_disabled, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

// How far gone it is, 0 to 1, how thick it is, and how wide in metres.
instance uniform float gone = 1.0;
instance uniform float thick = 0.0;
instance uniform float wide = 0.1;
instance uniform float seed = 0.0;
uniform vec3 colour : source_color = vec3(0.74, 0.76, 0.78);

float chance(vec2 p) {
	p = fract(p * vec2(0.1031, 0.11369));
	p += dot(p, p.yx + 19.19);
	return fract((p.x + p.y) * p.x);
}

float drift(vec2 p) {
	vec2 i = floor(p);
	vec2 f = p - i;
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(chance(i), chance(i + vec2(1.0, 0.0)), f.x), mix(chance(i + vec2(0.0, 1.0)), chance(i + vec2(1.0, 1.0)), f.x), f.y);
}

void vertex() {
	vec4 at = MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0);
	at.xy += VERTEX.xy * wide;
	POSITION = PROJECTION_MATRIX * at;
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float round_ = 1.0 - smoothstep(0.1, 1.0, length(p));
	vec2 at = p * 1.7 + vec2(seed * 7.0 + 20.0, seed * 3.0 + 20.0 - gone * 0.8);
	float torn = 0.6 * drift(at * 2.0) + 0.4 * drift(at * 5.0);
	ALBEDO = colour;
	ALPHA = clamp(thick * round_ * smoothstep(0.1, 0.8, torn + 0.35 * round_), 0.0, 1.0);
	// So thin a cloud lets most of the sky's light through and gives back little of it: without a sun or a lamp on it, it is hardly there.
	AO = 0.5;
	AO_LIGHT_AFFECT = 0.0;
	NORMAL = normalize(mat3(VIEW_MATRIX) * vec3(0.0, 1.0, 0.0));
}

// The light goes through a cloud, and it is lit from every side.
void light() {
	DIFFUSE_LIGHT += 0.6 * ATTENUATION * LIGHT_COLOR / PI;
}

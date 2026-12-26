shader_type spatial;
render_mode cull_disabled;

// A plain undersuit: a shirt and long trousers of soft wool in two undyed shades. Its picture coordinates are metres round the limb and along it. In the
// form's own colour: how much of the sky a hollow sees (red), and how far it is under the shirt's hem (green, 0.5 at the hem, 20 cm for 1).

uniform vec3 shirt : source_color = vec3(0.350, 0.332, 0.298);
uniform vec3 trousers : source_color = vec3(0.235, 0.232, 0.224);

// How coarse the wool's nap is.
const float NAP = 0.0016;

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

vec2 slope(vec2 p) {
	const float e = 0.25;
	return vec2(drift(p + vec2(e, 0.0)) - drift(p - vec2(e, 0.0)), drift(p + vec2(0.0, e)) - drift(p - vec2(0.0, e))) / (2.0 * e);
}

void fragment() {
	// Away from nought, where the chance would be the same on both sides.
	vec2 at = UV + vec2(3.0, 5.0);
	// What is finer than a point of the picture would only shimmer.
	float near = clamp(1.3 - 0.9 * max(fwidth(at.x), fwidth(at.y)) / NAP, 0.0, 1.0);
	// Under the hem it is the trousers'; the shirt lies over them, with a doubled edge and a line of shade below it.
	float under = (COLOR.g - 0.5) * 0.2;
	float soft = max(fwidth(under), 0.0006);
	float below = smoothstep(-soft, soft, under);
	float band = 1.0 - smoothstep(0.0, 0.002, abs(under + 0.024) - 0.0012);
	float edge = below * (1.0 - smoothstep(0.0, 0.014, under));
	float worn = drift(at * 16.0) * 0.6 + drift(at * 47.0) * 0.4;
	float nap = drift(at / NAP) - 0.5;
	vec3 colour = mix(shirt, trousers, below);
	colour *= (0.92 + 0.16 * worn) * (1.0 + 0.16 * near * nap) * (1.0 - 0.45 * edge) * (1.0 - 0.25 * band * near);
	ALBEDO = colour * mix(0.55, 1.0, COLOR.r);
	AO = COLOR.r;
	AO_LIGHT_AFFECT = 0.25;
	// Soft wrinkles, for wool that has been worn for a day.
	vec2 fold = slope(at * vec2(9.0, 26.0)) * vec2(0.05, 0.16) + slope(at / NAP) * 0.16 * near;
	NORMAL_MAP = vec3(clamp(0.5 - 0.5 * fold, 0.0, 1.0), 1.0);
	ROUGHNESS = 0.96;
	SPECULAR = 0.12;
	if (!FRONT_FACING) {
		// Inside a cuff or a collar, where one else would see the sky through it.
		ALBEDO *= 0.12;
		SPECULAR = 0.0;
	}
}

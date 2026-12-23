shader_type spatial;

// A plain undersuit: a shirt and long trousers of ribbed wool in two undyed shades. Its picture coordinates are metres round the limb and along it. In the
// form's own colour: how much of the sky a hollow sees (red), and how far it is under the shirt's hem (green, 0.5 at the hem, 20 cm for 1).

uniform vec3 shirt : source_color = vec3(0.350, 0.332, 0.298);
uniform vec3 trousers : source_color = vec3(0.235, 0.232, 0.224);

const float RIB = 0.0034;
const float ROW = 0.0026;

float chance(vec2 p) {
	return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

float drift(vec2 p) {
	vec2 i = floor(p);
	vec2 f = p - i;
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(chance(i), chance(i + vec2(1.0, 0.0)), f.x), mix(chance(i + vec2(0.0, 1.0)), chance(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 at = UV;
	// What is finer than a point of the picture would only shimmer.
	float near = clamp(1.25 - 2.2 * max(fwidth(at.x) / RIB, fwidth(at.y) / ROW), 0.0, 1.0);
	// Where the wool would have to be stretched to lie as its coordinates say, there are no ribs to be seen.
	float stretch = length(fwidth(VERTEX)) / max(length(fwidth(at)), 1e-6);
	near *= smoothstep(0.55, 0.8, stretch) * (1.0 - smoothstep(1.25, 1.6, stretch));
	vec2 t = vec2(at.x / RIB, at.y / ROW);
	vec2 slope = vec2(cos(TAU * t.x), 0.55 * cos(TAU * t.y + PI * cos(TAU * t.x))) * near;
	// Under the hem it is the trousers'; the shirt lies over them, with a doubled edge and a line of shade below it.
	float under = (COLOR.g - 0.5) * 0.2;
	float soft = max(fwidth(under), 0.0006);
	float below = smoothstep(-soft, soft, under);
	float band = 1.0 - smoothstep(0.0, 0.002, abs(under + 0.024) - 0.0012);
	float edge = below * (1.0 - smoothstep(0.0, 0.014, under));
	float worn = drift(at * 16.0) * 0.6 + drift(at * 47.0) * 0.4;
	vec3 colour = mix(shirt, trousers, below);
	colour *= (0.90 + 0.20 * worn) * (1.0 + 0.08 * near * sin(TAU * t.x)) * (1.0 - 0.45 * edge) * (1.0 - 0.25 * band * near);
	ALBEDO = colour * mix(0.55, 1.0, COLOR.r);
	AO = COLOR.r;
	AO_LIGHT_AFFECT = 0.25;
	// Soft wrinkles, for wool that has been worn for a day.
	vec2 w = at * vec2(9.0, 26.0);
	float e = 0.12;
	vec2 fold = vec2(drift(w + vec2(e, 0.0)) - drift(w - vec2(e, 0.0)), drift(w + vec2(0.0, e)) - drift(w - vec2(0.0, e))) / (2.0 * e);
	NORMAL_MAP = vec3(clamp(0.5 - 0.5 * (slope * 0.32 + fold * vec2(0.05, 0.16)), 0.0, 1.0), 1.0);
	ROUGHNESS = 0.96;
	SPECULAR = 0.12;
}

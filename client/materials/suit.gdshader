shader_type spatial;
render_mode cull_disabled;

// Every cloth, leather and metal of a suit. What is where lies in the form's own colour (red); how each is folded, sewn and worn in the suit's two pictures;
// and the weave itself in sixteen small squares that all suits have in common. Wear, water and mud each go from 0 to 1 and come where they come first: wear on
// ridges, edges and where something rubs, rain on what is turned to the sky, mud from below.

uniform sampler2D form_map : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D made_map : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2DArray weaves : filter_linear_mipmap_anisotropic, repeat_enable;

// Each stuff's own colour, the colour where it is worn, and that of what is fastened on it: latches, stripes, and the glass in what is hard.
uniform vec3 whole[16] : source_color;
uniform vec3 bared[16] : source_color;
uniform vec3 sewn[16] : source_color;

uniform float wear : hint_range(0.0, 1.0) = 0.35;
uniform float wet : hint_range(0.0, 1.0) = 0.0;
uniform float mud : hint_range(0.0, 1.0) = 0.25;
// How strongly the suit's glass is lit: nought for one who wants not to be seen.
uniform float lit : hint_range(0.0, 1.0) = 1.0;
// Metres a second, in the world.
uniform vec3 wind = vec3(0.6, 0.0, 0.3);

// In order: waxed cloth, heat-mirror cloth, ribbed seal, wool, blanket, leather, canvas, felt, sheet steel, brass, rubber, glove leather, knitted wool.
// How large a square of the weave is, in metres.
const float SIZE[16] = { 0.030, 0.028, 0.026, 0.034, 0.050, 0.055, 0.032, 0.050, 0.110, 0.030, 0.050, 0.050, 0.060, 0.06, 0.09, 0.09 };
const float ROUGH[16] = { 0.74, 0.52, 0.72, 0.95, 0.96, 0.52, 0.90, 0.95, 0.50, 0.38, 0.88, 0.58, 0.97, 1.0, 1.0, 1.0 };
const float WORN_ROUGH[16] = { 0.92, 0.66, 0.60, 0.90, 0.95, 0.70, 0.92, 0.88, 0.36, 0.26, 0.92, 0.42, 0.95, 1.0, 1.0, 1.0 };
// How much water it takes up: what takes up much goes dark and stays dull, what takes up little shines, and the drops stand on it.
const float DRINKS[16] = { 0.42, 0.25, 0.35, 0.95, 0.9, 0.55, 0.92, 0.80, 0.0, 0.0, 0.15, 0.55, 0.95, 1.0, 1.0, 1.0 };
// How its nap catches the light from behind.
const float NAP[16] = { 0.0, 0.0, 0.0, 0.30, 0.45, 0.0, 0.04, 0.14, 0.0, 0.0, 0.0, 0.0, 0.45, 0.0, 0.0, 0.0 };
const vec3 EARTH = vec3(0.098, 0.070, 0.045);
const float DROPS_SMALL = 13.0;
const float DROPS_LARGE = 14.0;
const float EARTHY = 15.0;

varying flat int stuff;
varying float loose;
varying float tint;

void vertex() {
	stuff = clamp(int(COLOR.r * 16.0), 0, 15);
	loose = COLOR.b;
	tint = COLOR.a;
	// The wind only shakes the cloth's edge: what moves the whole of it are the suit's own bones.
	vec3 here = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 blows = (vec4(wind, 0.0) * MODEL_MATRIX).xyz;
	float hard = min(length(wind), 12.0);
	float shake = sin(TIME * (3.1 + 0.55 * hard) + dot(here, vec3(5.3, 3.1, 6.1))) * 0.6 + sin(TIME * (7.3 + 1.1 * hard) + dot(here, vec3(-11.0, 7.0, 9.0))) * 0.4;
	VERTEX += (NORMAL * 0.0016 * hard * shake + blows * 0.0007 * (1.0 + shake)) * COLOR.g * COLOR.g;
}

// Where something has come when there is so much of it, and the picture says how early it comes there. Water comes everywhere in the end; wear and mud do not.
float come(float early, float much, float soft) {
	float edge = 1.0 - much * (1.0 + soft);
	return smoothstep(edge, edge + soft, early) * smoothstep(0.0, 0.02, much);
}

// The weave lies another way in its own square than the folds do in their picture: its slope is turned to theirs.
vec2 turned(vec2 fine, vec2 on, vec2 cloth) {
	mat2 a = mat2(dFdx(on), dFdy(on));
	mat2 b = mat2(dFdx(cloth), dFdy(cloth));
	float whole_of = determinant(a);
	if (abs(whole_of) < 1e-14) {
		return fine;
	}
	vec2 along = b * (inverse(a) * vec2(1.0, 0.0));
	along /= max(length(along), 1e-9);
	vec2 beside = vec2(-along.y, along.x) * (determinant(b) * whole_of < 0.0 ? -1.0 : 1.0);
	vec2 down = vec2(fine.x, -fine.y);
	return vec2(dot(down, along), -dot(down, beside));
}

void fragment() {
	vec4 form = texture(form_map, UV);
	vec4 made = texture(made_map, UV);
	int k = stuff;
	// Neither picture has a point that is quite clear, for the file forgets what stands in such.
	form.a = clamp((1.0 - form.a) / 0.75, 0.0, 1.0);
	made.a = clamp((made.a - 0.1) / 0.9, 0.0, 1.0);
	vec4 weave = texture(weaves, vec3(UV2 / SIZE[k], float(k)));
	bool inside = !FRONT_FACING;

	float grain = weave.b - 0.5;
	float worn = come(clamp(made.g + 0.30 * grain * made.g, 0.0, 1.0), wear * (1.0 - 0.38 * wear), 0.45);
	vec3 colour = mix(whole[k], bared[k], worn);
	colour = mix(colour, sewn[k], form.a);
	colour *= tint * made.r * 2.0 * (1.0 + (k == 0 ? 0.30 : 0.55) * grain);
	float rough = mix(ROUGH[k], WORN_ROUGH[k], worn) + (weave.a - 0.6) * 0.35;
	float metal = (k == 8 ? worn : k == 9 ? 1.0 : k == 1 ? 0.35 : 0.0) * (1.0 - form.a);
	// Glass in what is hard. Where the picture is brighter than paint can be, the glass is lit.
	float pane = k == 8 ? form.a : 0.0;
	float shines = pane * smoothstep(0.62, 0.92, made.r) * lit;
	colour = mix(colour, sewn[8] * made.r * 2.0, pane);
	rough = mix(rough, 0.16, pane);
	rough = mix(rough, 0.42, form.a * (k == 0 || k == 5 || k == 6 ? 1.0 : 0.0));

	// The weave is laid on the folds. It has no more form than one can see from there: the smaller pictures of it are flat.
	vec2 slope = (form.rg - 0.5) * 2.0;
	vec2 fine = (weave.rg - 0.5) * 2.0;

	// Water.
	float drinks = DRINKS[k] * (1.0 - 0.6 * form.a);
	float soaked = come(made.a, wet, 0.5);
	colour *= mix(1.0, mix(0.88, 0.54, drinks), soaked);
	rough = mix(rough, mix(0.24, 0.72, drinks), soaked);
	fine *= 1.0 - 0.6 * soaked * (1.0 - drinks);
	float standing = soaked * clamp(1.4 - 1.5 * drinks, 0.0, 1.0);
	if (standing > 0.01) {
		vec4 small = texture(weaves, vec3(UV2 / 0.055, DROPS_SMALL));
		vec4 large = texture(weaves, vec3(UV2 / 0.085 + 0.37, DROPS_LARGE));
		float some = smoothstep(0.35, 0.95, wet);
		vec2 drops = (small.rg - 0.5) * 2.0 + (large.rg - 0.5) * 2.0 * some;
		fine += drops * 0.75 * standing;
		rough = mix(rough, 0.07, clamp(small.b + large.b * some, 0.0, 1.0) * standing * 0.9);
	}

	// Mud: dry it is pale and dull, wet it is dark.
	vec4 clod = texture(weaves, vec3(UV2 / SIZE[15], EARTHY));
	float earth = come(clamp(made.b * (0.75 + 0.5 * clod.b), 0.0, 1.0), mud * (1.0 - 0.38 * mud), 0.30);
	colour = mix(colour, EARTH * mix(1.15, 0.48, wet) * (0.75 + 0.5 * clod.b), earth * 0.92);
	rough = mix(rough, mix(0.97, 0.45, wet), earth);
	metal *= 1.0 - earth;
	shines *= 1.0 - earth;
	fine = mix(fine, (clod.rg - 0.5) * 2.0, earth);

	if (inside) {
		// The other side of a loose cloth is its lining; of anything else one sees only the dark.
		colour = loose > 0.5 ? whole[1] * (1.0 + 0.4 * grain) * mix(1.0, 0.6, wet) : whole[1] * 0.25;
		rough = loose > 0.5 ? 0.52 : 0.9;
		metal = loose > 0.5 ? 0.35 : 0.0;
		shines = 0.0;
		slope.x = -slope.x;
	}

	slope += turned(fine, UV, UV2);
	float steep = max(length(slope), 0.0001);
	slope *= min(steep, 0.94) / steep;
	NORMAL_MAP = vec3(slope * 0.5 + 0.5, 1.0);
	ALBEDO = max(colour, vec3(0.004)) * mix(0.55, 1.0, form.b);
	AO = form.b;
	AO_LIGHT_AFFECT = 0.35;
	ROUGHNESS = clamp(rough, 0.05, 1.0);
	METALLIC = metal;
	EMISSION = vec3(0.50, 0.66, 0.56) * shines * 0.35;
	SPECULAR = mix(0.35, 0.5, max(soaked, float(k == 5 || k == 11 || k == 0)));
	RIM = NAP[k] * (1.0 - 0.7 * soaked) * (1.0 - earth);
	RIM_TINT = 0.75;
}

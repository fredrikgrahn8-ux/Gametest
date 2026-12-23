shader_type spatial;
render_mode cull_disabled;

// Every cloth, leather and metal of a suit. What is where lies in the form's own colour (red); how each is folded, sewn and worn in the suit's two pictures;
// and the weave itself in sixteen small squares that all suits have in common. Wear, water and mud each go from 0 to 1 and come where they come first: wear on
// ridges, edges and where something rubs, rain on what is turned to the sky, mud from below.

uniform sampler2D form_map : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D made_map : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2DArray weaves : filter_linear_mipmap_anisotropic, repeat_enable;

// Each stuff's own colour, the colour where it is worn, and that of what else is on it: mirror cloth, wire, stripes, the glass in sheet, the signal colour on shells.
uniform vec3 whole[16] : source_color;
uniform vec3 bared[16] : source_color;
uniform vec3 sewn[16] : source_color;

uniform float wear : hint_range(0.0, 1.0) = 0.35;
uniform float wet : hint_range(0.0, 1.0) = 0.0;
uniform float mud : hint_range(0.0, 1.0) = 0.25;
// How strongly the suit's glass is lit: nought for one who wants not to be seen.
uniform float lit : hint_range(0.0, 1.0) = 1.0;
// How strongly its lamp shines.
uniform float lamp : hint_range(0.0, 1.0) = 0.0;
// Metres a second, in the world.
uniform vec3 wind = vec3(0.6, 0.0, 0.3);

// In order: the coat's membrane, heat-mirror cloth, ribbed seal, cloth, filled cloth, the boots' mould, pack cloth, the hat's mould, sheet, bare metal, rubber, glove, knitted, the cape's membrane, pressed shell, a patch.
const int LAYER[16] = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 8, 6 };
// How large a square of the weave is, in metres.
const float SIZE[16] = { 0.036, 0.060, 0.026, 0.034, 0.050, 0.040, 0.032, 0.040, 0.110, 0.030, 0.050, 0.050, 0.060, 0.036, 0.130, 0.032 };
const float ROUGH[16] = { 0.62, 0.36, 0.72, 0.92, 0.96, 0.66, 0.88, 0.78, 0.50, 0.38, 0.84, 0.62, 0.97, 0.66, 0.58, 0.88 };
const float WORN_ROUGH[16] = { 0.80, 0.52, 0.60, 0.90, 0.95, 0.80, 0.92, 0.88, 0.36, 0.30, 0.90, 0.46, 0.95, 0.82, 0.76, 0.92 };
// How much water it takes up: what takes up much goes dark and stays dull; on what takes up none the water stands in beads and runs off.
const float DRINKS[16] = { 0.10, 0.05, 0.35, 0.90, 0.9, 0.10, 0.62, 0.12, 0.0, 0.0, 0.15, 0.50, 0.95, 0.10, 0.0, 0.62 };
// How its nap catches the light from behind.
const float NAP[16] = { 0.0, 0.0, 0.0, 0.22, 0.45, 0.0, 0.04, 0.0, 0.0, 0.0, 0.0, 0.0, 0.45, 0.0, 0.0, 0.04 };
const vec3 EARTH = vec3(0.098, 0.070, 0.045);
const float DROPS_SMALL = 13.0;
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

float chance(vec2 at) {
	return fract(sin(dot(at, vec2(127.1, 311.7))) * 43758.5453);
}

// Water that runs down in lines: how steep it is across, and how much of it is there. Along is told in metres, more the farther down.
vec2 runs(vec2 at, float wide, float seen) {
	float lane = floor(at.x / wide);
	float luck = chance(vec2(lane, 3.0));
	float x = (fract(at.x / wide) - 0.5) * wide - (luck - 0.5) * 0.5 * wide - sin(at.y * (38.0 + 30.0 * luck) + luck * 40.0) * 0.0011;
	float gone = at.y * (1.6 + luck) - TIME * (0.05 + 0.20 * luck * luck) + luck * 17.0;
	float part = fract(gone);
	// A drop goes first and leaves a line behind it that grows thin.
	float line = part * part * step(0.35, chance(vec2(lane, floor(gone))));
	float half_wide = 0.0007 + 0.0014 * smoothstep(0.965, 0.99, part);
	// From afar a line is thinner than what one sees of it, and grows faint instead of flickering.
	float drawn = max(half_wide, seen);
	float over = clamp(1.0 - abs(x) / drawn, 0.0, 1.0) * half_wide / drawn;
	return vec2(-sign(x) * over * line, over * line);
}

void fragment() {
	vec4 form = texture(form_map, UV);
	vec4 made = texture(made_map, UV);
	int k = stuff;
	// Neither picture has a point that is quite clear, for the file forgets what stands in such.
	form.a = clamp((1.0 - form.a) / 0.75, 0.0, 1.0);
	made.a = clamp((made.a - 0.1) / 0.9, 0.0, 1.0);
	vec4 weave = texture(weaves, vec3(UV2 / SIZE[k], float(LAYER[k])));
	bool inside = !FRONT_FACING;

	float grain = weave.b - 0.5;
	float worn = come(clamp(made.g + 0.30 * grain * made.g, 0.0, 1.0), wear * (1.0 - 0.38 * wear), 0.45);
	vec3 colour = mix(whole[k], bared[k], worn);
	colour = mix(colour, sewn[k], form.a);
	colour *= tint * made.r * 2.0 * (1.0 + (k == 0 || k == 13 || k == 14 ? 0.18 : 0.45) * grain);
	float rough = mix(ROUGH[k], WORN_ROUGH[k], worn) + (weave.a - 0.6) * 0.35;
	float metal = (k == 8 ? worn : k == 9 ? 1.0 : k == 1 ? 0.35 : 0.0) * (1.0 - form.a);
	// Glass in what is hard. Where the picture is brighter than paint can be, the glass is lit.
	float pane = k == 8 ? form.a : 0.0;
	float shines = pane * smoothstep(0.62, 0.92, made.r) * lit;
	float lamps = pane * smoothstep(0.53, 0.555, made.r) * (1.0 - smoothstep(0.60, 0.62, made.r)) * lamp;
	colour = mix(colour, sewn[8] * made.r * 2.0, pane);
	rough = mix(rough, 0.16, pane);
	// Where an edge of the coat or the cape is turned out one sees the mirror cloth.
	float mirror = k == 0 || k == 13 ? form.a : 0.0;
	rough = mix(rough, 0.34 + 0.2 * worn, mirror);
	metal = max(metal, 0.55 * mirror);

	// The weave is laid on the folds. It has no more form than one can see from there: the smaller pictures of it are flat.
	vec2 slope = (form.rg - 0.5) * 2.0;
	vec2 fine = (weave.rg - 0.5) * 2.0 * (1.0 - 0.9 * pane);

	// Water. A coat that sheds it is a little darker and smooth under a thin film; beads stand on what is turned up, and on what hangs it runs down in lines.
	float drinks = DRINKS[k] * (1.0 - 0.6 * form.a);
	float soaked = come(made.a, wet, 0.5);
	vec3 faces = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	vec3 here = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float falls = dFdx(here.y) * dFdx(UV2.y) + dFdy(here.y) * dFdy(UV2.y) > 0.0 ? -1.0 : 1.0;
	colour *= mix(1.0, mix(0.70, 0.50, drinks), soaked);
	rough = mix(rough, mix(0.40, 0.72, drinks), soaked);
	fine *= 1.0 - 0.75 * soaked * (1.0 - drinks);
	float sheds = soaked * clamp(1.0 - 1.6 * drinks, 0.0, 1.0);
	if (sheds > 0.01) {
		vec4 small = texture(weaves, vec3(UV2 / 0.030, DROPS_SMALL));
		float stands = sheds * smoothstep(0.05, 0.55, faces.y) * smoothstep(0.25, 0.8, wet);
		fine += (small.rg - 0.5) * 2.0 * 0.42 * stands;
		rough = mix(rough, 0.18, small.b * stands * 0.8);
		float seen = length(vec2(dFdx(UV2.x), dFdy(UV2.x)));
		vec2 run = runs(vec2(UV2.x, UV2.y * falls), 0.013, seen) + runs(vec2(UV2.x + 0.37, UV2.y * falls + 0.21), 0.021, seen);
		float hangs = sheds * (1.0 - smoothstep(0.35, 0.75, abs(faces.y))) * smoothstep(0.35, 0.9, wet);
		fine.x += run.x * 0.65 * hangs;
		rough = mix(rough, 0.12, clamp(run.y, 0.0, 1.0) * hangs);
	}

	// Mud: dry it is pale and dull, wet it is dark.
	vec4 clod = texture(weaves, vec3(UV2 / SIZE[15], EARTHY));
	float earth = come(clamp(made.b * (0.75 + 0.5 * clod.b), 0.0, 1.0), mud * (1.0 - 0.38 * mud), 0.55);
	colour = mix(colour, EARTH * mix(1.15, 0.48, wet) * (0.75 + 0.5 * clod.b), earth * 0.86);
	rough = mix(rough, mix(0.97, 0.45, wet), earth);
	metal *= 1.0 - earth;
	shines *= 1.0 - earth;
	lamps *= 1.0 - earth;
	fine = mix(fine, (clod.rg - 0.5) * 2.0, earth);

	if (inside) {
		// The other side of a loose cloth is its lining; of anything else one sees only the dark.
		vec4 foil = texture(weaves, vec3(UV2 / SIZE[1], 1.0));
		colour = loose > 0.5 ? whole[1] * (0.85 + 0.4 * foil.b) * mix(1.0, 0.8, wet) : whole[1] * 0.25;
		fine = (foil.rg - 0.5) * 2.0;
		rough = loose > 0.5 ? 0.38 : 0.9;
		metal = loose > 0.5 ? 0.5 : 0.0;
		shines = lamps = 0.0;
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
	EMISSION = vec3(0.50, 0.66, 0.56) * shines * 0.35 + vec3(1.0, 0.90, 0.74) * lamps * 9.0;
	SPECULAR = mix(0.38, 0.5, max(soaked, float(k == 8 || k == 9)));
	RIM = NAP[k] * (1.0 - 0.7 * soaked) * (1.0 - earth);
	RIM_TINT = 0.75;
}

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
// How much of what falls on it the lining throws back: mirror cloth all, wool nothing.
uniform float mirrors : hint_range(0.0, 1.0) = 1.0;
// How plainly one sees the threads of its cloth, and how much its leather shines.
uniform float weave_seen : hint_range(0.0, 1.0) = 1.0;
uniform float greased : hint_range(0.0, 1.0) = 0.0;

uniform float wear : hint_range(0.0, 1.0) = 0.35;
uniform float wet : hint_range(0.0, 1.0) = 0.0;
uniform float mud : hint_range(0.0, 1.0) = 0.25;
// How strongly the suit's glass is lit: nought for one who wants not to be seen.
uniform float lit : hint_range(0.0, 1.0) = 1.0;
// How much is left in its cells: so many of the five marks in each one's window are lit.
uniform float charge : hint_range(0.0, 1.0) = 0.6;
// How strongly its lamp shines.
uniform float lamp : hint_range(0.0, 1.0) = 0.0;
// Metres a second, in the world.
uniform vec3 wind = vec3(0.6, 0.0, 0.3);

// In order: the coat's membrane, heat-mirror cloth, ribbed seal, cloth, filled cloth, the boots' mould, pack cloth, the hat's mould, sheet, bare metal, rubber, glove, knitted, the cape's membrane, pressed shell, a patch.
const int LAYER[16] = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 8, 6 };
// How large a square of the weave is, in metres.
const float SIZE[16] = { 0.036, 0.060, 0.026, 0.034, 0.050, 0.040, 0.032, 0.040, 0.110, 0.030, 0.050, 0.050, 0.060, 0.036, 0.130, 0.032 };
const float ROUGH[16] = { 0.90, 0.40, 0.80, 0.95, 0.96, 0.66, 0.92, 0.86, 0.56, 0.44, 0.84, 0.70, 0.97, 0.92, 0.60, 0.92 };
const float WORN_ROUGH[16] = { 0.86, 0.55, 0.74, 0.92, 0.95, 0.80, 0.94, 0.90, 0.50, 0.40, 0.90, 0.68, 0.95, 0.90, 0.60, 0.94 };
// How much water it takes up: what takes up much goes dark and stays dull; on what takes up none the water stands in beads and runs off.
const float DRINKS[16] = { 0.80, 0.05, 0.70, 0.95, 0.9, 0.10, 0.85, 0.80, 0.0, 0.0, 0.15, 0.65, 0.95, 0.80, 0.0, 0.85 };
// How its nap catches the light from behind.
const float NAP[16] = { 0.0, 0.0, 0.0, 0.10, 0.30, 0.0, 0.04, 0.0, 0.0, 0.0, 0.0, 0.0, 0.35, 0.0, 0.0, 0.04 };
const vec3 EARTH = vec3(0.066, 0.053, 0.040);
const float DROPS_SMALL = 13.0;
const float EARTHY = 15.0;

varying flat int stuff;
varying float loose;
varying float tint;

void vertex() {
	stuff = clamp(int(COLOR.r * 16.0), 0, 15);
	// Of a cell it is not cloth's looseness but how high up along it one is.
	loose = COLOR.b;
	tint = COLOR.a;
	// The wind only shakes the cloth's edge: what moves the whole of it are the suit's own bones.
	vec3 here = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 blows = (vec4(wind, 0.0) * MODEL_MATRIX).xyz;
	// The wind makes the swing greater and never the pace: that is multiplied by the time since the start, and late in an evening the cloth would race whenever the wind changed. Turns a second, whole in the hour after which TIME starts again.
	float shake = sin(TAU * 0.75 * TIME + dot(here, vec3(5.3, 3.1, 6.1))) * 0.6 + sin(TAU * 1.6 * TIME + dot(here, vec3(-11.0, 7.0, 9.0))) * 0.4;
	// All that stands in one place goes the same way: along the wind and not along its own normal, or a sharp fold, which has two, would open into a slit.
	VERTEX += blows * (0.0007 + 0.0020 * shake) * COLOR.g * COLOR.g;
	// The sun's shadow is drawn from a little inside, or where the sun only grazes it the suit lays stripes of shade on itself. Its picture is the only one here without a perspective.
	VERTEX -= PROJECTION_MATRIX[3][3] > 0.5 ? NORMAL * 0.006 : vec3(0.0);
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
	// So many drops in the hour after which TIME starts again.
	float turns = floor(180.0 + 720.0 * luck * luck);
	float gone = at.y * (1.6 + luck) - TIME / 3600.0 * turns + luck * 17.0;
	float part = fract(gone);
	// A drop goes first and leaves a line behind it that grows thin.
	float line = part * part * step(0.35, chance(vec2(lane, mod(floor(gone), turns))));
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
	vec4 foil = texture(weaves, vec3(UV2 / SIZE[1], 1.0));
	bool inside = !FRONT_FACING;

	float threads = k == 8 || k == 9 ? 1.0 : weave_seen;
	float hide = k == 5 ? greased : 0.0;
	float grain = (weave.b - 0.5) * threads;
	float worn = come(clamp(made.g + 0.30 * grain * made.g, 0.0, 1.0), wear * (1.0 - 0.38 * wear), 0.45);
	vec3 colour = mix(whole[k], bared[k], worn);
	colour = mix(colour, sewn[k], form.a);
	colour *= tint * made.r * 2.0 * (1.0 + (k == 14 ? 0.18 : 0.45) * grain);
	float rough = mix(ROUGH[k], WORN_ROUGH[k], worn) + (weave.a - 0.6) * 0.35 - 0.16 * hide * (1.0 - 0.6 * worn);
	float metal = (k == 8 ? worn : k == 9 ? 1.0 : k == 1 ? 0.35 : 0.0) * (1.0 - form.a);
	// Glass in what is hard. Where the picture is brighter than paint can be, the glass is lit.
	float pane = k == 8 ? form.a : 0.0;
	float shines = pane * smoothstep(0.62, 0.92, made.r) * lit;
	// The marks are 6.5 mm apart on a cell of 78 mm, which is told from 0.05 at its foot to 0.45 at its head.
	bool cell = k == 8 && loose > 0.02 && loose < 0.48;
	float mark = floor((((loose - 0.05) / 0.40 - 0.5) * 78.0 + 11.0) / 6.5 + 0.5);
	shines *= cell && mark >= ceil(charge * 5.0 - 0.01) ? 0.0 : 1.0;
	float lamps = pane * smoothstep(0.53, 0.555, made.r) * (1.0 - smoothstep(0.60, 0.62, made.r)) * lamp;
	colour = mix(colour, sewn[8] * made.r * 2.0, pane);
	// A pane that sand has gone over is dull.
	rough = mix(rough, 0.16 + 0.42 * smoothstep(0.55, 0.95, made.g), pane);
	// Where an edge of the coat or the cape is turned out one sees the mirror cloth.
	float mirror = k == 0 || k == 13 ? form.a * mirrors : 0.0;
	rough = mix(rough, 0.40 + 0.2 * worn, mirror);
	metal = max(metal, 0.60 * mirror);

	// The weave is laid on the folds. It has no more form than one can see from there: the smaller pictures of it are flat.
	vec2 slope = (form.rg - 0.5) * 2.0;
	vec2 fine = (weave.rg - 0.5) * 2.0 * (1.0 - 0.9 * pane) * (k == 0 || k == 13 ? 1.2 : 1.0) * (0.4 + 0.6 * threads);
	fine = mix(fine, (foil.rg - 0.5) * 2.0, mirror);

	// Water. Cloth drinks it and goes dark, where it is turned to the sky first and long before the rest, and stays dull but for small spots where it is full; what is hard
	// is a little darker and smooth under a thin film, with beads on what is turned up and lines that run down what hangs.
	float drinks = DRINKS[k] * (1.0 - 0.6 * form.a);
	float soaked = mix(come(made.a, wet, 0.5), smoothstep(0.86 - 0.40 * wet, 1.08 - 0.40 * wet, made.a + 0.10 * grain) * smoothstep(0.0, 0.15, wet), step(0.5, drinks));
	vec3 faces = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	vec3 here = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float falls = dFdx(here.y) * dFdx(UV2.y) + dFdy(here.y) * dFdy(UV2.y) > 0.0 ? -1.0 : 1.0;
	colour *= mix(1.0, mix(0.74, 0.66, drinks), soaked);
	rough = mix(rough, mix(k == 14 ? 0.48 : 0.40, 0.80, drinks), soaked);
	fine *= 1.0 - 0.75 * soaked * (1.0 - drinks);
	float full = drinks * soaked * smoothstep(0.80, 0.92, wet * (0.55 + 0.75 * texture(weaves, vec3(UV2 / 0.31, EARTHY)).b)) * smoothstep(0.3, 0.8, faces.y);
	// A coat is soaked and not lacquered: only a hat, which is moulded, is glossy when it is full.
	rough = mix(rough, k == 7 ? 0.34 : 0.62, full);
	// In shade wet cloth is one dark mass, and it is the water that stands along seams, ridges and edges and mirrors the sky that draws the shapes; on what lies outermost more than on the coat.
	float ridge = soaked * drinks * smoothstep(0.30, 0.62, made.g) * (k == 0 ? 0.35 : 1.0);
	rough = mix(rough, 0.36, ridge);
	float sheds = soaked * clamp(1.0 - 1.6 * drinks, 0.0, 1.0);
	// Out here: what is fetched, or asked of the points beside this one, must be so for all of them.
	vec4 small = texture(weaves, vec3(UV2 / 0.030, DROPS_SMALL));
	float seen = length(vec2(dFdx(UV2.x), dFdy(UV2.x)));
	if (sheds > 0.01) {
		float stands = sheds * smoothstep(0.05, 0.55, faces.y) * smoothstep(0.25, 0.8, wet);
		fine += (small.rg - 0.5) * 2.0 * 0.42 * stands;
		rough = mix(rough, 0.18, small.b * stands * 0.8);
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
		colour = loose > 0.5 ? whole[1] * (0.85 + 0.4 * foil.b) * mix(1.0, 0.8, wet) : whole[1] * 0.25;
		fine = (foil.rg - 0.5) * 2.0;
		rough = loose > 0.5 ? mix(0.94, 0.38, mirrors) : 0.9;
		metal = loose > 0.5 ? 0.5 * mirrors : 0.0;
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
	EMISSION = vec3(0.50, 0.66, 0.56) * shines * 0.45 + vec3(1.0, 0.90, 0.74) * lamps * 9.0;
	SPECULAR = mix(mix(0.26 + 0.14 * hide, 0.5, soaked * (1.0 - drinks)), 0.5, max(max(max(full, ridge), mirror), float(k == 8 || k == 9)));
	RIM = NAP[k] * (1.0 - 0.7 * soaked) * (1.0 - earth);
	RIM_TINT = 0.75;
}

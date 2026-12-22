shader_type spatial;
// The light model of surface.gdshader.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// Every surface of the detailed carbine (client/WornSurfaces.cs gives the values): a clean material, and over it what
// use has done. Each cause of wear has an amount, 0 to 1, of its own, and does nothing at 0. Lengths are in millimetres
// from fragment() on, and all noise is fixed to the thing's own coordinates.

// How much each cause has done to this copy, in WearCause's order, and the copy's seed. One of the eight is free.
instance uniform vec4 wear_one = vec4(0.0); // edges, hands, moving parts, handling
instance uniform vec4 wear_two = vec4(0.0); // dirt, powder gas, -, seed

// The clean material.
uniform vec4 colour : source_color = vec4(0.5, 0.5, 0.5, 1.0);
uniform float metallic : hint_range(0.0, 1.0) = 0.0;
uniform float roughness : hint_range(0.0, 1.0) = 0.8;
// What is seen where it is rubbed through, or only rubbed if it is the same all through.
uniform vec4 under_colour : source_color = vec4(0.5, 0.5, 0.5, 1.0);
uniform float under_metallic : hint_range(0.0, 1.0) = 0.0;
uniform float under_roughness : hint_range(0.0, 1.0) = 0.8;
// 1 is a coat, which breaks with a crisp border and a thin rim of primer; 0 is one material, which only turns.
uniform float coat : hint_range(0.0, 1.0) = 0.0;
// How rough it is where hands have polished it.
uniform float polished_roughness : hint_range(0.0, 1.0) = 0.4;
// How much darker it is, when hard used, where nothing rubs it.
uniform float tarnish : hint_range(0.0, 1.0) = 0.0;
// How fast edges, hands, moving parts and handling wear it.
uniform vec4 wears = vec4(1.0);

// The form: how deep in a crevice each place is, and where each cause is at work.
// 0.5 is a flat side, less sticks out, more is down in something.
uniform sampler3D crevices : filter_linear, repeat_disable;
uniform vec3 crevice_origin;
uniform vec3 crevice_size = vec3(1.0);
uniform sampler3D worn_places : filter_linear, repeat_disable; // edges, hands, moving parts, powder gas
uniform vec3 slides_along = vec3(1.0, 0.0, 0.0);

// WearNoise: four numbers of chance in each cell, the same on every graphics card.
uniform sampler3D chance : filter_linear, repeat_enable;

const float CHANCE_CELLS = 32.0;
// Each size of noise is turned its own way, so that no row and no grid shows on a flat side.
const mat3 TURNED_A = mat3(vec3(0.36, 0.48, -0.8), vec3(-0.8, 0.6, 0.0), vec3(0.48, 0.64, 0.6));
const mat3 TURNED_B = mat3(vec3(0.6, 0.0, 0.8), vec3(0.64, 0.6, -0.48), vec3(-0.48, 0.8, 0.36));

const vec3 PRIMER = vec3(0.035, 0.032, 0.03);
const vec3 DUST = vec3(0.1, 0.083, 0.062);
const vec3 GRIME = vec3(0.02, 0.0155, 0.0105);
const vec3 SOOT = vec3(0.007, 0.0065, 0.006);

varying vec3 place;
varying vec3 facing;
varying vec4 edges_one_and_two;
varying vec4 edges_three_and_four;
varying flat vec4 half_lengths;
varying flat vec4 faces_beyond;

void vertex() {
	place = VERTEX;
	facing = NORMAL;
	edges_one_and_two = CUSTOM0;
	edges_three_and_four = CUSTOM1;
	half_lengths = CUSTOM2;
	faces_beyond = CUSTOM3;
}

// The normal in EdgedMesh's whole number. It is split in whole numbers: a graphics card may divide by multiplying with a
// rounded inverse, and floor() then lands one too high where the first step is the last.
vec3 face_beyond(float number) {
	int n = int(abs(number)) - 1;
	float second = float(n / 4095);
	vec2 p = vec2(float(n % 4095), second) / 4094.0 * 2.0 - 1.0;
	vec3 v = vec3(p, 1.0 - abs(p.x) - abs(p.y));
	float under = max(-v.z, 0.0);
	v.x += v.x >= 0.0 ? -under : under;
	v.y += v.y >= 0.0 ? -under : under;
	return normalize(v);
}

// From 0 at one value to 1 at the other. A graphics card does it in one step, and smoothstep() in five.
float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

// Four smooth noises, 0 to 1, for a place counted in lumps.
vec4 noise(vec3 p) {
	vec3 cell = floor(p);
	vec3 t = p - cell;
	return textureLod(chance, (cell + t * t * (3.0 - 2.0 * t) + 0.5) / CHANCE_CELLS, 0.0);
}

// The same of small lumps, less smooth, which are gone to their middle before one is as small as a pixel, so that
// nothing crawls.
vec4 fading_noise(vec3 at, float width, float pixel) {
	float gone = ramp(0.4, 0.95, pixel / width);
	return gone < 1.0 ? mix(textureLod(chance, at / (width * CHANCE_CELLS), 0.0), vec4(0.5), gone) : vec4(0.5);
}

// At most one scratch in each cell of a side, along the cell and wholly in it. How much of the pixel it covers, and how
// deep it is, 0 to 1. The cells are far bigger than the scratches are wide, so that they do not show.
vec2 scratch(vec2 at, vec2 cell, float slope, float width, float likely, float pixel, int kind) {
	vec2 c = floor(at / cell);
	vec2 p = at - (c + 0.5) * cell;
	ivec3 number = ivec3(ivec2(c), kind);
	vec4 a = texelFetch(chance, number & ivec3(31), 0);
	if (a.x > likely) {
		return vec2(0.0);
	}
	vec4 b = texelFetch(chance, (number + ivec3(11, 17, 5)) & ivec3(31), 0);
	float reach = cell.x * mix(0.12, 0.3, a.y * a.y);
	float middle = (b.x - 0.5) * (cell.x - 2.0 * reach);
	float lean = (a.z - 0.5) * 2.0 * min(slope, 0.4 * cell.y / reach);
	float room = 0.5 * cell.y - abs(lean) * reach - 1.0;
	float x = p.x - middle;
	float t = x / reach;
	float bow = (b.z - 0.5) * 0.12 * reach * (1.0 - t * t) * step(0.7, a.y);
	float off = abs(p.y - (b.y - 0.5) * 2.0 * room - lean * x - bow * 0.3);
	float half_width = width * mix(0.4, 1.0, b.z) * sqrt(max(1.0 - t * t, 0.0));
	float blur = max(0.6 * pixel, 0.02);
	float covered = (1.0 - smoothstep(half_width, half_width + blur, off)) * min(1.0, 2.0 * half_width / blur);
	return vec2(covered * step(abs(t), 1.0), b.z);
}

void fragment() {
	vec3 at = place * 1000.0;
	vec3 out_of = normalize(facing);
	float pixel = max(length(dFdx(at)), length(dFdy(at)));

	// --- The form: edges, corners and places. ---

	// The nearest outward and the nearest inward edge; and near an outward one the light's angle turns towards the face
	// beyond it, half way at the edge itself, as if it were rounded. The band is at least a pixel, and then turns less.
	float edge = 10.0;
	float corner = 10.0;
	float band = clamp(pixel, 0.8, 2.8);
	vec3 rounded = vec3(0.0);
	for (int i = 0; i < 4; i++) {
		float beyond = faces_beyond[i];
		if (beyond != 0.0) {
			vec2 e = i < 2 ? (i == 0 ? edges_one_and_two.xy : edges_one_and_two.zw)
					: (i == 2 ? edges_three_and_four.xy : edges_three_and_four.zw);
			float d = 1000.0 * length(vec2(max(e.x, 0.0), max(abs(e.y) - half_lengths[i], 0.0)));
			if (beyond > 0.0) {
				edge = min(edge, d);
				if (d < band) {
					float turn = 0.5 * (1.0 - d / band);
					rounded += face_beyond(beyond) * turn / (1.0 - turn);
				}
			} else {
				corner = min(corner, d);
			}
		}
	}
	// An edge that another part lies level with sticks out of nothing: it is no edge to the eye, nor to what rubs.
	vec3 in_grid = (place - crevice_origin) / crevice_size;
	float filled = texture(crevices, in_grid).r;
	float proud = clamp((0.5 - filled) * 4.0, 0.0, 1.6);
	rounded *= 0.8 / band * smoothstep(0.1, 0.35, proud);
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * MODEL_MATRIX * vec4(rounded, 0.0)).xyz);

	vec3 tone = colour.rgb;
	float metal = metallic;
	float rough = roughness;
	float worn = wear_one.x + wear_one.y + wear_one.z + wear_one.w + wear_two.x + wear_two.y;
	if (worn > 0.0) {
		float sheltered = ramp(0.54, 0.66, filled);

		vec4 near = texture(worn_places, in_grid); // edges, hands, moving parts, powder gas

		float seed = wear_two.w;
		vec3 moved = at + floor(fract(seed * vec3(0.6180, 0.7549, 0.5698)) * 61.0) * vec3(11.0, 13.0, 17.0);
		vec4 broad = noise(TURNED_A * moved / 11.0);
		vec4 mid = fading_noise(TURNED_B * moved, 2.6, pixel);
		vec4 fine = fading_noise(TURNED_A * moved, 0.6, pixel);
		vec4 vast = noise(TURNED_B * moved / 42.0);
		float crisp = max(0.05, 0.6 * pixel);

		// --- Hands: darker and above all glossier, and through the coat where they always are. ---
		float held = wear_one.y * wears.y * ramp(0.0, 0.6, near.y) * (1.0 - sheltered);
		held *= ramp(0.1, 0.55, 0.55 * broad.y + 0.3 * mid.y + 0.15 * fine.y + 0.35 * wear_one.y - 0.1);
		// --- Handling: scuffed sides, and scratches the way it is carried. ---
		float carried = wear_one.w * wears.w * (1.0 - sheltered);
		float slid_by = dot(moved, slides_along);
		vec4 wiped = noise(TURNED_B * (moved - slides_along * slid_by * 0.86) / 3.4);
		float scuffed = carried * ramp(0.45, 0.8, 0.45 * wiped.x + 0.35 * broad.w + 0.2 * fine.w) * (0.45 + 0.55 * min(proud * 1.6, 1.0));
		tone *= 1.0 - tarnish * max(max(wear_one.x, wear_one.w), wear_one.y) * (0.65 + 0.7 * (broad.z - 0.5) + 0.3 * (mid.z - 0.5));
		// Some of it has faded and some has taken up grease, in stretches as long as a hand.
		tone *= 1.0 + carried * (0.9 * (vast.x - 0.5) + 0.3 * (wiped.y - 0.5));
		tone = mix(tone, tone * 0.62, held);
		tone = mix(tone, tone * 1.5 + 0.01, scuffed * 0.7);
		rough = mix(rough, polished_roughness, held);
		rough = clamp(rough + carried * ((broad.x - 0.5) * 0.25 + (fine.w - 0.5) * 0.12) - scuffed * 0.1, 0.05, 1.0);

		// --- Rubbed edges: how many millimetres in from the edge it has gone, in broken patches. Without a cause every one
		// of these is under nought, whatever the noise. ---
		float rubbed = wear_one.x * wears.x;
		float knocked = 0.6 + 1.2 * near.x;
		float patch_ = 0.55 * broad.x + 0.45 * mid.x;
		float wide = rubbed * proud * ramp(0.1, 0.35, proud) * knocked * 3.6 * ramp(0.58 - 0.3 * rubbed, 0.7 - 0.12 * rubbed, patch_ + 0.1 * near.x) * (0.4 + 1.2 * mid.z);
		float through = wide - edge * (0.5 + fine.x) - 0.5 + 0.3 * ramp(0.0, 0.3, wide);
		// A rounded corner has no sharp edge, but sticks out all the same. A coat flakes there; the rest only pales softly.
		through = max(through, (rubbed * min(proud, 1.0) * knocked * 0.8 + 0.8 * patch_ + 0.3 * mix(0.5, fine.x, 0.3 + 0.7 * coat) - 1.17 + 0.22 * min(3.0 * rubbed * proud, 1.0)) * mix(1.6, 5.0, coat) - 0.35 * (1.0 - coat));
		// Chips: small, a little further in from an edge that is knocked.
		float chipped = rubbed * min(proud, 1.0) * knocked * (1.0 - ramp(0.6, 2.9, edge));
		through = max(through, (0.6 * mid.y + 0.4 * fine.y - 1.2 + 0.08 * coat + 0.12 * min(3.0 * chipped, 1.0) + 0.36 * min(chipped, 1.0)) * 2.5);
		// Hands take a coat too, last of all and first where something sticks out.
		through = max(through, (coat * held * (0.75 + 0.3 * proud) - 1.25 + 0.5 * mid.x + 0.3 * fine.z) * 2.0);

		// --- Moving parts: tracks along the way they slide. ---
		float swept = 0.0;
		if (near.z > 0.0) {
			vec3 squeezed = moved - slides_along * slid_by * (1.0 - 1.0 / 28.0);
			vec4 track = fading_noise(TURNED_A * squeezed, 0.7, pixel);
			float slid = wear_one.z * wears.z * ramp(0.0, 0.5, near.z);
			float bright = (slid * 0.98 - 0.5 * track.x - 0.2 * fine.y - 0.38 * broad.z - 0.05) * 1.6;
			swept = ramp(-0.25, 0.35, bright);
			through = max(through, bright);
		}

		// --- The scratches. ---
		float deep = 0.0;
		if (carried > 0.0) {
			bool side = abs(out_of.z) > abs(out_of.y);
			vec2 flat_at = (side ? at.xy : at.xz) + fract(seed * vec2(0.7549, 0.5698)) * vec2(700.0, 300.0);
			int kind = int(seed) * 7 + (side ? (out_of.z > 0.0 ? 0 : 1) : (out_of.y > 0.0 ? 2 : 3));
			vec2 along = vec2(0.990 * flat_at.x + 0.141 * flat_at.y, -0.141 * flat_at.x + 0.990 * flat_at.y);
			vec2 across = vec2(0.94 * flat_at.x - 0.342 * flat_at.y, 0.342 * flat_at.x + 0.94 * flat_at.y);
			vec2 one = scratch(along, vec2(120.0, 24.0), 0.12, 0.16, 0.55 * carried, pixel, kind);
			// The hairlines cannot be seen from afar.
			vec2 two = pixel < 0.35 ? scratch(across, vec2(34.0, 9.0), 0.3, 0.07, 0.5 * carried, pixel, kind + 13) : vec2(0.0);
			float cut = max(one.x, two.x * 0.7) * ramp(0.25, 0.4, mid.w + 0.2);
			cut *= (1.0 - sheltered) * step(abs(out_of.x), 0.8);
			deep = one.x > two.x ? cut * ramp(0.35, 0.6, one.y) : 0.0;
			tone = mix(tone, tone * 1.7 + 0.012, cut * 0.75);
			rough = mix(rough, rough * 0.8, cut);
		}

		// --- What is under. ---
		float bare = max(ramp(-crisp, crisp, through), deep);
		float soft = ramp(-0.6, 0.6, through) * 0.85;
		float bared = mix(max(soft, deep), bare, coat);
		vec3 under = under_colour.rgb * (0.8 + 0.4 * mid.w) * (1.0 - 0.25 * coat * broad.w);
		tone = mix(tone, PRIMER, coat * 0.8 * ramp(-crisp, crisp, through + 0.3 * mid.z * fine.w) * (1.0 - bare));
		tone = mix(tone, under, bared);
		metal = mix(metal, under_metallic, bared);
		rough = mix(rough, clamp(under_roughness + 0.3 * (fine.z - 0.5) + 0.2 * (mid.x - 0.5), 0.05, 1.0), bared);

		// --- Dirt: in crevices and inward corners, and a little dust on what faces up; not where something rubs. ---
		float gathered = ramp(0.55, 0.7, filled + 0.08 * (broad.z - 0.5) + 0.1 * (mid.z - 0.5) + 0.05 * (fine.z - 0.5));
		// A flat side that leans may have up to 0.53.
		gathered *= ramp(0.535, 0.58, filled);
		gathered = max(gathered, sheltered * (1.0 - ramp(0.3, 2.4, corner)));
		float lying = ramp(0.6, 0.95, out_of.y) * ramp(0.3, 0.5, filled) * ramp(0.35, 0.75, 0.5 * broad.y + 0.3 * mid.w + 0.2 * fine.w) * 0.35;
		float wiped_off = max(bare, max(held, min(3.0 * wear_one.y, 1.0) * ramp(0.0, 0.3, near.y)));
		float dirt = wear_two.x * max(gathered * 0.92, lying) * (1.0 - 0.85 * wiped_off);
		// Metal that is part covered must darken first: its colour is far too light for something that is no metal.
		tone *= 1.0 - 0.6 * metal * dirt * (1.0 - dirt);
		tone = mix(tone, mix(DUST, GRIME, ramp(0.1, 0.8, gathered) * 0.85), dirt);
		metal *= 1.0 - dirt;
		rough = mix(rough, 0.95, dirt);

		// --- Powder gas: soft, and darkest where it comes out. What slides keeps its tracks clear. ---
		float soot = near.w * near.w * 1.6 + near.w * 0.45;
		soot = clamp(wear_two.y * soot * (0.7 + 0.8 * (broad.y - 0.5) + 0.4 * (mid.x - 0.5)) * 1.3, 0.0, 0.94) * (1.0 - 0.25 * bared * (1.0 - near.w));
		soot = min(soot * (0.75 + 0.6 * filled), 0.94) * (1.0 - 0.75 * swept);
		tone = mix(SOOT, tone, pow(1.0 - soot, 2.6));
		metal *= 1.0 - soot;
		rough = mix(rough, 0.92, soot);
	}

	ALBEDO = tone;
	METALLIC = metal;
	ROUGHNESS = rough;
}

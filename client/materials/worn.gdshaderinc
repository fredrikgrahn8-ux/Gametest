// Every surface of the detailed carbine (client/WornSurfaces.cs gives the values): a clean material, and over it what
// use has done. One of three words says what sort it is: COAT, a paint over steel; WOOD; or PLAIN, steel, plastic and all
// else. Each is a shader of its own, for a graphics card pays for all that a shader can do, also where it does not do it.
// Each cause of wear has an amount, 0 to 1, of its own, and does nothing at 0. Lengths are in millimetres from fragment()
// on, and all noise is fixed to the thing's own coordinates.
// A second word, THING, is for what stands on the ground: a crate, a silo. What only that has is in worn_thing.gdshaderinc and
// between #ifdef THING and #endif here; without the word this text is what it was before there was any.

// How much each cause has done to this copy, in WearCause's order, and the copy's seed. A further cause takes a third set of
// four, and its own section in fragment(); a copy may have sixteen numbers.
instance uniform vec4 wear_one = vec4(0.0); // edges, hands, moving parts, handling
instance uniform vec4 wear_two = vec4(0.0); // dirt, powder gas, blows, seed

// The clean material.
uniform vec4 colour : source_color = vec4(0.5, 0.5, 0.5, 1.0);
uniform float metallic : hint_range(0.0, 1.0) = 0.0;
uniform float roughness : hint_range(0.0, 1.0) = 0.8;
// What is seen where it is rubbed through, or only rubbed if it is the same all through.
uniform vec4 under_colour : source_color = vec4(0.5, 0.5, 0.5, 1.0);
uniform float under_metallic : hint_range(0.0, 1.0) = 0.0;
uniform float under_roughness : hint_range(0.0, 1.0) = 0.8;
// A coat breaks with a crisp border and a thin rim of primer; what is one material all through only turns.
#ifdef COAT
const float coat = 1.0;
uniform vec4 primer : source_color = vec4(0.16, 0.157, 0.153, 1.0); // seen as a thin rim where the coat is broken
#else
const float coat = 0.0;
const vec4 primer = vec4(0.0);
#endif
// Moulded or sprayed grain: how much it turns the light, sharp close up and only roughness from afar. The grip has a
// coarser one too, where the hand is.
uniform float grain : hint_range(0.0, 1.0) = 0.0;
#ifdef PLAIN
uniform float stipple : hint_range(0.0, 1.0) = 0.0;
#else
const float stipple = 0.0;
#endif
#ifdef WOOD
// Colour is what grows in spring, this the dark line that ends each year, and the grain runs
// along grown_along. The tree's middle goes through pith, in millimetres, so that a cut end shows rings and a side their lines.
uniform vec4 ring_colour : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform vec3 grown_along = vec3(1.0, 0.0, 0.0);
uniform vec3 pith = vec3(0.0);
#endif
// 1 where the two halves of a mould have left a low line along the middle.
#ifdef PLAIN
uniform float parting : hint_range(0.0, 1.0) = 0.0;
#else
const float parting = 0.0;
#endif
uniform float shine : hint_range(0.0, 1.0) = 0.5;
// How well dust clings to it, on every side.
uniform float clings : hint_range(0.0, 1.0) = 0.0;
// How rough it is where hands have polished it.
uniform float polished_roughness : hint_range(0.0, 1.0) = 0.4;
// How much darker it is, when hard used, where nothing rubs it.
uniform float tarnish : hint_range(0.0, 1.0) = 0.0;
// How fast edges, hands, moving parts and handling wear it.
uniform vec4 wears = vec4(1.0);

// The form: how deep in a crevice each place is, and where each cause is at work.
// How filled the surroundings are, 0.5 on a flat side, less where it sticks out and more down in something; what is
// carried against the body; where dirt gathers.
uniform sampler3D surroundings : filter_linear, repeat_disable;
uniform vec3 crevice_origin;
uniform vec3 crevice_size = vec3(1.0);
uniform sampler3D worn_places : filter_linear, repeat_disable; // edges, hands, moving parts, powder gas
// Of a thing the first has a fourth: how open each place is to the sky; and the fourth of the second is not gas but a torch.
uniform vec3 slides_along = vec3(1.0, 0.0, 0.0);
uniform vec4 lever = vec4(0.0); // the middle that a lever turns about, and how far out its end is; 0 is none

// WearNoise: four numbers of chance in each cell, the same on every graphics card.
uniform sampler3D chance : filter_linear, repeat_enable;

const float CHANCE_CELLS = 32.0;
// Each size of noise is turned its own way, so that no row and no grid shows on a flat side.
const mat3 TURNED_A = mat3(vec3(0.36, 0.48, -0.8), vec3(-0.8, 0.6, 0.0), vec3(0.48, 0.64, 0.6));
const mat3 TURNED_B = mat3(vec3(0.6, 0.0, 0.8), vec3(0.64, 0.6, -0.48), vec3(-0.48, 0.8, 0.36));

const vec3 DUST = vec3(0.17, 0.148, 0.115);
const vec3 GRIME = vec3(0.024, 0.0195, 0.014);
const vec3 SOOT = vec3(0.0065);

// How much darker the material is where it has been struck, and how well dust lies on it.
#ifdef WOOD
const float CRUSHED = 0.18;
const float DUSTY = 0.4;
#else
const float CRUSHED = 0.1;
const float DUSTY = 1.0;
#endif

varying vec3 place;
varying vec3 facing;
varying vec4 edges_one_and_two;
varying vec4 edges_three_and_four;
varying flat vec4 half_lengths;
varying flat vec4 faces_beyond;

#ifdef THING
#include "worn_thing.gdshaderinc"
#endif

void vertex() {
#ifdef THING
	borders = vec4(UV, UV2) * 1000.0;
	lot = COLOR.r;
	is_sheet = COLOR.g;
#endif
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

#ifdef THING
// A smooth noise that is gone before its lumps are as small as a pixel.
vec4 calm_noise(vec3 at, float width, float pixel) {
	float gone = ramp(0.35, 0.9, pixel / width);
	return gone < 1.0 ? mix(noise(at / width), vec4(0.5), gone) : vec4(0.5);
}

// A bead of weld along a line: how much of the pixel it covers, and how its side leans, -1 to 1 across it.
vec2 bead(float off, float pixel) {
	const float half_width = 5.5;
	float covered = (1.0 - smoothstep(half_width, half_width + max(pixel, 0.8), abs(off))) * min(1.0, 2.0 * half_width / pixel);
	return vec2(covered, clamp(off / half_width, -1.0, 1.0));
}
#endif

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

// What has struck it: at most one dent or gouge in each cell of space, and wholly in it. Something longer than it is broad
// has been pressed into the surface where the two meet, so that it fits any form. How much the normal turns, towards the
// middle of the dent, and how far in under its rim the place is, 0 to 1.
vec4 blow(vec3 p, vec3 out_of, float likely) {
	const float cell = 18.0;
	vec3 c = floor(p / cell);
	ivec3 number = ivec3(c);
	vec4 a = texelFetch(chance, number & ivec3(31), 0);
	float hard = clamp((likely - a.x) * 5.0, 0.0, 1.0);
	if (hard <= 0.0) {
		return vec4(0.0);
	}
	vec4 b = texelFetch(chance, (number + ivec3(7, 19, 13)) & ivec3(31), 0);
	vec3 in_cell = p - (c + 0.5) * cell;
	vec3 off = in_cell - (b.xyz - 0.5) * 0.3 * cell;
	// It goes twice as deep as it is broad, so that most of them are met by a surface.
	off -= out_of * dot(off, out_of) * 0.5;
	// From a blunt dent to a narrow gouge: the longer, the narrower.
	vec3 way = normalize(vec3(b.w, a.y, a.z) - 0.498);
	float drawn = mix(0.25, 0.78, a.w);
	off -= way * dot(off, way) * drawn;
	float size = (1.0 - drawn) * mix(4.2, 6.2, a.y);
	float in_it = 1.0 - length(off) / size;
	if (in_it <= 0.0) {
		return vec4(0.0);
	}
	// Nothing goes on into the next cell, where another begins.
	vec3 far = abs(in_cell);
	in_it *= clamp((0.5 * cell - max(far.x, max(far.y, far.z))) / 2.0, 0.0, 1.0);
	vec3 turned = -(off - out_of * dot(off, out_of)) / size;
	// Some are hardly seen.
	return hard * mix(0.45, 1.0, b.y) * vec4(turned * min(1.0, 3.0 * in_it), in_it);
}

void fragment() {
	vec3 at = place * 1000.0;
	vec3 out_of = normalize(facing);
	float pixel = max(length(dFdx(at)), length(dFdy(at)));

	// --- The form: edges, corners and places. ---

	// The nearest outward and the nearest inward edge; and near an outward one the light's angle turns towards the face
	// beyond it, half way at the edge itself, as if it were rounded. The band is at least a pixel, and then turns less.
#ifdef THING
	float edge = 60.0;
#else
	float edge = 10.0;
#endif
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
	vec3 around = texture(surroundings, in_grid).rgb; // filled, carried against the body, where dirt gathers
	float filled = around.r;
	float proud = clamp((0.5 - filled) * 4.0, 0.0, 1.6);
	rounded *= 0.8 / band * ramp(0.1, 0.35, proud);

	// --- The new material: its grain, which is gone before it is as fine as a pixel, and is roughness from there on. ---
	float seed = wear_two.w;
	vec3 moved = at + floor(fract(seed * vec3(0.6180, 0.7549, 0.5698)) * 61.0) * vec3(11.0, 13.0, 17.0);
	float worn = wear_one.x + wear_one.y + wear_one.z + wear_one.w + wear_two.x + wear_two.y + wear_two.z;
	vec4 near = worn + stipple > 0.0 ? texture(worn_places, in_grid) : vec4(0.0); // edges, hands, moving parts, powder gas
	float grain_gone = ramp(0.22, 0.6, pixel / 0.6);
	vec4 fine = fading_noise(TURNED_A * moved, 0.6, pixel);
	vec3 bumps = (fine.xyz - 0.5) * grain * (1.0 - grain_gone);
	if (stipple > 0.0 && pixel < 0.6) {
		vec4 coarse = noise(TURNED_B * moved / 1.2);
		bumps += (coarse.xyz - 0.5) * stipple * ramp(0.02, 0.2, near.y) * (1.0 - ramp(0.25, 0.6, pixel));
	}
	if (parting > 0.0 && abs(at.z) < 0.6) {
		bumps.z += sign(at.z) * parting * (1.0 - ramp(0.15, 0.6, abs(at.z))) * (1.0 - ramp(0.2, 0.5, pixel)) * (1.0 - ramp(0.2, 0.6, abs(out_of.z)));
	}

	vec3 tone = colour.rgb;
	float metal = metallic;
	float rough = roughness + 0.12 * grain * grain_gone;
#ifdef THING
	// --- The plates: each from a batch of its own, none quite even, and the big ones welded of two. ---
	float stands = 1.0 - ramp(0.55, 0.85, abs(out_of.y));
	vec3 level = abs(out_of.y) < 0.95 ? normalize(vec3(out_of.z, 0.0, -out_of.x)) : vec3(1.0, 0.0, 0.0);
	vec3 nearly_out = out_of * 1.4 * (crevice_size.y / float(textureSize(surroundings, 0).y)) / crevice_size;
	float sky = texture(surroundings, in_grid + nearly_out).a / (0.7 + 0.3 * max(out_of.y, 0.0));
	float own = fract(lot + 0.618 * seed);
	float age = wear_two.x;
	vec4 cloud = noise(TURNED_B * moved / 310.0);
	vec4 blot = calm_noise(TURNED_A * moved, 120.0, pixel);
	float varied = uneven * (0.45 + 0.55 * age);
	tone *= 1.0 + varied * (0.36 * (own - 0.5) + 0.55 * (cloud.x - 0.5) + 0.25 * (blot.x - 0.5));
	rough = clamp(rough + varied * (0.3 * (cloud.y - 0.5) + 0.2 * (own - 0.5)), 0.05, 1.0);
	float narrowest = min(borders.x + borders.y, borders.z + borders.w);
	float from_border = min(min(borders.x, borders.y), min(borders.z, borders.w));
	float seam_dirt = 0.0;
	if (welded * is_sheet > 0.5 && stands > 0.5 && narrowest > 600.0) {
		// Upright on a plate that is broader than high, else level.
		bool upright = borders.z + borders.w > 1.6 * (borders.x + borders.y);
		float across = upright ? borders.z - mix(0.42, 0.58, lot) * (borders.z + borders.w) : borders.y - mix(0.4, 0.6, lot) * (borders.x + borders.y);
		if (abs(across) < 80.0) {
			float along = upright ? borders.y : borders.z;
			// No welder draws a ruler's line.
			across += 1.6 * (noise(vec3(along / 60.0, lot * 31.0, 3.0)).x - 0.5);
			vec2 w = bead(across, pixel);
			vec3 way = upright ? level : vec3(0.0, 1.0, 0.0);
			vec3 on = upright ? vec3(0.0, 1.0, 0.0) : level;
			float seen = 1.0 - ramp(1.5, 4.0, pixel);
			bumps += w.x * seen * (0.55 * w.y * way * step(0.2, abs(w.y)) + 0.07 * sin(along * 1.3 + 2.2 * w.y * w.y + 5.0 * blot.z + 3.0 * cloud.w) * (1.0 - ramp(0.5, 1.2, pixel)) * on);
			// The heat has been in the plate beside it.
			tone *= 1.0 - 0.1 * (1.0 - ramp(8.0, 70.0, abs(across))) - 0.05 * w.x;
			seam_dirt = 0.7 * (1.0 - ramp(5.0, 13.0, abs(across)));
		}
	}
#ifdef PLAIN
	if (burnt > 0.0) {
		// The torch has left a rough dark lip that was melted and froze: through the plate it has drawn fine lines as it went, and slag has run over its border.
		// Both sorts of plate look along x, or nearly, so that the cut's own way is up or along z.
		bool up_along = abs(out_of.x) > 0.6 ? min(borders.x, borders.y) > min(borders.z, borders.w) : abs(out_of.y) < abs(out_of.z);
		float along_cut = up_along ? at.y : at.z;
		float across_cut = abs(out_of.x) > 0.6 ? (up_along ? at.z : at.y) : at.x;
		float through_it = 1.0 - ramp(0.35, 0.65, abs(out_of.x));
		// The lines go through the plate, wherever that is, and lag a little behind the flame.
		vec4 groove = calm_noise(vec3(along_cut + 0.22 * across_cut, across_cut * 0.05 + 3.0 * cloud.y, 7.0), 2.9, pixel);
		vec4 slag = calm_noise(TURNED_A * at, 17.0, pixel);
		vec4 ripple = calm_noise(TURNED_B * at, 6.0, pixel);
		float drop = ramp(0.56, 0.72, slag.x);
		float seen = 1.0 - ramp(0.8, 2.4, pixel);
		vec3 lip_tone = mix(vec3(0.02, 0.021, 0.024), vec3(0.05, 0.052, 0.058), 0.4 * through_it * ramp(0.3, 0.8, groove.x) + 0.45 * drop + 0.3 * ripple.x) * (0.75 + 0.5 * cloud.x);
		// Behind, the plate is as it came from the mill: bare, dark and quite even. It was never painted there, for nobody was to see it.
		float mill = is_sheet * ramp(0.6, 0.8, abs(out_of.x));
		tone = mix(lip_tone, mix(vec3(0.044, 0.05, 0.053), vec3(0.092, 0.097, 0.094), ramp(0.3, 0.7, 0.5 * blot.y + 0.3 * slag.z + 0.2 * ripple.y)) * (0.6 + 0.8 * cloud.y), mill);
		metal = mix(0.45, 0.2, mill);
		rough = mix(0.5 + 0.2 * slag.y - 0.16 * drop, 0.62 + 0.14 * (blot.x - 0.5), mill);
		// The lip is melted round, and no edge of it is left sharp.
		rounded *= 1.8;
		vec3 grooves = (groove.y - 0.5) * (up_along ? vec3(0.0, 1.0, 0.0) : vec3(0.0, 0.0, 1.0)) * 0.8 * through_it * (1.0 - 0.7 * drop);
		bumps += seen * (1.0 - mill) * (grooves + (slag.xyz - 0.5) * 0.8 * drop + (ripple.xyz - 0.5) * 0.45);
	}
#endif
#endif
#ifdef WOOD
	float pores;
	{
		// Each copy is from a tree of its own. No tree is quite straight nor quite round.
		vec3 tree = at - pith - 26.0 * (fract(seed * vec3(0.7549, 0.5698, 0.6180)) - 0.5);
		float far_along = dot(tree, grown_along);
		vec3 drawn_out = moved - grown_along * dot(moved, grown_along) * 0.86;
		vec4 bent = noise(TURNED_B * drawn_out / 19.0);
		vec4 wavy = noise(TURNED_A * drawn_out / 5.5);
		// Fibres: long thin streaks along the grain, and dots at a cut end.
		vec3 fibre = drawn_out - grown_along * dot(drawn_out, grown_along) * 0.72 + 3.0 * bent.zxy;
		vec4 streak = fading_noise(TURNED_A * fibre, 1.3, pixel);
		vec4 thread = fading_noise(TURNED_B * fibre, 0.32, pixel);
		vec4 longer = fading_noise(TURNED_A * (fibre - grown_along * dot(fibre, grown_along) * 0.6), 0.24, pixel);
		vec3 across = tree - grown_along * far_along + 7.0 * (bent.xyz - 0.5);
		float years = (length(across) + 1.6 * (bent.w - 0.5) + 2.2 * (wavy.x - 0.5) + 0.7 * (streak.w - 0.5)) / 3.1;
		float year = floor(years);
		float grown = years - year;
		// Slowly darker through the summer, and then at once pale again; some years more than others.
		vec4 that_year = texelFetch(chance, ivec3(int(year) & 31, 3, 21), 0);
		float line_gone = ramp(0.25, 0.7, pixel / 3.1);
		float line = ramp(0.3, 0.94, grown);
		line = mix(line * line * (1.0 - ramp(0.95, 1.0, grown)), 0.2, line_gone) * (0.45 + 0.75 * that_year.x);
		pores = max(ramp(0.6, 0.78, thread.x), 0.8 * ramp(0.58, 0.76, longer.x)) * (1.0 - 0.5 * grown);
		// Where a side lies along the rings they are broad there, and fainter: else the form's flat pieces show in them.
		line *= 1.0 - 0.3 * ramp(0.85, 1.0, abs(dot(normalize(across), out_of)));
		tone *= 0.8 + 0.2 * bent.x + 0.2 * wavy.y + 0.4 * (streak.x - 0.5) + 0.3 * (thread.y - 0.5) + 0.16 * (that_year.y - 0.5);
		tone = mix(tone, ring_colour.rgb, clamp(0.6 * line + 0.6 * pores, 0.0, 0.9));
		rough += 0.12 * pores - 0.08 * line + 0.1 * (streak.z - 0.5);
		bumps += (thread.yzw - 0.5) * 0.22 * (1.0 - ramp(0.1, 0.3, pixel)) - 0.05 * pores;
	}
#endif
	if (worn > 0.0) {
		float sheltered = ramp(0.54, 0.66, filled);
		float bare_metal = metallic * (1.0 - coat);
#ifdef THING
		vec4 broad = calm_noise(TURNED_A * moved, 11.0, pixel);
#else
		vec4 broad = noise(TURNED_A * moved / 11.0);
#endif
		vec4 mid = fading_noise(TURNED_B * moved, 2.6, pixel);
#ifdef THING
		vec4 vast = calm_noise(TURNED_B * moved, 42.0, pixel);
#else
		vec4 vast = noise(TURNED_B * moved / 42.0);
#endif
		float slid_by = dot(moved, slides_along);
#ifdef THING
		// What runs down is drawn out down the side, in lines as broad as a finger and as a hand.
		vec3 falling = moved * vec3(1.0, 0.045, 1.0);
		vec4 thread_down = vec4(0.5);
		vec4 band_down = vec4(0.5);
		if (rained * stands > 0.0) {
			thread_down = calm_noise(TURNED_B * falling, 15.0, pixel);
			band_down = calm_noise(TURNED_A * falling, 70.0, pixel);
		}
		vec4 wiped = thread_down;
#else
		vec4 wiped = noise(TURNED_B * (moved - slides_along * slid_by * 0.88) / 3.4);
#endif
		float crisp = max(0.05, 0.6 * pixel);

		// --- Handling: a film of grease, uneven, on all that is not sheltered, and polish where it is carried against the
		// body. It is seen in the gloss, hardly in the tone. ---
		float carried = wear_one.w * wears.w * (1.0 - sheltered);
#ifdef THING
		carried *= max(handled, ramp(0.08, 0.5, around.g));
		// The sun takes the colour out of what it reaches, and leaves it like chalk.
		float bleached = fades * age * ramp(0.35, 0.95, sky) * (0.45 + 0.55 * ramp(-0.1, 0.8, out_of.y)) * (0.7 + 0.6 * (cloud.z - 0.5));
		tone = mix(tone, vec3(dot(tone, vec3(0.3, 0.55, 0.15))) * 1.12 + 0.02, 0.5 * bleached);
		rough = min(rough + 0.12 * bleached, 1.0);
#endif
		float film = carried * ramp(0.3, 0.7, 0.5 * vast.x + 0.3 * wiped.x + 0.2 * broad.w);
		float leant = carried * around.g * ramp(0.25, 0.65, 0.4 * wiped.y + 0.35 * broad.w + 0.25 * vast.y);
		// --- Hands: darker, and above all glossier. Fingers polish small steel evenly, most where they press. ---
		float touched = wear_one.y * wears.y * (1.0 - sheltered);
#ifdef THING
		// Hands go where they like about a handle: no two marks are in one place.
		float grasped = ramp(0.0, 0.5, near.y) * ramp(0.35, 0.75, near.y + 0.9 * (vast.y - 0.5) + 0.5 * (broad.z - 0.5)) * (0.55 + 0.45 * coat);
#else
#ifdef COAT
		// On broad smooth paint the border of the hand's place would be seen: it runs out in patches.
		float grasped = ramp(0.05, 1.0, near.y * (0.5 + 0.7 * vast.y + 0.6 * broad.w));
#else
		float grasped = ramp(0.0, 0.5, near.y);
#endif
#endif
		float held = touched * grasped * ramp(0.05, 0.5, 0.6 * broad.y + 0.3 * mid.y + 0.4 * touched - 0.1);
		float pressed = touched * ramp(0.12, 0.75, near.y) * bare_metal;
		tone *= 1.0 - tarnish * max(max(wear_one.x, wear_one.w), wear_one.y) * (0.75 + 0.4 * (vast.z - 0.5));
		tone *= 1.0 - 0.16 * film - 0.12 * leant - 0.3 * held * (1.0 - bare_metal);
#ifdef WOOD
		// Oil and sweat darken it, all over the hand's place.
		tone *= 1.0 - 0.4 * touched * ramp(0.05, 0.6, near.y);
#endif
		rough = mix(rough, polished_roughness + 0.12, max(0.75 * film, leant));
		rough = mix(rough, polished_roughness, held);
		rough = clamp(rough + carried * 0.16 * (broad.x - 0.5), 0.05, 1.0);

		// --- Rubbed edges: how many millimetres in from the edge it has gone, in broken patches. Without a cause it is under
		// nought, whatever the noise. A coat also breaks along the ridge of a rounded corner, less wide. ---
		vec3 sizes = abs(out_of);
		float most = max(sizes.x, max(sizes.y, sizes.z));
		float ridge = (sizes.x + sizes.y + sizes.z - most - min(sizes.x, min(sizes.y, sizes.z))) / most;
#ifdef THING
		// Only an edge is an edge here: a plate that stands askew is no ridge.
		float from_edge = edge;
#else
		float from_edge = min(edge, 0.6 + 10.0 * (1.0 - coat) + 4.0 * (1.0 - ridge));
#endif
		float rubbed = 2.0 * wear_one.x * wears.x;
#ifdef THING
		// Out of reach nothing knocks it, and the weather alone takes a little.
		// What is carried is knocked where it is set down, and only here and there along the rest.
		float struck_here = mix(1.0, ramp(0.44, 0.6, 0.5 * blot.x + 0.3 * vast.w + 0.2 * broad.w + 0.1 * near.x), 0.9 * step(0.5, handled));
		float knocked = 0.2 * (1.0 - handled) + 1.5 * near.x * struck_here + 0.4 * around.g * struck_here + 0.22 * (1.0 - handled) * (1.0 - ramp(700.0, 1900.0, at.y));
#else
		// With hard use some places have been much luckier than others beside them.
		float luck = mix(1.0, 0.25 + 1.4 * ramp(0.36, 0.64, 0.5 * vast.w + 0.5 * broad.w), ramp(1.1, 1.9, rubbed));
		float knocked = (0.55 + 1.2 * near.x + 0.35 * around.g) * luck;
#endif
		float patches = 0.55 * broad.x + 0.45 * mid.x;
		float wide = rubbed * proud * ramp(0.1, 0.35, proud) * knocked * (2.4 + 1.6 * coat) * ramp(0.65 - 0.2 * rubbed, 0.73 - 0.15 * rubbed, patches + 0.08 * near.x) * (0.1 + 1.8 * mid.z);
#ifdef WOOD
		// The edge of a piece of wood splits off here and there, and is only worn round between.
		wide *= ramp(0.44, 0.6, 0.45 * vast.x + 0.55 * broad.y);
#endif
		// So far under nought it is without a cause that neither the soft border below nor a pixel from afar reaches it.
		float idle = max(0.9, crisp + 0.2);
		float through = wide - from_edge * (0.5 + mix(0.5, fine.x, 0.35 + 0.65 * coat)) - mix(idle, 0.5, ramp(0.0, 0.3, rubbed)) + 0.3 * ramp(0.0, 0.3, wide);
#ifdef THING
		// This is in millimetres; what comes on top of it below is not, and must not be blurred over as many of them as a pixel is
		// wide, or all of a side is a little bare from afar.
		float along_edges = through;
#endif
		// Chips grow out of the worn line, and few stand free.
		float chipped = coat * rubbed * min(proud * 1.5, 1.0) * knocked * (1.0 - ramp(0.5, 3.2, from_edge));
		through = max(through, (0.55 * mid.y + 0.25 * fine.y + 0.2 * broad.y - 1.12 + 0.12 * min(3.0 * chipped, 1.0) + 0.42 * min(chipped, 1.0)) * 2.8 - idle * (1.0 - ramp(0.0, 0.3, rubbed)));
#ifdef WOOD
		// A round piece has no edge to rub: where it is knocked the fresh wood shows, in splinters along the grain.
		through = max(through, (0.9 * rubbed * ramp(0.2, 0.9, near.x) * min(1.0, 0.45 + 2.0 * proud) + 0.5 * pores + 0.9 * patches + 0.3 * mid.y - 1.72) * 1.6 - idle * (1.0 - ramp(0.0, 0.3, rubbed)));
#endif
#ifdef THING
		// Hands take a coat too, last of all: a grip of paint is worn through in bands.
		through = max(through, (coat * held * (0.8 + 0.4 * proud) - 1.2 + 0.4 * mid.x + 0.35 * broad.x + 0.2 * fine.z) * 2.2 - idle * (1.0 - ramp(0.0, 0.3, wear_one.y)));
#else
		// Hands take a coat too, last of all: most in the middle of their place, and thinning out in patches towards its border,
		// so that the place itself is never seen.
		through = max(through, (coat * touched * near.y * (1.2 + 0.3 * proud) - 2.05 + 0.6 * broad.x + 0.5 * vast.x + 0.45 * mid.x + 0.35 * fine.z) * 1.8 - idle * (1.0 - ramp(0.0, 0.3, wear_one.y)));
#endif

#ifdef THING
		// --- Weather gets in under the coat where something has opened it: at some stretches of a plate's border, most of them low
		// down where it stays wet, and lifts it in flakes that thin out from there. ---
		float opened = ramp(0.46, 0.6, 0.55 * cloud.z + 0.45 * blot.w + 0.16 * (1.0 - ramp(900.0, 2300.0, at.y)));
		float flaking = rained * coat * wear_one.x * wear_one.x * step(150.0, narrowest) * opened * (1.0 - ramp(0.0, 50.0 + 150.0 * blot.x, from_border));
		// And round what has been knocked, such as a bolt.
		flaking = max(flaking, rained * coat * wear_one.x * wear_one.x * ramp(0.05, 0.7, near.x) * (0.55 + 0.7 * blot.z));
		if (flaking > 0.05) {
			through = max(through, (0.66 * flaking - (0.2 * blot.y + 0.2 * vast.x + 0.28 * broad.y + 0.24 * mid.x + 0.08 * fine.y) + 0.01) * 17.0);
		}
		// --- Scuffs: what is dragged along a side or set down on it takes the coat in long patches, and scrapes it round about. ---
		float scraped = max(near.x * wear_one.x * wears.x, around.g * wear_one.w * wears.w);
		if (scraped > 0.02) {
			vec3 drawn = moved - level * dot(moved, level) * 0.86;
			vec4 drag = calm_noise(TURNED_A * drawn, 9.0, pixel);
			float torn = 0.45 * drag.x + 0.3 * broad.y + 0.25 * vast.y;
			float hard = 0.44 * ramp(0.1, 1.0, scraped);
			through = max(through, (hard - torn + 0.06 * (fine.y - 0.5)) * 14.0);
			float grazed = ramp(0.5, 0.66, 0.3 * drag.z + 0.3 * vast.z + 0.4 * ramp(0.0, 0.7, scraped) + 0.12);
			tone = mix(tone, tone * 1.14 + 0.012, 0.6 * grazed * coat);
			rough = mix(rough, mix(polished_roughness, rough, 0.5), 0.5 * grazed);
		}
#endif

		// A coat is thinned and polished before it breaks.
		float thinned = coat * ramp(-2.2, 0.0, through) * ramp(0.0, 0.3, rubbed);
		rough = mix(rough, polished_roughness, thinned * 0.7);
#ifdef THING
		thinned *= max(1.0 - ramp(4.0, 14.0, edge), max(ramp(0.05, 0.4, scraped), ramp(0.1, 0.4, flaking)));
#endif
		tone *= 1.0 - 0.16 * thinned;

		// --- Moving parts: tracks along the way they slide, on what stands out. ---
		float swept = 0.0;
		if (near.z > 0.0) {
			vec3 squeezed = moved - slides_along * slid_by * (1.0 - 1.0 / 45.0);
			vec4 track = fading_noise(TURNED_A * squeezed, 0.55, pixel);
			float slid = wear_one.z * wears.z * ramp(0.0, 0.5, near.z) * (coat + bare_metal > 0.5 ? 1.0 : 0.72 + 0.28 * max(ramp(0.0, 0.3, ridge), ramp(0.0, 0.3, proud)));
			float bright = (slid * 0.98 - 0.62 * track.x - 0.12 * fine.y - 0.34 * broad.z - 0.05) * 1.9;
			swept = ramp(-0.2, 0.3, bright);
			through = max(through, bright);
		}
		if (lever.w > 0.0 && place.x < lever.x) {
			// The end of a lever draws an arc in the coat under it.
			vec2 arm = at.xy - lever.xy * 1000.0;
			float off_arc = abs(length(arm) - lever.w * 1000.0 + 1.2 * (mid.z - 0.5));
			through = max(through, (wear_one.z * 1.5 - 0.4 - 0.5 * mid.w - 1.6 * off_arc) * (1.0 - ramp(9.0, 15.0, abs(arm.y))) - 0.02);
		}

		// --- Scratches: gathered where it is worked and laid down, mostly in the gloss, seldom to what is under. ---
		float deep = 0.0;
		if (carried > 0.0) {
#ifdef THING
			// Along the ground on what stands, whichever way it looks.
			bool side = abs(out_of.y) < 0.7;
			vec2 flat_at = (side ? vec2(dot(at, level), at.y) : at.xz) + fract((seed + lot) * vec2(0.7549, 0.5698)) * vec2(700.0, 300.0);
#else
			bool side = abs(out_of.z) > abs(out_of.y);
			vec2 flat_at = (side ? at.xy : at.xz) + fract(seed * vec2(0.7549, 0.5698)) * vec2(700.0, 300.0);
#endif
			int kind = int(seed) * 7 + (side ? (out_of.z > 0.0 ? 0 : 1) : (out_of.y > 0.0 ? 2 : 3));
			vec2 along = vec2(0.990 * flat_at.x + 0.141 * flat_at.y, -0.141 * flat_at.x + 0.990 * flat_at.y);
			vec2 one = scratch(along, vec2(96.0, 15.0), 0.16, 0.13, 0.75 * carried, pixel, kind);
			// The hairlines cannot be seen from afar.
			vec2 two = vec2(0.0);
			if (pixel < 0.3) {
				vec2 across = vec2(0.94 * flat_at.x - 0.342 * flat_at.y, 0.342 * flat_at.x + 0.94 * flat_at.y);
				two = scratch(across, vec2(26.0, 5.0), 0.35, 0.05, 0.8 * carried, pixel, kind + 13);
			}
			float gathering = ramp(0.45, 0.7, 0.75 * vast.w + 0.5 * max(near.x, near.z) + 0.25 * around.g) * ramp(0.2, 0.45, mid.w + 0.15);
#ifdef THING
			float cut = max(one.x, two.x * 0.8) * gathering * (1.0 - sheltered);
#else
			float cut = max(one.x, two.x * 0.8) * gathering * (1.0 - sheltered) * step(sizes.x, 0.8);
#endif
			deep = one.x > two.x ? cut * ramp(0.8, 0.9, one.y) : 0.0;
			tone = mix(tone, tone * 1.35 + 0.004, cut * 0.6);
			rough = mix(rough, 0.35 * rough + 0.6 * polished_roughness, cut);
		}

		// --- Blows: dents and gouges where edges are knocked. The coat in them breaks, and wood is crushed darker. ---
		float dented = 0.0;
		vec3 depth = vec3(0.0); // what the form itself would turn the light, if it were cut or struck there
		if (wear_two.z > 0.0 && wears.x > 0.0 && near.x > 0.0 && pixel < 1.6) {
			// Nothing strikes quite round.
			vec3 struck = moved + 2.4 * (mid.xyz - 0.5) + 0.7 * (fine.xyz - 0.5);
			vec4 hit = blow(struck, out_of, wear_two.z * ramp(0.05, 0.6, near.x));
#ifdef WOOD
			// It is soft: more of them, and further from the corners.
			vec4 more = blow(struck.zxy + 90.0, out_of.zxy, wear_two.z * ramp(0.0, 0.3, near.x));
			hit = more.w > hit.w ? vec4(more.yzx, more.w) : hit;
#endif
			hit *= 1.0 - ramp(0.8, 1.6, pixel);
			dented = hit.w;
			depth = 0.9 * hit.xyz;
#ifdef COAT
			through = dented > 0.0 ? max(through, 2.2 * dented - 1.15 + 1.1 * (fine.x - 0.5) + 1.2 * (mid.x - 0.5)) : through;
#endif
			tone *= 1.0 - CRUSHED * dented;
		}

		// --- The coat's own thickness: a small step down to what is under, along the border of what is bare. ---
#ifdef COAT
		if (pixel < 0.55) {
			vec3 to_right = dFdx(at);
			vec3 up = dFdy(at);
			vec3 over = cross(up, out_of);
			vec3 beside = cross(out_of, to_right);
			float area = dot(to_right, over);
			vec3 slope = (dFdx(through) * over + dFdy(through) * beside) * sign(area);
			float steep = length(slope);
			float breadth = max(0.2, 1.1 * pixel);
			// How far in from the border, in millimetres. The step lies within it, so that there is none where the coat holds.
			float inside = through / max(steep / max(abs(area), 1e-6), 0.25);
			float lip = max(0.0, 1.0 - abs(inside - 0.4 * breadth) / breadth);
			// On the edge itself, and where something slides over it, the step is worn away. Elsewhere it is sharp in places and
			// rubbed round in others, and small chips that stand free are shallow.
			lip *= ramp(0.2, 1.0, edge) * (1.0 - ramp(0.0, 0.3, near.z)) * mix(0.35, 1.0, ramp(0.0, 0.5, wide)) * (0.4 + 0.6 * ramp(0.35, 0.6, broad.z));
			// What faces the ground has only weak light from everywhere, in which so low a step is not seen.
			lip *= 1.0 - 0.8 * ramp(-0.1, 0.6, -(MODEL_MATRIX * vec4(out_of, 0.0)).y);
			depth += slope / max(steep, 1e-6) * lip * 0.85 * (1.0 - ramp(0.2, 0.55, pixel));
		}
#endif

		// --- What is under. ---
#ifdef THING
		float sharp = min(crisp, 0.6);
		float bare = max(max(ramp(-crisp, crisp, along_edges) * min(1.0, 5.0 / pixel), ramp(-sharp, sharp, through)), deep);
		crisp = sharp;
#else
		float bare = max(ramp(-crisp, crisp, through), deep);
#endif
		float soft = max(ramp(-0.9, 0.9, through) * 0.85, pressed);
		// What slides leaves thin marks in plastic, and not a soft shine.
		soft = max(soft, 0.9 * ramp(0.0, 0.12, swept - 0.45) * (1.0 - bare_metal));
		float bared = mix(max(soft, deep), bare, coat);
#ifdef THING
		tone = mix(tone, primer.rgb, coat * ramp(-crisp, crisp, through + 0.25 * mid.z) * (1.0 - bare));
#else
		tone = mix(tone, primer.rgb, coat * ramp(-crisp, crisp, through + 0.3 * mid.z * ramp(0.3, 0.7, broad.y)) * (1.0 - bare));
#endif
		tone = mix(tone, under_colour.rgb * (0.85 + 0.3 * mid.w), bared);
		metal = mix(metal, under_metallic, bared);
		rough = mix(rough, clamp(under_roughness + 0.22 * (fine.z - 0.5) + 0.2 * (mid.x - 0.5), 0.05, 1.0), bared);
		// The grain is rubbed smooth where it is polished.
		bumps = bumps * (1.0 - 0.85 * max(max(held, bared), 0.6 * leant)) + depth;

#ifdef THING
		// --- Weather: soil splashed up from the ground, dust on what lies open, what the rain has washed down from every seam and
		// bolt, and dirt that has stayed in the corners and along the plates' borders. ---
		float soil = 1.0 - ramp(350.0, 1500.0, at.y + 500.0 * (cloud.w - 0.5));
		float cleaned = max(bared, max(held, min(2.0 * wear_one.y, 1.0) * ramp(0.1, 0.5, near.y)));
		float settled = ramp(0.56, 0.74, filled + 0.07 * (vast.z - 0.5) + 0.05 * (broad.z - 0.5) + 0.05 * (mid.z - 0.5));
		settled = max(settled, 0.8 * (1.0 - ramp(0.3, 4.0, corner)));
		settled = max(settled, seam_dirt * (0.4 + 0.6 * broad.w));
		settled = max(settled, 0.75 * (1.0 - 0.6 * handled) * step(110.0, narrowest) * (1.0 - ramp(1.0, 5.0 + 16.0 * broad.w * vast.w, from_border)));
		float splashed = 0.85 * ramp(0.25, 0.85, around.b + 0.7 * (vast.x - 0.5) + 0.5 * (broad.z - 0.5) + 0.3 * (mid.z - 0.5)) * soil;
		float open_to = ramp(0.3, 0.75, sky);
		float dusty = ramp(0.35, 0.9, out_of.y) * open_to * (0.25 + 0.75 * ramp(0.32, 0.68, 0.4 * cloud.y + 0.35 * vast.z + 0.25 * broad.z));
		// What is carried is rubbed clean of the most of it.
		dusty *= 1.0 - 0.5 * handled;
		dusty = max(dusty, clings * (0.4 + 0.6 * vast.z));
		float run = 0.0;
		if (rained * stands > 0.0) {
			// From a seam above it runs a metre or so and thins out; where the form says that something drips, it is darkest.
			float down = 0.5 + 0.8 * (band_down.x - 0.5) + 0.6 * (thread_down.x - 0.5);
			float fed = 0.12 + 0.88 * (1.0 - ramp(60.0, 420.0 + 800.0 * fract(lot * 7.3), borders.x + 700.0 * (band_down.z - 0.5)));
			float drips = around.b * (1.0 - soil);
			run = ramp(0.47, 0.66, down) * fed * rained;
			run = max(run, ramp(0.2, 0.75, drips + 0.9 * (0.6 * thread_down.y + 0.4 * band_down.y - 0.5)) * ramp(0.02, 0.2, drips));
			// Dirt comes loose with the flakes, and runs from them.
			run = max(run, 0.9 * ramp(0.05, 0.5, flaking) * ramp(0.48, 0.66, thread_down.w));
			run *= stands * open_to;
			splashed = max(splashed, 0.8 * rained * (1.0 - ramp(700.0, 2100.0, at.y + 1300.0 * (cloud.x - 0.5) + 500.0 * (vast.y - 0.5))));
			// Clean pale lines beside the dark ones, where the rain has washed the dust away.
			tone *= 1.0 + 0.14 * age * rained * stands * ramp(0.52, 0.7, 0.5 * thread_down.z + 0.5 * band_down.w);
		}
		float kept = age * (1.0 - 0.88 * cleaned) * (1.0 - 0.8 * burnt);
		float dirt = kept * max(max(0.9 * settled, splashed), max(0.6 * dusty, 0.8 * run));
		vec3 earth = mix(mix(RUN, GRIME, 0.4), SOIL, max(soil * (1.0 - 0.5 * settled), dusty));
		earth *= 0.85 + 0.3 * cloud.w;
		tone *= 1.0 - 0.6 * metal * dirt * (1.0 - dirt);
		tone = mix(tone, earth, dirt);
		metal *= 1.0 - dirt;
		rough = mix(rough, 0.95, dirt);

		// --- The torch, whatever the condition: beside the cut the paint is gone and the steel has run through straw and blue, then
		// the coat is blistered and brown, and soot has gone up from the flame. ---
		if (wear_two.y > 0.0) {
			// How far from the cut, in millimetres, from how strong the place is there: see WearField, and SiloForm.Scorched for the
			// reach. The flame did not go quite evenly.
			float wander = 12.0 * (vast.z - 0.5) + 8.0 * (broad.x - 0.5);
			float away = 110.0 * sqrt(1.0 - sqrt(near.w)) + wander;
			float reached = step(0.001, near.w);
			// Soot goes up: a place is black from what was cut under it, and a little outside it where the front leans back, in tongues.
			float below = texture(worn_places, in_grid + vec3(0.045 * sign(place.x), -0.085, 0.0) / crevice_size).w;
			float tongue = ramp(0.36, 0.68, 0.6 * band_down.x + 0.4 * thread_down.y);
			tongue = mix(0.55 + 0.5 * (cloud.y - 0.5) + 0.3 * (broad.y - 0.5), tongue, stands);
			// Behind a plate the steel is bare, and the heat has gone further in it.
			float on_back = burnt * is_sheet * ramp(0.6, 0.8, abs(out_of.x));
			float sooted = ramp(0.08, 0.75, max(0.75 * near.w * (0.55 + 0.9 * vast.w), 1.35 * below * tongue)) * (1.0 - burnt * (1.0 - 0.8 * on_back));
			float bared_by_heat = max((1.0 - ramp(21.0, 27.0, away)) * reached * (1.0 - burnt), on_back * reached * (1.0 - ramp(46.0, 62.0, away)));
			float line_seen = min(1.0, 7.0 / pixel);
			// The steel is dark at the cut, and beside that a thin line of blue and one of straw. On the lip they lie at its outer border, and on
			// a piece that was cut out just inside its own.
			float lip = burnt * (1.0 - on_back) * ramp(9.0, 15.0, 110.0 * sqrt(1.0 - sqrt(near.w))) * step(0.6, abs(out_of.x));
			float from_line = on_back > 0.5 ? 0.47 * away : (burnt > 0.5 ? 27.0 - 2.2 * from_border - 2.0 * (broad.y - 0.5) : away);
			float heated = max(bared_by_heat, lip);
			vec3 tinted = mix(burnt > 0.5 ? tone * (1.0 - 0.55 * on_back) : vec3(0.035, 0.032, 0.03), vec3(0.06, 0.088, 0.155), (0.8 - 0.45 * on_back) * ramp(11.0, 15.0, from_line) * (1.0 - ramp(17.0, 21.0, from_line)));
			tinted = mix(tinted, vec3(0.19, 0.135, 0.06), (0.8 - 0.55 * on_back * (0.5 + cloud.z)) * ramp(18.0, 22.0, from_line));
			float blistered = (1.0 - burnt) * (1.0 - ramp(26.0, 80.0, away)) * reached;
			tone = mix(tone, tone * vec3(0.42, 0.33, 0.24), blistered);
			bumps += (mid.xyz - 0.5) * 0.9 * blistered * (1.0 - bared_by_heat) * (1.0 - ramp(0.8, 2.0, pixel));
			tone = mix(tone, SOOT * 2.2, 0.88 * sooted);
			rough = mix(rough, 0.95, max(sooted, blistered));
			metal *= 1.0 - sooted;
			tone = mix(tone, tinted, heated * line_seen * (1.0 - 0.6 * sooted));
			metal = mix(metal, 0.6, bared_by_heat * line_seen * (1.0 - sooted));
			rough = mix(rough, 0.45, bared_by_heat * line_seen);
		}
#else
		// --- Dirt: in crevices and inward corners, round what stands on a flat side, and dust on what faces up; not where
		// something rubs. ---
		float gathered = ramp(0.55, 0.7, filled + 0.08 * (broad.z - 0.5) + 0.1 * (mid.z - 0.5) + 0.05 * (fine.z - 0.5));
		// A flat side that leans may have up to 0.53.
		gathered *= ramp(0.535, 0.58, filled);
		gathered = max(gathered, sheltered * (1.0 - ramp(0.3, 2.4, corner)));
		gathered = max(gathered, 0.8 * ramp(0.3, 0.8, around.b + 0.5 * (mid.z - 0.5) + 0.5 * (broad.z - 0.5)));
		float lying = max(ramp(0.3, 0.9, out_of.y), clings) * ramp(0.2, 0.42, filled) * (0.3 + 0.7 * ramp(0.3, 0.7, 0.45 * vast.z + 0.35 * broad.z + 0.2 * mid.z)) * DUSTY;
		float cleaned = max(bared, max(held, max(0.7 * leant, min(2.5 * wear_one.y, 1.0) * ramp(0.05, 0.35, near.y))));
		float dirt = wear_two.x * max(gathered * 0.95, lying * 0.62) * (1.0 - 0.88 * cleaned);
#ifdef WOOD
		tone = mix(tone, GRIME, 0.6 * wear_two.x * pores * (1.0 - 0.5 * bared));
#endif
		// Metal that is part covered must darken first: its colour is far too light for something that is no metal.
		tone *= 1.0 - 0.6 * metal * dirt * (1.0 - dirt);
		tone = mix(tone, mix(DUST, GRIME, ramp(0.05, 0.6, gathered) * 0.8), dirt);
		metal *= 1.0 - dirt;
		rough = mix(rough, 0.95, dirt);

		// --- Powder gas: heat has tinted bare steel near it, and soot lies in streaks from where it comes out: most on what
		// looks at the bore or along it, and half as much outside. What slides, and edges that rub, stay clear. ---
		if (near.w > 0.0) {
			float hot = wear_two.y * bare_metal * (1.0 - coat) * ramp(0.03, 0.3, near.w);
			tone *= mix(vec3(1.0), mix(vec3(1.12, 1.0, 0.78), vec3(0.8, 0.92, 1.15), ramp(0.15, 0.5, near.w + 0.3 * (vast.y - 0.5))), 0.6 * hot);
			float inner = 1.0 - ramp(0.3, 0.85, dot(out_of.yz, normalize(place.yz + vec2(1e-6))));
			float uneven = 0.6 * wiped.z + 0.4 * broad.y;
			float level = wear_two.y * (near.w * (1.0 + 1.1 * inner) + 0.3 * near.w * (1.0 - ramp(0.0, 3.5, corner)));
			float soot = clamp(1.5 * level * ramp(0.5 - 0.5 * level, 0.95 - 0.45 * level, uneven + 0.12 * inner) + 0.45 * level, 0.0, 0.68 + 0.26 * inner);
			soot *= (1.0 - 0.75 * swept) * (1.0 - 0.35 * bared * (1.0 - coat)) * (1.0 - 0.6 * pressed);
			tone = mix(SOOT, tone, pow(1.0 - soot, 2.4));
			metal *= 1.0 - soot;
			rough = mix(rough, 0.92, soot);
		}
	#endif
	}

#ifdef THING
	// What the sky's light does not reach. The shadow of the sun is the engine's.
	AO = mix(lit_within, 1.0, ramp(0.0, 0.92, sky));
	AO_LIGHT_AFFECT = 0.15;
#endif
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * MODEL_MATRIX * vec4(rounded + bumps, 0.0)).xyz);
	ALBEDO = tone;
	METALLIC = metal;
	ROUGHNESS = min(rough, 1.0);
	SPECULAR = shine;
#ifdef THING
	if (rained_on > 0.0) {
		// Wet: darker where the coat is dull, and a film that shines on what faces up, and runs in threads down what is upright.
		float film = rained_on * sky * mix(0.35 + 0.65 * smoothstep(0.4, 0.6, texture(chance, at * vec3(0.004, 0.0007, 0.004)).x), 1.0, ramp(0.1, 0.8, out_of.y));
		ALBEDO *= 1.0 - 0.42 * film * smoothstep(0.35, 0.8, rough);
		ROUGHNESS = mix(ROUGHNESS, 0.16, 0.85 * film);
		SPECULAR = mix(SPECULAR, 0.5, film);
	}
#endif
}

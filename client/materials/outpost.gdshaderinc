// The outpost's houses and things (client/OutpostTown.cs gives the values): what each is made of comes with its points, as OutpostStuff's numbers. Under all is a measured surface or a plain
// tone; over it lies what weather and years have done, each by its own cause: rain that runs down from an edge, earth splashed up from the ground, moss on the side that the sun does not reach, rust
// where water stands on steel, and what hands and feet have worn. Lengths are in metres, and all follows the outpost's own coordinates.
// The word FINE is for a graphics card with room to spare: with it every cause has a grain of its own; without it several share one, and fewer pictures are asked for.

// Eight measured surfaces, in client/outpost/SOURCES.md's order: colour with height, and normal's x and y with roughness and how open it is.
uniform sampler2DArray colours : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray forms : filter_linear_mipmap_anisotropic, repeat_enable;
// HighlandNoise's four fields of chance.
uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
// OutpostSky's grid: how open a place is to the sky, and how much of the lamps' light finds its way there. Where it begins, and how large it is.
uniform sampler3D around : filter_linear, repeat_disable;
uniform vec3 around_from = vec3(0.0);
uniform vec3 around_size = vec3(1.0);
// How wet all is that the sky can reach, how hard it rains, and how strong the wind is.
uniform float wet = 0.0;
uniform float raining = 0.0;
uniform float wind = 1.0;
// How much of their light the lamps give, 0 by day; and the one whose light goes out has its own.
uniform float lit = 0.0;
uniform float lit_late = 0.0;
uniform vec3 lamp_light = vec3(1.0, 0.69, 0.39);

const vec2 WIND = vec2(0.92, 0.39);
const float LATE = 11.0;
// How wide and high a plate of a hull is.
const vec2 PLATES = vec2(1.55, 2.35);
const float LAMP_GLOWS = 1.15;
// How wide a lane of the pad is, and where engines have burned against it: OutpostHappened has the same places, how far, and how much.
const float LANE = 4.8;
const vec4 BLASTS[3] = vec4[3](vec4(-15.2, 17.4, 4.4, 0.8), vec4(4.2, 17.4, 4.2, 0.85), vec4(36.0, 7.2, 6.5, 1.0));

// OutpostStuff, by its numbers.
const int CAST = 0, MOULDED = 1, TIMBER = 2, BEAM = 3, SHEET = 4, STEEL = 5, ZINC = 6, PAINTED = 7, GLASS = 8, LIT_GLASS = 9, LAMP = 10, CLOTH = 11, BLACK = 12, PAPER = 13, GRIP = 14, INDOORS = 15, CUT = 16,
		FLAG = 17, BRIGHT = 18, LEATHER = 19, SLAB = 20, PRINTED = 21, HULL = 22, TILE = 23, COMPOSITE = 24, LINING = 25, MARK = 26, DISPLAY = 27, CHARGE = 28;

// The surfaces' places in the pictures.
const float BOARDED = 0.0, STAINED = 1.0, FLOOR = 2.0, PLANKS = 3.0, RUST = 4.0, SPOTTED = 5.0, MOSS = 6.0, PLATE = 7.0;

// For each stuff the surface that is measured under it, or less than nothing for none: which, how often it comes again in a metre, how far its number of chance moves it, and how deep it is.
const vec4 NONE = vec4(-1.0);
const vec4 READS[29] = vec4[29](
		vec4(BOARDED, 1.0 / 2.0, 0.0, 1.9), vec4(STAINED, 1.0 / 2.4, 3.7, 1.0), vec4(PLANKS, 1.0 / 1.5, 0.0, 2.0), vec4(PLANKS, 1.0, 0.0, 1.7), vec4(PLATE, 1.0 / 2.6, 1.0, 0.8), NONE, NONE,
		vec4(SPOTTED, 1.0 / 1.3, 5.0, 0.5), NONE, NONE, NONE, NONE, NONE, NONE, NONE, vec4(PLANKS, 1.0 / 1.5, 0.0, 1.0), NONE, NONE, NONE, NONE, vec4(FLOOR, 1.0 / 3.0, 0.0, 2.2),
		vec4(FLOOR, 1.0 / 2.2, 5.0, 1.2), vec4(PLATE, 1.0 / 1.7, 7.0, 0.12), NONE, NONE, NONE, vec4(PLATE, 1.0 / 1.7, 7.0, 0.12), NONE, NONE);

varying vec3 at;
varying vec3 facing;
varying vec3 along;
varying flat vec4 own; // its stuff, its number of chance, how worn it is, its lamp

float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

float cell_chance(vec2 cell) {
	return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453);
}

// How black it is by the lander's four engines: round them, and from the ground up to where they hang.
float soot(vec2 where, float over) {
	vec2 off = abs(where - vec2(-5.5, 20.8)) - vec2(9.2, 2.7);
	return (1.0 - smoothstep(0.7, 4.0, length(off))) * (1.0 - smoothstep(1.5, 5.6, over));
}

// How far a place is from the middle line that crawlers take over the yard: OutpostPlan.Way goes on from its end.
float tracked(vec2 where) {
	const vec2 GATEWARD = vec2(20.6, -13.3);
	const vec2 DEPOT = vec2(-17.0, -12.6);
	vec2 line = DEPOT - GATEWARD;
	vec2 off = where - GATEWARD;
	return length(off - line * clamp(dot(off, line) / dot(line, line), 0.0, 1.0));
}

void vertex() {
	own = vec4(floor(COLOR.r * 255.0 + 0.5), COLOR.g, COLOR.b, floor(COLOR.a * 255.0 + 0.5));
	if (int(own.x) == FLAG) {
		// It is tied at one end and goes with the wind from there: low when that is weak, out and flapping when it is strong.
		float out_ = UV.y;
		vec3 tied = VERTEX - vec3(out_, 0.0, 0.0);
		float gust = 0.75 + 0.5 * textureLod(chance, vec2(TIME * 0.045, tied.x * 0.013), 0.0).x;
		float lift = clamp(0.95 * wind * gust, 0.12, 1.25);
		vec3 blown = normalize(vec3(WIND.x * lift, -max(1.05 - lift, 0.06), WIND.y * lift));
		vec3 aside = normalize(vec3(-WIND.y, 0.0, WIND.x));
		float wave = sin(5.2 * out_ - (5.0 + 5.0 * wind) * TIME + tied.x * 3.0) + 0.5 * sin(9.0 * out_ - 13.0 * TIME + tied.z);
		vec3 up = VERTEX.y * vec3(0.0, 1.0, 0.0);
		VERTEX = vec3(tied.x, tied.y - UV.x, tied.z) + blown * out_ + UV.x * vec3(0.0, 1.0, 0.0) + aside * wave * 0.09 * out_;
		float turns = cos(5.2 * out_ - (5.0 + 5.0 * wind) * TIME + tied.x * 3.0) * 0.45;
		NORMAL = normalize(sign(NORMAL.z) * (aside - turns * blown));
	}
	at = VERTEX;
	facing = NORMAL;
	along = TANGENT.xyz;
}

struct Look {
	vec3 tone;
	float metal;
	float rough;
	vec2 bump;
	float shade;
	float height;
};

// One of the measured surfaces, read there.
Look measured(float layer, vec2 where, vec2 right, vec2 down, float bumps) {
	vec4 colour = textureGrad(colours, vec3(where, layer), right, down);
	vec4 form = textureGrad(forms, vec3(where, layer), right, down);
	return Look(colour.rgb, 0.0, form.b, (form.rg * 2.0 - 1.0) * bumps, form.a, colour.a);
}

Look plain(vec3 tone, float metal, float rough) {
	return Look(tone, metal, rough, vec2(0.0), 1.0, 0.5);
}

// Warm light behind small panes: a curtain half drawn, and what stands on the sill.
vec3 window_light(vec2 where, float number) {
	vec4 slow = textureLod(chance, vec2(number * 0.37, where.x * 0.6 + number), 0.0);
	float folds = 0.75 + 0.25 * sin(58.0 * where.x + 5.0 * slow.y);
	float curtain = smoothstep(0.16, 0.2, abs(where.x - 0.36) + 0.05 * slow.x);
	float falls = 1.15 - 0.55 * where.y;
	float sill = smoothstep(0.05, 0.075, where.y - 0.16 * step(0.55, slow.z) * smoothstep(0.1, 0.06, abs(where.x - 0.42)));
	return mix(vec3(0.75), vec3(0.62, 0.5, 0.36) * folds, curtain) * falls * (0.25 + 0.75 * sill);
}

// Lines of ink that nobody can read, under a heavier one; and on the largest sheet a stamp.
float ink(vec2 where, float number) {
	float line = floor(where.y * 17.0);
	float reach = 0.3 + 0.6 * cell_chance(vec2(line, number * 91.0));
	float words = step(0.22, fract(where.x * (9.0 + 5.0 * cell_chance(vec2(line, number)))+ 0.7 * line));
	float row = step(0.45, fract(where.y * 17.0)) * step(0.1, where.x) * step(where.x, 0.1 + 0.8 * reach) * step(where.y, 0.76) * step(0.12, where.y) * step(0.12, cell_chance(vec2(number, line)));
	// Each word is of letters, some higher than others.
	float letter = floor(where.x * 95.0);
	float tall = 0.55 + 0.3 * cell_chance(vec2(letter, line + number));
	row *= step(0.2, fract(where.x * 95.0)) * step(fract(where.y * 17.0), 0.45 + 0.55 * tall) * (0.55 + 0.45 * cell_chance(vec2(line, letter)));
	float head = step(0.82, where.y) * step(where.y, 0.9) * step(0.1, where.x) * step(where.x, 0.62);
	float stamp = number > 0.97 ? smoothstep(0.02, 0.0, abs(length((where - vec2(0.76, 0.2)) * vec2(1.0, 1.35)) - 0.1)) * 0.6 : 0.0;
	return max(max(row * words * 0.75, head * 0.9), stamp);
}

// Which of its colours a piece of hull has: most were pale once, some grey, some never painted and blue and brown from the heat, some dark.
vec3 hull_coat(float number) {
	vec3 coat = mix(vec3(0.36, 0.35, 0.32), vec3(0.2, 0.215, 0.215), step(0.46, number));
	coat = mix(coat, vec3(0.2, 0.2, 0.2), step(0.69, number));
	return mix(coat, vec3(0.075, 0.08, 0.085), step(0.84, number));
}

// What a worn display shows: a column that says how much, and rows of short parts; some rows are dead, and some parts of them.
float shown(vec2 where, float number) {
	vec2 part = where / vec2(0.0125, 0.034);
	vec2 cell = floor(part);
	float row = cell_chance(vec2(cell.y, number * 61.0));
	float is_on = step(0.3, cell_chance(cell + number * 37.0)) * step(0.27, row) * step(cell.x, 5.0 + 26.0 * row);
	vec2 in_ = fract(part);
	float bar = step(0.18, in_.x) * step(0.3, in_.y) * step(in_.y, 0.3 + 0.55 * step(0.35, cell_chance(cell.yx + number)));
	float level = step(where.x, 0.03) * step(0.008, where.x) * step(where.y, 0.02 + 0.11 * number) * step(0.25, fract(where.y / 0.011));
	return max(is_on * bar * step(0.045, where.x), level);
}

void fragment() {
	int stuff = int(own.x + 0.5);
	vec3 n = normalize(facing);
	vec3 u = normalize(along - n * dot(along, n));
	vec3 v = cross(n, u);
	vec2 on = UV;
	float from_here = length(VERTEX);
	// All that is asked of the neighbouring pixels is asked before any branch.
	vec2 on_right = dFdx(UV);
	vec2 on_down = dFdy(UV);
	vec3 right = dFdx(at);
	vec3 down = dFdy(at);
	float pixel = max(length(right), length(down));
	// Where its side turns quickly there is an edge, or a pipe.
	float bend = max(length(dFdx(n)) / max(length(right), 1e-5), length(dFdy(n)) / max(length(down), 1e-5));
	float edge = smoothstep(12.0, 45.0, bend) * (1.0 - smoothstep(0.004, 0.014, pixel));
	float over = UV2.x;
	float under_edge = UV2.y;

	vec4 broad = texture(chance, (at.xz + vec2(at.y * 0.7, -at.y * 0.4)) / 9.0) - 0.5;
	vec4 lump = texture(chance, vec2(dot(at, u), dot(at, v)) / 1.9 + own.y * 7.0) - 0.5;
#ifdef FINE
	vec4 fine = texture(chance, vec2(dot(at, v), dot(at, u)) / 0.43 + own.y * 3.0) - 0.5;
#else
	vec4 fine = 0.7 * lump.wxyz;
#endif

	vec3 there = (at + n * 0.42 - around_from) / around_size;
	vec2 lies = texture(around, there).rg;
	// A wall sees half of the sky at most, and that is all of what it can see.
	float open = clamp(lies.r / mix(0.52, 0.94, clamp(n.y, 0.0, 1.0)), 0.0, 1.0);
	// Rain comes with the wind: it reaches in under a roof from there.
	float reached = clamp(lies.r * 1.5 - 0.25, 0.0, 1.0) * ramp(-0.6, 0.1, n.y);
	float damp = wet * reached;

	// The measured surface under it, if it has one, is read in one place for all.
	Look look = plain(vec3(0.3), 0.0, 0.8);
	vec4 read = READS[stuff];
	if (read.x >= 0.0) {
		vec2 where = on * read.y + own.y * read.z;
		vec2 where_right = on_right * read.y;
		vec2 where_down = on_down * read.y;
		if (stuff == TIMBER || stuff == INDOORS) {
			where = where.yx;
			where_right = where_right.yx;
			where_down = where_down.yx;
		} else if (stuff == BEAM) {
			// One board of the picture, there and back, whatever the piece's breadth.
			float across = abs(fract(on.y / 0.5) * 2.0 - 1.0);
			where = vec2((floor(own.y * 4.99) + 0.12 + 0.76 * across) / 5.0, on.x / 1.5 + own.y * 5.0);
			where_right = vec2(on_right.y * 0.6, on_right.x / 1.5);
			where_down = vec2(on_down.y * 0.6, on_down.x / 1.5);
		}
		look = measured(read.x, where, where_right, where_down, read.w);
	}
	vec3 shines = vec3(0.0);
	float stone = 0.0;
	float steel = 0.0;
	float specular = 0.5;

	if (stuff == CAST) {
		look.tone *= 0.86;
		// What was cast one day and what was cast the next do not have quite the same grey; and here is where the forms were held together.
		float lift = floor(on.y / 1.2);
		look.tone *= 0.95 + 0.1 * cell_chance(vec2(lift, own.y * 40.0)) + 0.35 * broad.x + 0.15 * lump.x;
		look.shade *= 1.0 - 0.3 * smoothstep(0.009 + pixel, 0.003, abs(fract(on.y / 1.2 + 0.5) - 0.5) * 1.2) * (1.0 - ramp(0.012, 0.04, pixel));
		look.shade *= 1.0 - 0.4 * smoothstep(0.008 + pixel, 0.003, abs(fract(on.x / 2.4 + 0.5) - 0.5) * 2.4) * (1.0 - ramp(0.012, 0.04, pixel));
		vec2 tie = (fract(vec2(on.x / 1.2, on.y / 1.2)) - 0.5) * 1.2;
		float hole = smoothstep(0.02 + pixel, 0.014, length(tie)) * (1.0 - ramp(0.01, 0.03, pixel));
		look.tone *= 1.0 - 0.7 * hole;
		stone = 1.0;
	} else if (stuff == MOULDED) {
		look.tone = mix(vec3(dot(look.tone, vec3(0.4, 0.45, 0.15))), look.tone, 0.5) * (1.02 + 0.2 * (own.y - 0.5) + 0.25 * broad.y);
		stone = 1.0;
	} else if (stuff == SLAB) {
		// What was poured, one lane beside the other; U and V are the outpost's own metres, and how far under an edge it is says how near its rim one is.
		vec2 lane = vec2(on.x + 1.1, on.y - 0.6) / LANE;
		vec2 field = floor(lane);
		look.tone *= 0.5 + 0.13 * cell_chance(field) + 0.32 * broad.x + 0.22 * lump.y;
		float clean = dot(look.tone, vec3(0.4, 0.45, 0.15));
		float rim = under_edge;
		// Between two lanes there is a joint with a seal in it, squeezed up here and gone there; and where four meet, a cup to tie a ship down by.
		vec2 to_joint = (0.5 - abs(fract(lane) - 0.5)) * LANE;
		float joint = min(to_joint.x, to_joint.y);
		float near = 1.0 - ramp(0.015, 0.06, pixel);
		look.tone *= 1.0 - 0.2 * smoothstep(0.24, 0.02, joint + 0.12 * lump.z);
		float seal = smoothstep(0.02 + pixel, 0.012, joint + 0.012 * lump.x) * near;
		look.tone = mix(look.tone, vec3(0.018, 0.018, 0.019), 0.9 * seal);
		look.bump *= 1.0 - seal;
		vec2 cup_at = fract(lane * 2.0 + 0.5) - 0.5;
		float cup = length(cup_at) * 0.5 * LANE;
		look.tone = mix(look.tone, vec3(0.2, 0.2, 0.195) * (1.0 + lump.x), smoothstep(0.125, 0.115, cup) * near);
		look.tone *= 1.0 - 0.93 * smoothstep(0.09, 0.08, cup) * near;
		look.metal = 0.7 * smoothstep(0.125, 0.115, cup) * smoothstep(0.08, 0.09, cup) * near;
		// Where engines have burned against it: black in the middle and brown farther out, in streaks from there; and where it was hottest it has run and shines.
		float burnt = 0.0;
		for (int i = 0; i < 3; i++) {
			vec2 off = at.xz - BLASTS[i].xy;
			float away = length(off) / BLASTS[i].z;
			if (away < 1.5) {
				float streaks = textureLod(chance, vec2(atan(off.y, off.x) * 0.9, away * 0.07 + BLASTS[i].z), 0.0).x - 0.5;
				burnt = max(burnt, BLASTS[i].w * smoothstep(1.1, 0.15, away - 1.1 * streaks + 0.25 * lump.x));
			}
		}
		look.tone = mix(look.tone, mix(vec3(0.075, 0.062, 0.05), vec3(0.02, 0.019, 0.019), burnt), 0.9 * smoothstep(0.0, 0.6, burnt));
		// Earth has been carried in over its rim.
		// At the rim itself it is all earth, of the ground's own colour, and farther in it lies in tongues.
		float dirt = ramp(0.0, 0.16, 2.0 * rim - 1.12 + 0.9 * lump.z + 0.6 * broad.w + 0.35 * fine.z);
		if (dirt > 0.01) {
			// Its crumbs are those of the moss, without the green.
			Look crumbs = measured(MOSS, on.yx / 1.3, on_right.yx / 1.3, on_down.yx / 1.3, 2.2);
			float height = crumbs.height + 0.5 * lump.y;
			dirt *= ramp(-0.1, 0.25, height - 0.75 + dirt);
			look.tone = mix(look.tone, vec3(0.115, 0.08, 0.051) * (0.55 + 0.9 * height), 0.96 * dirt);
			look.bump = mix(look.bump, crumbs.bump, dirt);
			look.shade *= mix(1.0, crumbs.shade, dirt);
		}
		// Two tracks of mud from the gate to the depot's door, where the crawlers go in.
		float track = abs(tracked(at.xz) - 1.05);
		look.tone = mix(look.tone, vec3(0.085, 0.066, 0.045) * (1.0 + 0.8 * fine.x), 0.8 * ramp(0.0, 0.3, 0.42 - track + 0.5 * lump.x + 0.3 * lump.z));
		float weeds = ramp(0.1, 0.3, 0.7 * rim - 0.7 + 0.9 * lump.w + 0.4 * fine.w);
		look.tone = mix(look.tone, vec3(0.062, 0.071, 0.026) * (1.0 + fine.x), 0.7 * weeds * (1.0 - dirt));
#ifdef FINE
		// It has cracked where it is weakest: from the joint on one side of a lane over its corner to the joint on the other, or from a cup out to the nearest joint. No crack begins or ends in the open.
		vec4 luck = vec4(cell_chance(field + 3.1), cell_chance(field + 7.7), cell_chance(field + 13.3), cell_chance(field + 19.9));
		vec2 within = fract(lane);
		within = mix(within, 1.0 - within, step(0.5, vec2(luck.x, fract(luck.x * 7.0)))) * LANE;
		vec2 goes_from = vec2(0.9 + 1.7 * luck.y, 0.0);
		vec2 goes_to = luck.w < 0.4 ? vec2(0.0, 0.8 + 1.9 * luck.z) : vec2(0.5 * LANE);
		vec2 goes = goes_to - goes_from;
		float gone = dot(within - goes_from, goes) / dot(goes, goes);
		float aside = dot(within - goes_from, normalize(vec2(-goes.y, goes.x))) + 0.16 * lump.x + 0.05 * (abs(fract(gone * 5.0 + luck.x) - 0.5) - 0.25) + 0.03 * fine.y;
		float cracked = step(luck.w, 0.62) * step(0.0, gone) * step(gone, 1.0) * (1.0 - ramp(0.012, 0.05, pixel));
		look.tone *= 1.0 - cracked * (0.62 * smoothstep(0.005 + 0.5 * pixel, 0.001, abs(aside)) + 0.2 * smoothstep(0.07, 0.0, abs(aside)) * ramp(-0.2, 0.2, fine.z));
		// Oil has dripped on it.
		float oil = ramp(0.02, 0.2, broad.w - 0.29 + 0.2 * fine.x);
		look.tone *= 1.0 - 0.25 * oil;
#endif
		// Whatever has happened to it, it is concrete: only its joints and its cups are darker than that is when it is wet.
		float least = 0.55 * clean * (1.0 - max(seal, smoothstep(0.125, 0.115, cup) * near)) * (1.0 - dirt);
		look.tone *= max(1.0, least / max(dot(look.tone, vec3(0.4, 0.45, 0.15)), 0.002));
		look.rough = 0.9 - 0.2 * smoothstep(0.55, 0.95, burnt);
		specular = 0.3;
		stone = 0.6;
	} else if (stuff == TIMBER) {
		float board = cell_chance(vec2(floor(on.y / 0.3), floor(on.x / 3.7 + own.y * 9.0)));
		look.tone *= mix(vec3(0.82, 0.76, 0.68), vec3(1.5, 1.46, 1.4), board * 0.75 + 0.5 * lump.x);
	} else if (stuff == BEAM) {
		look.tone *= (1.15 + 0.9 * (own.y - 0.4)) * vec3(1.06, 0.98, 0.88);
		// Where many have sat the grey is gone, and the wood is dark and smooth.
		float seat = own.z * ramp(0.3, 1.0, n.y) * ramp(-0.1, 0.25, 0.42 - abs(fract(on.x / 1.7) - 0.5) + 0.4 * lump.x);
		look.tone = mix(look.tone, look.tone * vec3(0.95, 0.66, 0.45), seat);
		look.rough = mix(look.rough, 0.42, seat);
	} else if (stuff == INDOORS) {
		look.tone *= vec3(2.5, 1.95, 1.4);
	} else if (stuff == SHEET) {
		float strip = floor(on.x / 0.45);
		float other = cell_chance(vec2(strip, own.y * 50.0));
		float worn = dot(look.tone, vec3(0.4, 0.45, 0.15)) / 0.167;
		look.tone = vec3(0.043, 0.049, 0.053) * (0.55 + 0.45 * worn) * (0.85 + 0.35 * other);
		if (other > 0.955) {
			// One that was changed later, and never painted.
			look.tone = vec3(0.17, 0.175, 0.175) * (0.75 + 0.25 * worn);
		}
		// The seams' own shade, from where the ribs are too thin to be drawn.
		float seam = abs(fract(on.x / 0.45 + 0.5) - 0.5) * 0.45;
		look.tone *= 1.0 - 0.35 * smoothstep(0.03 + pixel, 0.008, seam) * (1.0 - ramp(0.1, 0.3, pixel));
		look.rough = 0.68 + 0.14 * worn;
		steel = 0.38;
	} else if (stuff == STEEL || stuff == BRIGHT) {
		float brushed = texture(chance, vec2(on.x / 2.1, on.y * 5.0)).y - 0.5;
		look = plain(vec3(0.5, 0.5, 0.49) * (1.0 + 0.5 * brushed + 0.1 * lump.x), 0.92, 0.4 + 0.08 * lump.y + 0.12 * brushed);
		if (stuff == BRIGHT) {
			// Dark where nobody touches it, and bright where they do.
			float touched = ramp(-0.25, 0.3, lump.x + 0.6 * lump.w + 0.15);
			look.tone *= mix(0.55, 1.15, touched);
			look.rough = mix(0.55, 0.27, touched);
			steel = 0.25 * (1.0 - touched);
		} else {
			steel = 0.3;
		}
	} else if (stuff == ZINC) {
		float spangle = texture(chance, on * 7.3 + own.y).z;
		look = plain(vec3(0.215, 0.222, 0.228) * (0.85 + 0.25 * spangle + 0.4 * lump.x), 0.45, 0.55 + 0.25 * (spangle - 0.5));
		steel = 0.5;
	} else if (stuff == PAINTED) {
		vec3 coat = mix(vec3(0.105, 0.128, 0.112), vec3(0.19, 0.2, 0.185), step(0.72, own.y));
		coat = mix(coat, vec3(0.075, 0.09, 0.1), step(own.y, 0.2));
		coat *= (0.85 + 0.45 * own.y) * (1.0 + 0.35 * broad.x + 0.3 * lump.x);
		// Rust comes through at its foot and its edges, and more where it is worn.
		float gone = ramp(0.62, 0.8, 0.55 * look.height + 0.16 * own.z + 0.4 * lump.z + 0.3 * broad.w + 0.3 * edge + 0.22 * (1.0 - ramp(0.0, 0.3, over)));
#ifdef FINE
		Look rust = measured(RUST, on / 1.6, on_right / 1.6, on_down / 1.6, 1.5);
#else
		Look rust = plain(vec3(0.13, 0.052, 0.022) * (1.0 + fine.y), 0.0, 0.85);
#endif
		look.tone = mix(coat, rust.tone * 0.9, gone);
		look.rough = mix(0.46 + 0.2 * lump.y, 0.85, gone);
		look.bump = mix(look.bump, rust.bump, gone);
		// And along an edge that is handled the steel is bare.
		float bare = edge * ramp(-0.1, 0.2, fine.x + 0.5 * lump.y) * 0.8 * (1.0 - gone);
		look.tone = mix(look.tone, vec3(0.4), bare);
		look.metal = 0.9 * bare;
		look.rough = mix(look.rough, 0.38, bare);
		steel = 0.35;
	} else if (stuff == GLASS) {
		look = plain(vec3(0.012, 0.014, 0.015) + 0.02 * ramp(0.0, 0.3, 0.2 - on.y + 0.3 * lump.x), 0.0, 0.07 + 0.1 * ramp(-0.1, 0.4, lump.x));
	} else if (stuff == LIT_GLASS) {
		// With its light out one sees a curtain in it, and a room that is not quite dark.
		look = plain(vec3(0.05, 0.043, 0.034) * window_light(on, own.w) + 0.008, 0.0, 0.12);
		float mine = abs(own.w - LATE) < 0.5 ? lit_late : lit;
		shines = lamp_light * window_light(on, own.w) * mine * 1.5;
	} else if (stuff == LAMP) {
		// A strip of small lights behind a clear cover: it shines out of its face, and along it one hardly sees it.
		look = plain(vec3(0.4, 0.38, 0.34), 0.0, 0.25);
		float faces = clamp(dot(normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(n, 0.0)).xyz), VIEW), 0.0, 1.0);
		float rows = mix(0.8, 0.62 + 0.38 * smoothstep(0.5, 0.2, abs(fract(on.x / 0.055) - 0.5)), 1.0 - ramp(0.006, 0.02, pixel));
		shines = lamp_light * lit * LAMP_GLOWS * rows * (0.12 + 0.88 * smoothstep(0.0, 0.45, faces));
	} else if (stuff == CLOTH) {
		vec2 weave = on * 210.0;
		float threads = (sin(weave.x) * sin(weave.y)) * (1.0 - ramp(0.001, 0.004, pixel));
		look = plain(mix(vec3(0.085, 0.095, 0.078), vec3(0.24, 0.2, 0.145), step(0.5, own.y)) * (1.0 + 0.2 * threads + 0.7 * lump.x + 0.5 * broad.y), 0.0, 0.82);
		look.bump = 0.25 * fine.xy;
	} else if (stuff == BLACK) {
		look = plain(vec3(0.018, 0.018, 0.019) * (1.0 + 0.8 * lump.x), 0.0, 0.62);
	} else if (stuff == PAPER) {
		vec3 sheet = mix(vec3(0.33, 0.3, 0.235), vec3(0.44, 0.43, 0.395), own.y);
		look = plain(sheet * (1.0 + 0.2 * lump.x) * (1.0 - 0.25 * ramp(0.3, 0.0, on.y + 0.4 * lump.y)), 0.0, 0.9);
		look.tone = mix(look.tone, vec3(0.05, 0.055, 0.075), ink(on, own.y) * (1.0 - ramp(0.002, 0.012, pixel)));
	} else if (stuff == GRIP) {
		float touched = ramp(0.0, 0.3, lump.x + 0.4 * fine.y);
		look = plain(mix(vec3(0.6, 0.16, 0.018), vec3(0.33, 0.3, 0.27), touched * 0.7), 0.6 * touched, 0.46);
	} else if (stuff == CUT) {
		float end = step(0.8, abs(n.x));
		float r = length(on);
		float rings = 0.5 + 0.5 * sin(r * 520.0 + 6.0 * lump.x);
		vec3 wood = mix(vec3(0.33, 0.215, 0.115), vec3(0.42, 0.33, 0.22), own.y) * (0.82 + 0.22 * rings * (1.0 - ramp(0.001, 0.004, pixel))) * (1.0 + 0.6 * lump.y);
		look = plain(mix(vec3(0.06, 0.047, 0.036) * (1.0 + fine.x), wood * (1.0 - 0.6 * ramp(0.055, 0.075, r)), end), 0.0, 0.88);
	} else if (stuff == FLAG) {
		look = plain(mix(vec3(0.09, 0.105, 0.12), vec3(0.42, 0.39, 0.33), step(0.5, fract(floor(at.x * 0.8) * 0.37 + own.y))) * (1.0 + 0.3 * lump.x), 0.0, 0.85);
	} else if (stuff == PRINTED) {
		float grey = dot(look.tone, vec3(0.4, 0.45, 0.15));
		// One layer is as high as three fingers, and none is quite straight; each has set in its own time.
		float layer = (on.y + 0.045 * (textureLod(chance, vec2(on.x * 0.05 + own.y, on.y * 0.03), 3.0).x - 0.5)) / 0.034;
		float in_ = fract(layer) - 0.5;
		float seen = 1.0 - ramp(0.004, 0.017, pixel);
		float day = floor(on.y / 0.72 + 0.1 * broad.y);
		// Some were laid wider than others: the eye finds those, and not each of them.
		float wide = ramp(0.3, 0.7, textureLod(chance, vec2(on.x * 0.03, floor(layer) * 0.137 + own.y), 3.0).z);
		look.tone = vec3(1.0, 0.985, 0.95) * grey * (0.95 + 0.12 * wide + 0.26 * (cell_chance(vec2(day, own.y * 17.0)) - 0.5) + 0.4 * broad.x + 0.25 * lump.y);
		if (abs(n.y) < 0.5) {
			look.bump.y += (0.2 + 0.4 * wide) * in_ * seen;
			float joint = smoothstep(0.22, 0.5, abs(in_)) * seen * (0.45 + 0.55 * wide);
			look.tone *= 1.0 - 0.45 * joint;
			look.shade *= 1.0 - 0.5 * joint;
		}
		look.rough = 0.88;
		stone = 0.85;
	} else if (stuff == HULL || stuff == MARK) {
		float sooty = soot(at.xz, over) * ramp(-0.35, 0.25, lump.x + broad.y + 0.35);
		float worn = dot(look.tone, vec3(0.4, 0.45, 0.15)) / 0.167;
		// Of what was measured only the wear is wanted, not the small plates that it was on.
		vec3 coat = hull_coat(own.y) * (0.9 + 0.1 * worn);
		look.shade = mix(1.0, look.shade, 0.35);
		bool is_bare = own.y > 0.69 && own.y < 0.84;
		// Panels, some of them changed; between them a seam, and along it what holds them.
		// They stand, and each begins at its own height: laid in rows, one over the other's joint, they would be bricks.
		vec2 grid = on / PLATES;
		grid.y += 0.37 * floor(grid.x);
		// What was cast in one has no plates.
		coat *= 0.93 + 0.16 * (cell_chance(floor(grid) + floor(own.y * 9.0)) - 0.3) * (1.0 - own.z) + 0.25 * broad.x;
		vec2 to_seam = (0.5 - abs(fract(grid) - 0.5)) * PLATES;
		float seam = min(to_seam.x, to_seam.y);
		float near = (1.0 - ramp(0.008, 0.03, pixel)) * (1.0 - own.z);
		coat *= 1.0 - 0.6 * smoothstep(0.006 + pixel, 0.002, seam) * near;
		vec2 pin = vec2(fract((to_seam.x < to_seam.y ? on.y : on.x) / 0.075) - 0.5, (seam - 0.028) / 0.075);
		float head = smoothstep(0.1, 0.06, length(pin)) * (1.0 - ramp(0.003, 0.009, pixel)) * (1.0 - own.z);
		coat *= 1.0 - 0.35 * head;
		// It was hot once: soot and ash lie in long streaks the way the air went, thickest low down and toward what met it first.
		float streaks = texture(chance, vec2(on.x * 0.06 + own.y * 3.0, on.y * 0.22 + own.y)).x + 0.3 * texture(chance, vec2(on.x * 0.12, on.y * 0.8 + own.y)).z - 0.65;
		float hot = ramp(-0.05, 0.3, streaks + 0.2 * (1.0 - ramp(1.0, 5.5, over)) - 0.1);
		coat = mix(coat, coat * 0.5, 0.7 * hot);
		coat = mix(coat, coat * 0.4, 0.85 * sooty);
		look.metal = is_bare ? 0.6 : 0.1;
		look.rough = is_bare ? 0.52 : 0.64;
		if (is_bare) {
			// Never painted: the heat has left its own colours.
			coat *= mix(vec3(0.88, 0.94, 1.03), vec3(1.12, 0.98, 0.84), ramp(-0.25, 0.25, broad.y + 0.6 * lump.x));
			coat *= 1.35;
		}
		if (stuff == MARK) {
			float stays = ramp(-0.22, 0.02, 0.3 + 0.75 * lump.z + 0.6 * fine.y - 0.25 * hot);
			coat = mix(coat, vec3(0.028, 0.03, 0.034), 0.9 * stays);
		}
		// Where the paint has let go there is primer, and in that bare metal.
		float flakes = ramp(0.36, 0.44, 0.45 * lump.w + 0.8 * fine.x + 0.6 * broad.z + 0.1 * edge + 0.08 * head + 0.12 * smoothstep(0.06, 0.0, seam) * near) * (is_bare ? 0.0 : 1.0);
		coat = mix(coat, vec3(0.2, 0.195, 0.18), 0.8 * flakes);
		look.metal = mix(look.metal, 0.6, flakes);
		look.tone = coat;
		stone = 0.55;
	} else if (stuff == TILE) {
		// Six sides each, so that no joint runs on for the gas to follow; each has its own grey, chipped pale along its rim; some are gone, and what they were glued to is seen.
		const vec2 LIES = vec2(1.0, 1.7320508);
		vec2 where = on / 0.34;
		vec2 first = mod(where, LIES) - 0.5 * LIES;
		vec2 other = mod(where - 0.5 * LIES, LIES) - 0.5 * LIES;
		vec2 in_ = dot(first, first) < dot(other, other) ? first : other;
		vec2 cell = floor((where - in_) * 2.0 + 0.5);
		float rim = 0.5 - max(abs(in_.x), dot(abs(in_), vec2(0.5, 0.8660254)));
		float near = 1.0 - ramp(0.02, 0.09, pixel);
		float tile = cell_chance(cell + own.y * 23.0);
		float gone = step(0.965, cell_chance(cell.yx + own.y * 71.0));
		vec3 tone = vec3(0.034, 0.034, 0.036) * (0.7 + 0.8 * tile) * (1.0 + 0.7 * lump.x + 0.4 * fine.x);
		float ash = ramp(0.0, 0.3, texture(chance, vec2(on.x * 0.07, on.y * 0.3)).y - 0.56 + 0.3 * lump.y);
		tone = mix(tone, vec3(0.13, 0.126, 0.12), 0.5 * ash);
		tone *= 1.0 - 0.6 * soot(at.xz, over);
		float chip = ramp(0.0, 0.03, 0.02 - rim + 0.16 * lump.z + 0.12 * fine.z) * near;
		tone = mix(tone, vec3(0.27, 0.265, 0.25), 0.7 * chip);
		tone = mix(tone, vec3(0.21, 0.19, 0.155) * (0.8 + 0.6 * fine.y), gone);
		float gap = smoothstep(0.022 + pixel * 2.0, 0.006, rim) * near;
		tone *= 1.0 - 0.75 * gap;
		look = plain(tone, 0.0, 0.66 - 0.22 * tile * (1.0 - gone));
		look.bump = near * (normalize(in_ + 1e-4) * smoothstep(0.08, 0.02, rim) * mix(0.45, -0.6, gone) + 0.12 * (vec2(cell_chance(cell + 3.0), cell_chance(cell + 9.0)) - 0.5));
		stone = 0.2;
	} else if (stuff == COMPOSITE) {
		look = plain(mix(vec3(0.15, 0.158, 0.15), vec3(0.24, 0.24, 0.225), own.y) * (1.0 + 0.35 * broad.x + 0.3 * lump.x), 0.0, 0.6 + 0.2 * lump.y);
		// Its cloth shows where the skin is worn through.
		float bare = ramp(0.1, 0.25, 0.55 * edge * (fine.x + 0.6) + lump.z + 0.4 * fine.z - 0.12);
		look.tone = mix(look.tone, vec3(0.05, 0.052, 0.055), 0.7 * bare);
		look.bump = 0.12 * fine.xy;
		stone = 0.5;
	} else if (stuff == LINING) {
		look = plain(vec3(0.33, 0.32, 0.29) * (1.0 + 0.35 * broad.x + 0.3 * lump.x), 0.0, 0.58);
		vec2 to_seam = (0.5 - abs(fract(on / vec2(1.15, 0.8)) - 0.5)) * vec2(1.15, 0.8);
		float seam = min(to_seam.x, to_seam.y);
		look.tone *= 1.0 - 0.6 * smoothstep(0.012 + pixel, 0.004, seam);
		look.tone *= 1.0 - 0.2 * smoothstep(0.05, 0.02, seam);
		float grime = ramp(-0.1, 0.35, lump.y + 0.6 * fine.y - 0.5 * abs(over - 1.1));
		look.tone = mix(look.tone, vec3(0.1, 0.085, 0.065), 0.5 * grime);
		look.tone *= 0.7 + 0.3 * ramp(0.0, 0.5, over);
	} else if (stuff == DISPLAY) {
		look = plain(vec3(0.022, 0.027, 0.026), 0.0, 0.22 + 0.2 * ramp(-0.1, 0.3, lump.x));
		float sees = 1.0 - ramp(0.004, 0.02, pixel);
		float parts = mix(0.16, shown(on, own.y), sees);
		// A stripe down it is dead, and there it is only dark.
		parts *= 1.0 - step(abs(on.x - 0.1 - 0.4 * fract(own.y * 7.3)), 0.012);
		shines = vec3(0.62, 0.78, 0.66) * parts * 0.42 + vec3(0.004, 0.006, 0.005);
	} else if (stuff == CHARGE) {
		// Its own metres go from its foot up: ten short bars, as many lit as there is charge.
		float up = on.y / 0.16;
		float bar = step(0.28, fract(up * 10.0)) * step(0.008, on.x) * step(on.x, 0.062);
		bar = mix(bar, 0.55, ramp(0.002, 0.008, pixel));
		float has = step(floor(up * 10.0) + 0.5, own.y * 10.0);
		look = plain(vec3(0.03, 0.033, 0.032), 0.0, 0.3);
		shines = mix(vec3(0.95, 0.42, 0.1), vec3(0.5, 0.85, 0.6), step(0.25, own.y)) * bar * has * 0.75;
	} else {
		look = plain(mix(vec3(0.045, 0.031, 0.022), vec3(0.075, 0.05, 0.034), own.y) * (1.0 + 0.8 * lump.x + 0.6 * fine.x), 0.0, 0.8);
		look.bump = 0.7 * fine.zw;
	}

	float upright = 1.0 - ramp(0.25, 0.75, abs(n.y));
	bool is_glass = stuff == GLASS || stuff == LIT_GLASS || stuff == LAMP || stuff == PAPER || stuff == DISPLAY || stuff == CHARGE || stuff == LINING;
	if (!is_glass && stuff != INDOORS) {
		// Rain has run down from every edge and sill for years, in the same few places.
		vec2 falls = vec2(dot(at, u) * 1.7, at.y * 0.045 + own.y);
#ifdef FINE
		float runs = texture(chance, falls).x + 0.5 * texture(chance, falls * vec2(3.1, 1.0)).y - 0.72;
#else
		float runs = 1.4 * texture(chance, falls * vec2(1.7, 1.0)).x - 0.72;
#endif
		float streak = ramp(0.0, 0.3, runs) * upright * exp(-0.42 * under_edge) * reached;
		look.tone *= 1.0 - (0.5 * stone + 0.28 * steel) * streak;
		// And under steel that is fixed to a wall it is brown.
		vec2 bolt = vec2(floor(dot(at, u) / 1.15), floor(at.y / 2.3 + 0.5 * cell_chance(vec2(floor(dot(at, u) / 1.15), 3.0))));
		float has = step(0.8, cell_chance(bolt + own.y * 13.0));
		float aside = (fract(dot(at, u) / 1.15) - 0.25 - 0.5 * cell_chance(bolt.yx)) * 1.15 + 0.05 * lump.y;
		float drop = 1.0 - fract(at.y / 2.3 + 0.5 * cell_chance(vec2(bolt.x, 3.0)));
		float run = has * smoothstep(0.045, 0.0, abs(aside)) * smoothstep(0.0, 0.03, drop) * exp(-2.6 * drop) * upright * stone;
		look.tone = mix(look.tone, vec3(0.16, 0.068, 0.028), 0.6 * run);
		// Rust on what is steel, where water stays.
		float rusty = steel * ramp(0.1, 0.42, lump.z + 0.6 * fine.z + 0.35 * (1.0 - ramp(0.0, 0.5, over)) - 0.05) * (0.35 + 0.65 * reached);
		look.tone = mix(look.tone, vec3(0.13, 0.052, 0.022) * (1.0 + 0.8 * fine.y), rusty);
		look.metal *= 1.0 - rusty;
		look.rough = mix(look.rough, 0.85, rusty);
		// An edge of stone is knocked pale, and one of wood too.
		look.tone *= 1.0 + 0.4 * edge * ramp(-0.2, 0.3, fine.x) * (1.0 - steel);
		// Earth that drops have thrown up.
		if (stuff != SLAB) {
			float splashed = (1.0 - ramp(0.0, 0.42, over + 0.35 * lump.y + 0.2 * fine.x)) * reached;
			look.tone = mix(look.tone, vec3(0.095, 0.073, 0.048), 0.62 * splashed);
			look.rough = mix(look.rough, 0.95, splashed);
			look.metal *= 1.0 - splashed;
		}
		// Moss where it stays wet: on the north side, low down, on ledges, and on roofs from their lower ends.
		float grows = 0.62 * n.z + 0.3 * n.y * (stuff == SHEET ? 0.15 : 1.0) - 0.32 * ramp(0.0, 2.6, stuff == SHEET ? under_edge * 0.0 + 1.3 : over) + 1.15 * lump.w + 0.9 * broad.z + 0.35 * fine.w;
		grows = ramp(stuff == SHEET ? 0.42 : 0.28, stuff == SHEET ? 0.8 : 0.62, grows) * reached * (stuff == FLAG || stuff == CLOTH || stuff == GRIP || stuff == BRIGHT || stuff == BLACK || stuff == MARK ? 0.0 : stuff == SLAB ? 0.35 : stuff == HULL ? 0.5 : 1.0) * (1.0 - 0.6 * own.z);
		if (grows > 0.01) {
#ifdef FINE
			vec2 where = abs(n.y) > 0.6 ? at.xz : vec2(dot(at, u), at.y);
			Look moss = measured(MOSS, where / 1.9, on_right / 1.9, on_down / 1.9, 1.6);
#else
			Look moss = plain(vec3(0.085, 0.1, 0.03) * (1.0 + fine.x), 0.0, 0.95);
#endif
			look.tone = mix(look.tone, moss.tone * 0.85, (stuff == SHEET ? 0.5 : 0.85) * grows);
			look.rough = mix(look.rough, 0.95, grows);
			look.bump = mix(look.bump, moss.bump, grows);
			look.metal *= 1.0 - grows;
		}
	}

	// Water: what is wet is darker and shines, and on a slab it stands where that is low.
	if (damp > 0.01 && stuff != LIT_GLASS && stuff != LAMP && stuff != LINING) {
		float soaks = stuff == GLASS || look.metal > 0.5 ? 0.12 : stuff == SLAB ? 0.3 : 0.42;
		look.tone *= 1.0 - soaks * damp;
		look.rough = mix(look.rough, max(look.rough * 0.45, stuff == SLAB ? 0.55 : 0.16), damp * (0.55 + 0.6 * lump.y + 0.2));
	}
	float pool = 0.0;
	if (stuff == SLAB) {
		float low_ = broad.y * 1.7 + 0.75 * lump.x + 0.07 * fine.x - 0.12 * (look.height - 0.5);
		// First it is only dark, then it is full, and last it stands over all but the highest.
		float stands = low_ - 0.74 + 0.68 * damp;
		look.tone *= 1.0 - 0.12 * ramp(-0.2, 0.05, stands) * ramp(0.05, 0.3, damp);
		look.rough = mix(look.rough, 0.42, ramp(-0.12, 0.05, stands) * ramp(0.05, 0.3, damp));
		pool = ramp(0.0, 0.16, stands) * ramp(0.05, 0.3, damp) * ramp(0.9, 0.99, n.y);
		// It is brown from what it stands on, and a skin of dust keeps it from being a mirror.
		look.tone = mix(look.tone, look.tone * 0.72 + vec3(0.007, 0.006, 0.004), pool);
		look.rough = mix(look.rough, mix(0.34, 0.08, raining), pool);
		specular = mix(specular, mix(0.1, 0.34, raining), pool);
		look.bump *= 1.0 - pool;
		look.shade = mix(look.shade, 1.0, pool);
		// Rings where drops fall.
		if (raining > 0.0 && from_here < 20.0) {
			vec2 place = at.xz * 3.1;
			vec2 cell = floor(place);
			float clock = TIME * 1.6 + 11.0 * cell_chance(cell);
			vec2 off = fract(place) - 0.3 - 0.4 * vec2(cell_chance(cell + floor(clock)), cell_chance(cell.yx + floor(clock)));
			float away = length(off);
			float age = fract(clock);
			look.bump += raining * 0.3 * pool * (1.0 - ramp(9.0, 20.0, from_here)) * off / max(away, 0.02) * sin(46.0 * (away - 0.4 * age)) * smoothstep(0.09, 0.0, abs(away - 0.4 * age)) * (1.0 - age);
		}
	}

	float bumps = 1.0 - ramp(18.0, 70.0, from_here);
	vec3 leans = normalize(n + (u * look.bump.x + v * look.bump.y) * bumps);
	ALBEDO = max(look.tone, vec3(0.0));
	// The engine lets steel in a dark place mirror a sky that it cannot see.
	METALLIC = clamp(look.metal, 0.0, 1.0) * mix(0.3, 1.0, ramp(0.0, 0.55, open));
	ROUGHNESS = clamp(look.rough, 0.04, 1.0);
	SPECULAR = specular;
	NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(leans, 0.0)).xyz);
	// Under a roof a wall has light from the ground outside; a ceiling and a floor have less of it.
	AO = clamp(look.shade * mix(mix(mix(0.3, 0.2, lit), mix(0.52, 0.36, lit), upright), 1.0, open), 0.0, 1.0);
	AO_LIGHT_AFFECT = 0.12;
	// What of the lamps' light comes round the corners, and back from walls and ground.
	EMISSION = shines + ALBEDO * (1.0 - 0.8 * look.metal) * lamp_light * lies.g * lies.g * lit * 2.2 * look.shade;
}

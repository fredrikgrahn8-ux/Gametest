// The highland place's ground (client/PlaceGround.cs gives the values): six measured surfaces, that follow the slope, the hollows and chance, each
// laid over the next by its own height, so that stones stick up out of earth and grass creeps in between gravel. At each point the two that
// weigh the most are drawn and no more, for each asks for the graphics card twice. Lengths are in metres, and all follows the world and not the form.

#include "highland.gdshaderinc"

// One picture a surface, in the order below: colour with height, and normal's x and y with roughness and how open it is.
uniform sampler2DArray colours : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray forms : filter_linear_mipmap_anisotropic, repeat_enable;
// 1 where the form itself says nothing of the ground it lies on, as the earth that has gathered on a thing's feet: then it is earth.
uniform float only_earth = 0.0;
// What stands on the ground and keeps the light of the sky away: the place along x and z, how far out it stands, and how much. And the silo:
// its middle along x and z, and its own direction x along those two.
const int STANDING = 4;
uniform vec4 standing[STANDING];
uniform vec4 silo = vec4(0.0, 0.0, 1.0, 0.0);
uniform float silo_shades = 0.0;
// HighlandTraces' map of what is too small for the marks' own, a square round the silo this far out: how deep feet and what was dragged have pressed, and soot.
uniform sampler2D traces : filter_linear, repeat_disable;
const float TRACES_METRES = 8.0;

const float GRANITE = 4.0;
// The mean of each picture's colour, in its own order, as the light sees it.
const vec3 MEAN[6] = vec3[6](vec3(0.205, 0.165, 0.082), vec3(0.088, 0.082, 0.04), vec3(0.125, 0.092, 0.062), vec3(0.175, 0.163, 0.144), vec3(0.19, 0.183, 0.168), vec3(0.215, 0.108, 0.068));

varying vec3 at;
varying vec3 up;
// How much of a hollow it is, how open to the sky, how much of the red rock is bare, and how much of its gravel lies there. As every varying, it leaves its own ends a
// little at a form's edge, where the edges are smoothed: whatever is a weight or a colour is held to them again.
varying vec4 traits_;
varying vec4 broad_; // chance in lumps of a hundred metres
varying float sun_seen; // how much of the sun comes past the ground's own hills

#ifdef LAND
// How many times as steep as it is the ground is taken to be when it is asked what grows there (LandGround has the same); and beyond the rules' ground, where it is steep enough by itself.
#ifdef TERRAIN
const float STEEPER = 2.6;
#else
const float STEEPER = 1.3;
#endif
// The rules' ground, point by point: LandGround's traits, and how much it rises along x and z.
uniform sampler2D land_traits : filter_linear_mipmap, repeat_disable;
uniform sampler2D land_slopes : filter_linear_mipmap, repeat_disable;
#endif

#ifdef TERRAIN
#include "land_terrain.gdshaderinc"
#else
void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	up = normalize(mat3(MODEL_MATRIX) * NORMAL);
	traits_ = mix(COLOR, vec4(0.5, 1.0, 0.0, 0.0), only_earth);
	// The fields' third smaller copy: what is finer than a vertex is would be drawn in straight lines from one to the next.
	broad_ = textureLod(chance, at.xz / 211.0, 3.0);
}
#endif

// Puts a surface in its place among the two that weigh the most: its weight, its number, its repeats in a metre, and how much its bumps turn the light.
void consider(vec4 one, inout vec4 first, inout vec4 second) {
	if (one.x > first.x) {
		second = first;
		first = one;
	} else if (one.x > second.x) {
		second = one;
	}
}

// Where on its picture a surface is read, and how far that goes over a pixel to the right and down. Rock on a steep side is laid against that side, everything else on
// the ground. How far it goes is reckoned from the place and not asked of what is read: the next pixel may read another surface, and black points would stand in rows
// where they change places.
struct Laid {
	vec3 where;
	vec2 right;
	vec2 down;
};

Laid laid(vec4 one, vec3 facing, vec2 bent, vec4 bent_by, vec3 right, vec3 down) {
	Laid here = Laid(vec3(bent * one.z, one.y), bent_by.xy * one.z, bent_by.zw * one.z);
	if ((one.y >= GRANITE || only_earth > 0.5) && facing.y < 0.8) {
		if (abs(facing.x) > abs(facing.z)) {
			here = Laid(vec3(vec2(at.z, -at.y) * one.z, one.y), vec2(right.z, -right.y) * one.z, vec2(down.z, -down.y) * one.z);
		} else {
			here = Laid(vec3(vec2(at.x, -at.y) * one.z, one.y), vec2(right.x, -right.y) * one.z, vec2(down.x, -down.y) * one.z);
		}
	}
	return here;
}

#ifdef LAND
#include "land_weather.gdshaderinc"
#endif

void light() {
	// As the engine's own, without gloss: nothing here shines. And the sun stands behind the ground's own hills at last.
	float falls = max(dot(NORMAL, LIGHT), 0.0) * ATTENUATION;
	// The sun has lost to clouds and hills what they take where one looks, and sun_over has given it that again. The light that the land gives back (LandLight.fill, the one without any gloss) falls on Terrain3D's
	// ground too, and has lost nothing.
	float share = LIGHT_IS_DIRECTIONAL ? max(sun_seen, 0.0) * (SPECULAR_AMOUNT > 0.0 ? 1.0 : sun_here) : 1.0;
	DIFFUSE_LIGHT += falls * LIGHT_COLOR / PI * share;
#ifdef LAND
	// What is dry has no gloss, and asks for none.
	if (ROUGHNESS <= 0.95) {
		SPECULAR_LIGHT += gloss(NORMAL, normalize(LIGHT + VIEW), ROUGHNESS, SPECULAR_AMOUNT) * falls * LIGHT_COLOR * share;
	}
#endif
}

void fragment() {
#ifdef TERRAIN
	vec2 grid = land_at(at.xz);
	vec2 rises = texture(land_slopes, grid).rg;
	vec3 facing = normalize(vec3(-rises.x, 1.0, -rises.y));
	vec4 traits = texture(land_traits, grid);
#else
	vec3 facing = normalize(up);
	vec4 traits = clamp(traits_, 0.0, 1.0);
#endif
	vec4 broad = clamp(broad_, 0.0, 1.0);
	vec4 lump = texture(chance, (mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * at.xz) / 23.0) - 0.5;
	vec4 fine = texture(chance, (mat2(vec2(0.28, 0.96), vec2(-0.96, 0.28)) * at.xz) / 4.7) - 0.5;
	// And finer still, down to a hand's breadth: so that no border between two surfaces is a line.
	float from_here = length(VERTEX);
	vec2 finer_right = dFdx(at.zx) / 1.13;
	vec2 finer_down = dFdy(at.zx) / 1.13;
	if (from_here < 60.0) {
		fine += 0.55 * (1.0 - ramp(40.0, 60.0, from_here)) * (textureGrad(chance, at.zx / 1.13, finer_right, finer_down) - 0.5);
	}
	// On the mountains their repeats are narrower than a pixel is long, and would be drawn there as level lines.
	lump *= 1.0 - ramp(300.0, 900.0, from_here);
	fine *= 1.0 - ramp(150.0, 500.0, from_here);
	float hollow = traits.r * 2.0 - 1.0;
#ifdef LAND
	float steep = 1.0 - normalize(vec3(facing.x * STEEPER, facing.y, facing.z * STEEPER)).y;
#else
	float steep = 1.0 - facing.y;
#endif
	float scree = traits.a;
	// What has happened here. The wheels have pressed the ground down: its border leans, by how fast that changes over a pixel.
	// All that is asked of the neighbouring pixels is asked before any branch: within one a graphics card may answer with anything.
	vec2 by = at.xz - stead;
	vec4 mark = vec4(0.0);
	// Beyond the map nothing has happened: else its outermost points would be drawn out to the horizon.
	if (max(abs(by.x), abs(by.y)) < MARKS_METRES - 0.2) {
		mark = textureLod(marks, by / (2.0 * MARKS_METRES) + 0.5, 0.0) * marked * stead_there;
		mark.g *= burnt_here;
	}
#ifdef LAND
	vec2 from_place = at.xz - place_at.xy;
	if (max(abs(from_place.x), abs(from_place.y)) < MARKS_METRES - 0.2) {
		mark = max(mark, textureLod(place_marks, from_place / (2.0 * MARKS_METRES) + 0.5, 0.0) * marked * place_at.z);
	}
#endif
	vec3 right = dFdx(at);
	vec3 down = dFdy(at);
	vec2 slopes = vec2(dFdx(mark.r), dFdy(mark.r));
#ifdef LAND
	float beyond = marked * (1.0 - only_earth);
#else
	float beyond = step(MARKS_METRES - 0.2, max(abs(by.x), abs(by.y))) * marked * (1.0 - only_earth);
#endif
	mark.r += beyond * way_worn(at.xz, min(length(right) + length(down), 3.0)) * (0.3 + 0.8 * broad.y);
#ifdef LAND
	vec4 scar = texture(scars, land_at(at.xz)) * (1.0 - only_earth);
#endif
	vec3 pressed = vec3(0.0);
	if (mark.r > 0.01 && only_earth < 0.5) {
		float area = right.x * down.z - right.z * down.x;
		pressed = 0.075 * clamp(vec3(slopes.x * down.z - slopes.y * right.z, 0.0, slopes.y * right.x - slopes.x * down.x) / (abs(area) + 1e-6) * sign(area), vec3(-5.0), vec3(5.0));
	}
#ifdef LAND
	// LandHappened has the same: grass has not come back there.
	mark.r = max(mark.r, max(0.95 * scar.r, 0.7 * scar.g));
	float left_alone = (1.0 - only_earth) * (1.0 - ramp(0.1, 0.5, mark.r));
	vec2 row_here = combs_lie(at.xz);
	vec2 combs = combs_here(row_here, vec2(0.0)) * left_alone;
	mark.r = max(mark.r, max(0.8 * combs.y, 0.3 * combs.x));
#endif
	float worn = mark.r + 0.35 * lump.z * step(0.02, mark.r);
	float trodden = 0.0;
	if (max(abs(by.x), abs(by.y)) < TRACES_METRES && only_earth < 0.5) {
		vec2 there = by / (2.0 * TRACES_METRES) + 0.5;
		vec2 trace = textureLod(traces, there, 0.0).rg * marked * burnt_here;
		const float aside = 0.02;
		vec2 sides = vec2(textureLod(traces, there + vec2(aside, 0.0) / (2.0 * TRACES_METRES), 0.0).r, textureLod(traces, there + vec2(0.0, aside) / (2.0 * TRACES_METRES), 0.0).r) * marked * burnt_here;
		trodden = trace.r;
		pressed += 0.03 * vec3(sides.x - trace.r, 0.0, sides.y - trace.r) / aside;
		mark.g = max(mark.g, trace.g);
	}
	// What the wind takes hold of loses its grass, and wet gathers in the hollows.
	// A test holds each number from here to the last weight to those in HighlandCover.cs.
	float bare = lump.x + 0.75 * fine.x + 0.9 * (broad.x - 0.5) - 0.9 * hollow;
	float knolls = ramp(0.27, 0.42, lump.w);
#ifdef LAND
	// On even ground a knoll's worth of rock is a grey stain a metre wide, and nothing that rises.
	knolls *= ramp(0.02, 0.1, steep);
#endif
	vec4 first = vec4(0.62 - 1.7 * steep + 0.4 * fine.w - 0.7 * scree, 0.0, 0.42, 1.1);
	vec4 second = vec4(-1.0, 0.0, 0.42, 1.0);
	consider(vec4(0.36 + 1.6 * min(hollow, 0.3) + lump.y + 0.7 * lump.z + 0.7 * fine.y + 1.0 * (broad.y - 0.5) - 4.5 * steep - 1.5 * traits.b - 1.2 * worn + 0.3 * mark.b - 1.1 * scree, 1.0, 0.45, 1.1), first, second);
	consider(vec4(0.2 + 1.15 * bare + 1.15 * worn + 1.5 * mark.g + 1.2 * ramp(0.04, 0.16, steep) - 0.5 * ramp(0.16, 0.3, steep) + 0.35 * scree, 2.0, 0.62, 0.9), first, second);
	consider(vec4(0.0 + 1.5 * bare + 0.25 * worn - 0.5 * mark.b + 0.5 * lump.z + 0.7 * fine.z + 0.8 * ramp(0.06, 0.18, steep) + 0.9 * scree, 3.0, 0.74, 0.95), first, second);
	consider(vec4(-0.1 + 3.4 * ramp(0.16, 0.42, steep) + 1.1 * knolls + 0.4 * bare - 4.0 * traits.b - 2.0 * worn, 4.0, 0.27, 1.5), first, second);
	consider(vec4((traits.b - 0.22) * 6.0 + lump.x, 5.0, 0.26, 1.2), first, second);
	if (only_earth > 0.5) {
		first = vec4(3.0, 2.0, 0.62, 0.9);
	}

	// The rows of a picture's repeats are bent a little, so that none runs straight.
	vec2 bent = at.xz + 3.0 * broad_.wz;
	vec4 bent_by = vec4(dFdx(bent), dFdy(bent));
	Laid here = laid(first, facing, bent, bent_by, right, down);
	vec4 colour = textureGrad(colours, here.where, here.right, here.down);
	vec4 form = textureGrad(forms, here.where, here.right, here.down);
	float bumps = first.w;
	float ahead = first.x - second.x;
	float share = 0.0;
	// Farther off the pictures' own heights are lost, and one goes over into the other more slowly instead.
	float goes_over = mix(0.12, 0.3, ramp(6.0, 45.0, from_here));
#ifdef LAND
	// And never faster than over a pixel, or their border is a flight of steps.
	goes_over = max(goes_over, 0.6 * min(fwidth(ahead), 1.0));
#endif
	if (ahead < goes_over + mix(0.23, 0.08, ramp(6.0, 45.0, from_here))) {
		Laid there = laid(second, facing, bent, bent_by, right, down);
		vec4 other = textureGrad(colours, there.where, there.right, there.down);
		// Where they weigh the same both are seen, each as high as it is; so that nothing jumps where they change places.
		share = ramp(-goes_over, goes_over, (other.a - colour.a) * 0.5 - ahead);
		// Farther off than this its bumps are smaller than a pixel.
		if (share > 0.0 && from_here < 60.0) {
			form = mix(form, textureGrad(forms, there.where, there.right, there.down), share * (1.0 - ramp(40.0, 60.0, from_here)));
		}
		colour = mix(colour, other, share);
		bumps = mix(bumps, second.w, share);
	}

	// Where a picture's repeats would be seen many at once, most of what differs within it is taken away, and what is left is chance's.
	vec3 mean = mix(MEAN[int(first.y)], MEAN[int(max(second.y, 0.0))], share);
	colour.rgb = mix(colour.rgb, mean, 0.65 * ramp(14.0, 60.0, from_here) * (1.0 - ramp(3.5, 4.5, first.y)));
#ifdef LAND
	// Close by the smallest stones are one bed of gravel, and not each a light or a dark point: what stands on it is to be seen first.
	float small = 1.0 - ramp(0.4, 1.0, abs(mix(first.y, max(second.y, 0.0), share) - 3.0));
	colour.rgb = mix(colour.rgb, mean, 0.42 * small);
	bumps *= 1.0 - 0.3 * small;
#endif
	if (from_here > 350.0) {
		// So far away a stone is less than a pixel. The mountains get their crags from the granite's bumps instead, as large as crags are.
		float far_ = ramp(350.0, 900.0, from_here);
		vec4 crags = textureGrad(forms, vec3(at.xz / 410.0, GRANITE), right.xz / 410.0, down.xz / 410.0) * 0.5 + textureGrad(forms, vec3(at.zx / 1130.0, GRANITE), right.zx / 1130.0, down.zx / 1130.0) * 0.5;
#ifdef LAND
		// On a steep side that would be drawn out into upright streaks: there they are laid against the side itself.
		float upright_ = ramp(0.1, 0.26, 1.0 - facing.y);
		if (upright_ > 0.0) {
			bool east = abs(facing.x) > abs(facing.z);
			vec2 on = east ? at.zy : at.xy;
			vec2 on_right = east ? right.zy : right.xy;
			vec2 on_down = east ? down.zy : down.xy;
			crags = mix(crags, textureGrad(forms, vec3(on / 370.0, GRANITE), on_right / 370.0, on_down / 370.0) * 0.55 + textureGrad(forms, vec3(on.yx / 940.0, GRANITE), on_right.yx / 940.0, on_down.yx / 940.0) * 0.45, upright_);
		}
#endif
		form = mix(form, vec4(crags.rg, 0.95, crags.a), far_);
		bumps = mix(bumps, 3.2 * ramp(0.02, 0.2, steep) + 0.6, far_);
	}

	// Dust and lichen of the steppe's own colour lie on all of it, and from afar it is one land and not patches.
	float stony = 1.0 - ramp(0.4, 0.6, abs(mix(first.y, max(second.y, 0.0), share) - 3.0));
	colour.rgb = mix(colour.rgb, dot(colour.rgb, vec3(0.4, 0.45, 0.15)) * vec3(1.13, 0.98, 0.76), 0.55 * stony) * (1.0 - 0.1 * stony);
	colour.rgb = mix(colour.rgb, vec3(0.165, 0.138, 0.083), 0.3 * ramp(25.0, 160.0, from_here));
	colour.rgb = mix(colour.rgb, grown_here(colour.rgb), mix(step(first.y, 1.5), step(second.y, 1.5), share) * (1.0 - only_earth));
	ALBEDO = colour.rgb * (0.7 + 0.6 * broad.z) * (1.0 + 0.45 * lump.w);
	// The red rock is dusty, and what has come down from it is dust and gravel of its own colour among the grey.
	float reddish = max(mix(step(4.5, first.y), step(4.5, second.y), share), 0.8 * scree * mix(step(1.5, first.y), step(1.5, second.y), share));
	ALBEDO = mix(ALBEDO, dot(ALBEDO, vec3(0.4, 0.4, 0.2)) * vec3(1.36, 0.86, 0.58), 0.62 * reddish);
#ifdef LAND
#ifdef TERRAIN
#else
	if (at.y > 90.0 && from_here > 350.0) {
		// The mountains are slabs of the crust, tipped to one side (LandBeyond has the way and how much): in their cliffs the layers are seen, and all of them lean alike.
		const vec2 TO_GIANT = vec2(-0.62932, 0.777146);
		float layer = at.y + 0.6 * dot(at.xz, TO_GIANT);
		float on = dot(at.xz, vec2(-TO_GIANT.y, TO_GIANT.x)) / 6100.0;
		float laid_down = textureLod(chance, vec2(layer / 730.0, on), clamp(log2(from_here * 0.00035), 0.0, 4.0)).x + 0.6 * textureLod(chance, vec2(layer / 190.0, on * 2.3), clamp(log2(from_here * 0.0013), 0.0, 4.0)).y - 0.8;
		ALBEDO *= 1.0 + 1.7 * laid_down * ramp(350.0, 700.0, from_here) * ramp(90.0, 260.0, at.y) * ramp(0.1, 0.4, steep);
	}
#endif
#endif
	// From afar grass is seen as the wind has laid it: in streaks, and lighter where a gust is just now.
	float grassy = (1.0 - ramp(1.0, 1.5, mix(first.y, max(second.y, 0.0), share))) * ramp(5.0, 26.0, from_here);
	if (grassy > 0.0) {
		// Two sizes of streaks, the larger for what is far: the smaller would be seen there to repeat.
		float large = step(280.0, from_here);
		vec2 laid_by = vec2(dot(at.xz, WIND) / 83.0, dot(at.xz, vec2(-WIND.y, WIND.x)) / 9.0) / mix(1.0, 13.0, large);
		float seen = mix(1.0 - ramp(120.0, 280.0, from_here), ramp(280.0, 600.0, from_here) * (1.0 - ramp(1100.0, 2600.0, from_here)) * 0.7, large);
		float streak = textureLod(chance, laid_by, mix(clamp(log2(from_here * 0.012), 0.0, 5.0), clamp(log2(from_here * 0.004) + 1.0, 1.0, 5.0), large)).y - 0.5;
		float gusty = from_here < 450.0 ? 0.5 * (1.0 - ramp(150.0, 450.0, from_here)) * (gust_over(at.xz) - 0.6) : 0.0;
		ALBEDO *= 1.0 + grassy * (0.45 * seen * streak + gusty);
	}
#ifdef LAND
	float glassy = 0.0;
	{
		float by_eye = 1.0 - ramp(20.0, 70.0, from_here);
		// The rim: rock that the blow has broken and bleached, the paler the more of it there is.
		float broken = scar.r + 0.6 * fine.x + 0.35 * lump.y;
		float pale = 0.0;
		if (broken > 0.2) {
			pale = ramp(0.2, 0.5, broken);
			ALBEDO = mix(ALBEDO, dot(colour.rgb, vec3(0.35, 0.45, 0.2)) * vec3(1.62, 1.52, 1.42) + vec3(0.045, 0.04, 0.037), 0.82 * pale);
		}
		// The glass: black, with a green edge, in splashes and beads. From afar it is a dark dust among the pale.
		if (scar.g > 0.02) {
			vec4 beads = textureLod(chance, mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * at.xz * 0.27, clamp(log2(from_here * 0.024), 0.0, 5.0)) - 0.5;
			glassy = ramp(0.0, 0.1, 0.55 * scar.g + 0.4 * fine.z + 0.9 * beads.y + 0.4 * lump.z + 0.5 * (colour.a - 0.5) - 0.6) * ramp(0.02, 0.2, scar.g);
			ALBEDO = mix(ALBEDO, mix(vec3(0.011, 0.012, 0.012), vec3(0.028, 0.035, 0.031), ramp(0.1, 0.5, colour.a + beads.x)), glassy * mix(0.55, 0.94, by_eye));
		}
		// Rows of wind combs: dark with what falls from them, and behind each the dust that they let go, pale and level.
		float rocky = mix(step(3.5, first.y), step(3.5, second.y), share);
		// What falls from them and what they let go ends in tongues and grains, and not in a line.
		combs = combs_here(row_here, 7.0 * fine.xz) * left_alone;
		// Far off a row is narrower than a pixel is long, and is only a darker land.
		combs *= mix(0.3, 1.0, 1.0 - ramp(150.0, 420.0, from_here));
		float strewn = 0.5 + 0.9 * (colour.a - 0.5) + 0.8 * fine.z;
		// No border is narrower than a pixel: it would be a flight of steps, and move when one walks.
		float fallen = combs.x * (0.6 + strewn) + 0.7 * fine.w - 0.1;
		float dust = combs.y * (0.6 + strewn);
		float fallen_edge = 0.5 * min(fwidth(fallen), 1.0);
		float dust_edge = 0.5 * min(fwidth(dust), 1.0);
		float bed_edge = 0.8 * min(fwidth(fine.y), 0.6);
		ALBEDO = mix(ALBEDO, vec3(0.05, 0.03, 0.037) * (0.6 + 0.9 * colour.a), 0.85 * (1.0 - rocky) * mix(combs.x, ramp(0.3 - fallen_edge, 0.8 + fallen_edge, fallen), 1.0 - ramp(100.0, 300.0, from_here)));
		ALBEDO = mix(ALBEDO, dot(colour.rgb, vec3(0.4, 0.45, 0.15)) * vec3(1.3, 1.12, 0.88) + vec3(0.05, 0.042, 0.03), 0.75 * (1.0 - rocky) * mix(combs.y, ramp(0.2 - dust_edge, 0.8 + dust_edge, dust), 1.0 - ramp(100.0, 300.0, from_here)));
		// Beds in the wet: the moss is wine-dark there, and pale threads run through it.
		// Where it gets drier they end in tufts, and at last in single plants.
		if (scar.b > 0.02) {
			float bed = ramp(-0.1 - bed_edge, 0.3 + bed_edge, scar.b - 0.42 + 1.6 * fine.y + 0.3 * lump.w) * ramp(0.02, 0.12, scar.b);
			ALBEDO = mix(ALBEDO, dot(ALBEDO, vec3(0.4, 0.45, 0.15)) * vec3(1.16, 0.84, 0.8) * (1.0 + 1.3 * fine.x), 0.6 * bed);
			// In the rain what lives there opens: a rust-red film over the moss, which is seen as far as the rain lets one see.
			if (wet > 0.0) {
				ALBEDO = mix(ALBEDO, vec3(0.27, 0.085, 0.034) * (0.35 + 1.3 * colour.a) * (1.0 + fine.x), 0.62 * wet * bed);
			}
			if (bed > 0.02 && from_here < 18.0) {
				float thread = abs(textureLod(chance, at.xz * 0.83 + 0.05 * fine.xy, 0.0).z - 0.5);
				ALBEDO = mix(ALBEDO, vec3(0.2, 0.17, 0.15), 0.62 * bed * (1.0 - ramp(0.006, 0.02, thread)) * (1.0 - ramp(9.0, 18.0, from_here)));
			}
		}
		// Veins: a dark core with a crust that has bloomed out of it, lilac and dull green.
		if (scar.a > 0.02) {
			float vein = scar.a + 0.55 * fine.w + 0.4 * fine.x;
			vec3 bloom = mix(vec3(0.215, 0.165, 0.21), vec3(0.14, 0.19, 0.15), smoothstep(-0.06, 0.1, lump.x + 0.3 * fine.y));
			ALBEDO = mix(ALBEDO, bloom * (0.75 + 0.6 * colour.a), 0.8 * ramp(0.3, 0.55, vein));
			ALBEDO = mix(ALBEDO, vec3(0.05, 0.036, 0.042), 0.85 * ramp(0.72, 0.9, vein));
		}
		// Lichen on all that is stone: in round patches that have grown into each other, paler where they are growing.
		float stone_ = ramp(2.5, 3.0, mix(first.y, max(second.y, 0.0), share));
		if (stone_ > 0.0) {
			vec4 spots = textureLod(chance, at.xz / 2.3 + 0.4, clamp(log2(from_here * 0.05), 0.0, 5.0)) - 0.5;
			float grows = spots.x + 0.45 * fine.y + 0.35 * lump.w;
			vec3 lichen = lichen_here(at.xz, 0.5 + spots.w) * (1.0 + 0.9 * fine.z) * (1.0 + 0.3 * wet * (1.0 - ramp(6.0, 14.0, from_here)));
			ALBEDO = mix(ALBEDO, lichen * (1.0 + 0.45 * (1.0 - ramp(0.0, 0.05, abs(grows - 0.15)))), mix(0.5, 0.66, ramp(4.0, 30.0, from_here)) * mix(1.0, 0.2, ramp(150.0, 800.0, from_here)) * stone_ * ramp(0.1, 0.17, grows) * (1.0 - glassy) * (1.0 - 0.6 * pale));
		}
	}
#endif
	// Trodden earth is packed: darker, and its lumps are pressed flat. Where a torch has been it is black, with grains of slag that shine a little.
#ifdef LAND
	// Nobody has trodden the craters, nor behind the combs.
	worn *= 1.0 - max(max(scar.r, scar.g), max(combs.x, combs.y));
#endif
	ALBEDO *= 1.0 - 0.3 * clamp(max(worn, 1.3 * trodden), 0.0, 1.0);
	bumps *= 1.0 - 0.45 * clamp(worn + trodden, 0.0, 1.0);
	if (mark.g > 0.01) {
		vec4 grain = textureLod(chance, at.xz * 1.9, 0.0);
		float black = ramp(0.15, 0.75, mark.g + 0.8 * (grain.x - 0.5) + 0.5 * lump.y);
		// Drops and crusts in the form of small stones, and thickest in the middle.
		float slag = ramp(0.62, 0.74, textureGrad(colours, vec3(at.zx * 1.55, 3.0), right.zx * 1.55, down.zx * 1.55).a + 0.25 * mark.g - 0.12) * ramp(0.1, 0.3, mark.g);
		ALBEDO = mix(ALBEDO, mix(vec3(0.014, 0.0125, 0.011), vec3(0.05, 0.047, 0.046), slag), max(0.92 * black, slag));
	}
#ifdef LAND
	// Crawlers have gone here for years: across each track lie the bars of their belts, pressed in, and half washed away again.
	if (from_here < 26.0 && beyond > 0.0) {
		float belt = way_worn(at.xz, 0.02) * ramp(0.02, 0.35, mark.r) * ramp(-0.2, 0.12, lump.y + 0.6 * fine.x) * (1.0 - ramp(10.0, 26.0, from_here));
		float turns = at.x * 19.6 + 0.8 * fine.y;
		ALBEDO *= 1.0 - 0.3 * belt * smoothstep(-0.2, 0.5, sin(turns));
		pressed.x += 0.42 * belt * cos(turns);
	}
#endif
	vec2 turned = (form.rg * 2.0 - 1.0) * bumps;
	vec3 leans = facing + vec3(turned.x, 0.0, -turned.y) + pressed;
	NORMAL = normalize((VIEW_MATRIX * vec4(leans, 0.0)).xyz);
	ROUGHNESS = 1.0;
	SPECULAR = 0.15;
#ifdef LAND
	ROUGHNESS = mix(1.0, 0.38, glassy);
	SPECULAR = mix(0.15, 0.55, glassy);
#endif
	sun_seen = sun_over(at.xz);
	float shade = form.a * mix(0.55, 1.0, traits.g) * (1.0 - clamp(mark.a, 0.0, 1.0));
	// Where the turf ends at bare rock or gravel its edge is a little step, with shade in it.
	shade *= 1.0 - 0.35 * (1.0 - ramp(0.0, 0.16, abs(ahead))) * (1.0 - ramp(8.0, 40.0, from_here));
	if (from_here < 90.0) {
		// Under the silo little is seen of the sky, and least where a foot stands on the ground; and so for the rest.
		vec2 from_silo = at.xz - silo.xy;
		vec2 own = abs(vec2(dot(from_silo, silo.zw), dot(from_silo, vec2(-silo.w, silo.z))));
		if (max(own.x, own.y) < 3.2) {
			float beside = length(max(own - vec2(1.35), vec2(0.0)));
			shade *= 1.0 - silo_shades * (0.62 * (1.0 - smoothstep(0.0, 1.7, beside)) + 0.38 * exp(-7.0 * max(length(own - vec2(1.37)) - 0.12, 0.0)));
		}
		for (int i = 0; i < STANDING; i++) {
			vec2 off = (at.xz - standing[i].xy) / max(standing[i].z, 0.01);
			if (dot(off, off) < 1.7 * 1.7) {
				shade *= 1.0 - standing[i].w * (1.0 - smoothstep(0.4, 1.7, length(off)));
			}
		}
	}
#ifdef LAND
	Weathered now = weather_on(Weathered(ALBEDO, leans, ROUGHNESS, SPECULAR, shade, 0.0), at, from_here, facing, vec3(hollow, colour.a, worn), lump, fine);
	ALBEDO = now.tone;
	NORMAL = normalize((VIEW_MATRIX * vec4(now.leans, 0.0)).xyz);
	ROUGHNESS = now.rough;
	SPECULAR = now.shine;
	EMISSION = now.mist * mist_colour;
	shade = now.shade;
#endif
	AO = shade;
	AO_LIGHT_AFFECT = 0.15;
#ifdef LAND
#ifdef TERRAIN
#else
	// Out here nobody is, and the haze need not hide anyone: it lies low, as haze does, thick in the valleys and at the mountains' feet, and what rises over it is seen for the rock that it is.
	// Under a closed sky it is the match's own, or a mountain would stand out of the grey.
	float far = length(VERTEX);
	float over_it = clamp((at.y - 60.0) / 230.0, 0.0, 5.0);
	float through = haze.a * far * mix((1.0 - exp(-over_it)) / max(over_it, 0.02) * 0.95 + 0.13, 1.0, closed_sky);
	vec3 gone_ = normalize(at - CAMERA_POSITION_WORLD);
	// What the haze has taken wholly is not drawn before the sky, whose grey differs a little from the haze's: it goes grain by grain, and nobody sees that.
	if (at.y > 150.0 && through * closed_sky > 2.8 + 1.6 * fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715))))) {
		discard;
	}
	FOG = vec4(haze.rgb + haze_glows * pow(max(dot(gone_, to_sun), 0.0), 8.0), 1.0 - exp(-through));
#endif
#endif
}

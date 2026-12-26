// What the highland place's shaders have in common: the ground's, the rocks' and the grass's (client/PlaceGround.cs and PlaceGrowth.cs give the values).

// HighlandNoise's four fields of chance.
uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
// HighlandShade's map: how much of a low sun each place on the ground sees past the ground itself. It covers a square this far out from the middle.
uniform sampler2D sunlit : filter_linear, repeat_disable;
#ifdef LAND
// The rules' own ground in the match (client/LandView.cs gives the values): its middle along x and z, and how far out it goes; the silo's middle; and how much of what the torch has done there is shown.
uniform vec3 land = vec3(0.0, 0.0, 2000.0);
uniform vec2 stead = vec2(0.0);
uniform float burnt_here = 1.0;
uniform float stead_there = 1.0;
// The weather: how wet all of it is, how hard it rains, how thick the mist lies in the hollows and its colour, and how far the wind's gusts have gone.
uniform float wet = 0.0;
uniform float raining = 0.0;
uniform float misty = 0.0;
uniform float misty_afar = 0.0;
uniform vec3 mist_colour = vec3(0.5);
uniform vec2 gusts_gone = vec2(0.0);
uniform float windy = 1.0;
// The haze: its colour as the light sees it and how thick it is, how it glows towards a low sun, the way there, and how much of the sky is closed.
uniform vec4 haze = vec4(0.5, 0.5, 0.5, 0.0002);
uniform vec3 haze_glows = vec3(0.0);
uniform vec3 to_sun = vec3(0.0, 1.0, 0.0);
uniform float closed_sky = 0.0;
#else
const float SUNLIT_METRES = 320.0;
const vec2 stead = vec2(0.0);
const float burnt_here = 1.0;
const float stead_there = 1.0;
const float windy = 1.0;
#endif
// HighlandMarks' map: worn bare, burnt, left in peace, and dark under what lies there; and how much of it is shown.
uniform sampler2D marks : filter_linear, repeat_disable;
uniform float marked = 0.0;
const float MARKS_METRES = 64.0;
#ifdef LAND
// LandScars' map over all of it: rims of old craters, the black glass that was thrown out, beds of fungus, and veins of ore.
uniform sampler2D scars : filter_linear_mipmap, repeat_disable, hint_default_transparent;
// The same round what is built on the ground besides the silo (LandPlace): its middle, and 1 when there is such a place.
uniform sampler2D place_marks : filter_linear, repeat_disable, hint_default_black;
uniform vec3 place_at = vec3(0.0);
#endif

// Where a place on the ground is on the maps that cover all of it.
vec2 land_at(vec2 place) {
#ifdef LAND
	return (place - land.xy) / (2.0 * land.z) + 0.5;
#else
	return place / (2.0 * SUNLIT_METRES) + 0.5;
#endif
}

// The way that the wind goes, over the land.
const vec2 WIND = vec2(0.92, 0.39);

// The colour of what grows with leaves here. The star is redder than the Sun, and a leaf throws away the little blue and green that it gets: what lives is a dusky blue-green, near to slate,
// and what has withered is bleached to straw and bone. As bright as it was, for the pictures and the forms have an Earth moor's.
vec3 grown_here(vec3 leaf) {
	float lit = dot(leaf, vec3(0.35, 0.5, 0.15));
	return lit * mix(vec3(1.12, 0.98, 0.67), vec3(0.68, 1.06, 0.99), smoothstep(0.82, 0.92, leaf.g / max(leaf.r, 1e-4)));
}

#ifdef LAND
// Where the wind combs stand in their rows, and the bare stretch behind each: LandCombs has the same. First how surely they stand in this part of the land, and where between two rows a place lies.
vec2 combs_lie(vec2 place) {
	float region = smoothstep(0.47, 0.56, textureLod(chance, place / 470.0 + 0.37, 1.0).z);
	if (region <= 0.0) {
		return vec2(0.0);
	}
	float phase = fract(dot(place, WIND) / 13.0 + 2.4 * textureLod(chance, place / 97.0, 1.0).x);
	return vec2(region, phase);
}

// And then the row and the bare stretch, for a place a little beside as well: that one asks for nothing more.
vec2 combs_here(vec2 lie, vec2 beside) {
	float phase = fract(lie.y + dot(beside, WIND) / 13.0);
	return lie.x * vec2(smoothstep(0.0, 0.04, phase) - smoothstep(0.17, 0.24, phase), smoothstep(0.17, 0.26, phase) * (1.0 - smoothstep(0.35, 0.62, phase)));
}

// What the lichen is like in this part of the land: wine-red, pale blue-green, or the grey of slate with some violet in it. Dull as stone, all three, and of no moor on Earth.
vec3 lichen_here(vec2 place, float own) {
	float part = textureLod(chance, place / 420.0 + 0.23, 1.0).w + 0.22 * (own - 0.5);
	vec3 one = mix(vec3(0.112, 0.06, 0.053), vec3(0.1, 0.122, 0.112), smoothstep(0.43, 0.49, part));
	vec3 dry = mix(one, vec3(0.118, 0.103, 0.122), smoothstep(0.58, 0.63, part));
	// Dry it sleeps; in the wet it wakes, and shows the colour that it lives by.
	float grey = dot(dry, vec3(0.35, 0.5, 0.15));
	return mix(dry, max(grey + (dry - grey) * 2.6, vec3(0.0)) * 1.9, wet);
}
#endif


// From 0 at one value to 1 at the other.
float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

// The shadows of clouds go over the land with the wind: how far they have gone, how much of the sun they take, and how much of it the sun's own strength has already lost to
// them where the camera is. For the silo and the figure know nothing of this, and are lit by that.
uniform vec2 clouds_gone = vec2(0.0);
uniform float clouds_take = 0.0;
uniform float sun_here = 1.0;
// The same without the clouds: what the ground's own hills leave of it there.
uniform float hills_here = 1.0;

float sun_past_the_ground(vec2 at) {
	return textureLod(sunlit, land_at(at), 0.0).r;
}

// How much of the sun a place sees, past the ground's own hills and the clouds. HighlandWeather has the same for the clouds.
float sun_over(vec2 at) {
	float cloud = smoothstep(0.56, 0.74, textureLod(chance, (at - clouds_gone) / 540.0, 1.0).x);
	return sun_past_the_ground(at) * (1.0 - clouds_take * cloud) / sun_here;
}

// How strong the wind is at a place now, 0 to 1: its gusts go over the land.
float gust_over(vec2 at) {
#ifdef LAND
	vec4 gusts = textureLod(chance, (at - gusts_gone) / 71.0, 0.0);
	return (gusts.x * 0.75 + gusts.y * 0.45) * windy;
#else
	vec4 gusts = textureLod(chance, (at - WIND * TIME * 4.2) / 71.0, 0.0);
	return gusts.x * 0.75 + gusts.y * 0.45;
#endif
}

#ifndef LAND
// The old way over the plain (HighlandWay has the same): from where it goes to where, and how far it bends to one side between. How worn it is at a place, from which way over a pixel is wide.
const vec2 WAY_FROM = vec2(-6.0, -7.6);
const vec2 WAY_TO = vec2(-241.0, 69.0);
const float WAY_BEND = -22.0;

float way_worn(vec2 at, float wide) {
	vec2 along = WAY_TO - WAY_FROM;
	float far_ = length(along);
	along /= far_;
	float share = dot(at - WAY_FROM, along) / far_;
	float aside = abs(dot(at - WAY_FROM, vec2(-along.y, along.x)) - WAY_BEND * 4.0 * share * (1.0 - share));
	// Two wheels; and where a pixel is wider than the way, as much of it as they take up.
	float wheel = (1.0 - smoothstep(0.12, 0.36 + wide, abs(aside - 0.98))) * 0.36 / (0.36 + 0.5 * wide);
	return step(0.0, share) * step(share, 1.0) * wheel;
}
#else
// The old way across the rules' ground (LandWay has the same numbers): how far north it is at a place so far east.
const float WAY_PAST = -7.3;
const vec2 WAY_BENDS = vec2(9.0, 75.0);
const vec2 WAY_LARGE = vec2(26.0, 171.0);
const vec2 WAY_SMALL = vec2(9.0, 61.0);

float way_worn(vec2 at, float wide) {
	// It never bends farther to a side than this: on the rest of the land nothing more is asked.
	if (abs(at.y - stead.y - WAY_PAST) > WAY_LARGE.x + WAY_SMALL.x + 5.0) {
		return 0.0;
	}
	float from = at.x - stead.x;
	float north = stead.y + WAY_PAST + smoothstep(WAY_BENDS.x, WAY_BENDS.y, abs(from)) * (WAY_LARGE.x * sin(from / WAY_LARGE.y) + WAY_SMALL.x * sin(from / WAY_SMALL.y));
	float aside = abs(at.y - north);
	// Two wheels; and where a pixel is wider than the way, as much of it as they take up.
	return (1.0 - smoothstep(0.12, 0.36 + wide, abs(aside - 0.98))) * 0.36 / (0.36 + 0.5 * wide);
}

// A number of chance for each cell of a grid.
float cell_chance(vec2 cell) {
	return fract(sin(dot(cell, vec2(12.9898, 78.233))) * 43758.5453);
}
#endif

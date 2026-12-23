// What the highland place's shaders have in common: the ground's, the rocks' and the grass's (client/PlaceGround.cs and PlaceGrowth.cs give the values).

// HighlandNoise's four fields of chance.
uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
// HighlandShade's map: how much of a low sun each place on the ground sees past the ground itself. It covers a square this far out from the middle.
uniform sampler2D sunlit : filter_linear, repeat_disable;
const float SUNLIT_METRES = 320.0;
// HighlandMarks' map: worn bare, burnt, left in peace, and dark under what lies there; and how much of it is shown.
uniform sampler2D marks : filter_linear, repeat_disable;
uniform float marked = 0.0;
const float MARKS_METRES = 64.0;

// The way that the wind goes, over the land.
const vec2 WIND = vec2(0.92, 0.39);

// From 0 at one value to 1 at the other.
float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

// The shadows of clouds go over the land with the wind: how far they have gone, how much of the sun they take, and how much of it the sun's own strength has already lost to
// them where the camera is. For the silo and the figure know nothing of this, and are lit by that.
uniform vec2 clouds_gone = vec2(0.0);
uniform float clouds_take = 0.0;
uniform float sun_here = 1.0;

float sun_past_the_ground(vec2 at) {
	return textureLod(sunlit, at / (2.0 * SUNLIT_METRES) + 0.5, 0.0).r;
}

// How much of the sun a place sees, past the ground's own hills and the clouds. HighlandWeather has the same for the clouds.
float sun_over(vec2 at) {
	float cloud = smoothstep(0.56, 0.74, textureLod(chance, (at - clouds_gone) / 540.0, 1.0).x);
	return sun_past_the_ground(at) * (1.0 - clouds_take * cloud) / sun_here;
}

// How strong the wind is at a place now, 0 to 1: its gusts go over the land.
float gust_over(vec2 at) {
	vec4 gusts = textureLod(chance, (at - WIND * TIME * 4.2) / 71.0, 0.0);
	return gusts.x * 0.75 + gusts.y * 0.45;
}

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
	float wheel = (1.0 - smoothstep(0.12 , 0.36 + wide, abs(aside - 0.98))) * 0.36 / (0.36 + 0.5 * wide);
	return step(0.0, share) * step(share, 1.0) * wheel;
}

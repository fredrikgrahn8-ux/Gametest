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

float sun_past_the_ground(vec2 at) {
	return textureLod(sunlit, at / (2.0 * SUNLIT_METRES) + 0.5, 0.0).r;
}

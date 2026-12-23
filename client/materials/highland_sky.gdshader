shader_type sky;
// A high, cold sky over the highland place (client/PlaceLight.cs gives the values): clear above and pale towards the horizon, thin cloud that the wind
// has drawn out, and the gas giant with its ring, faint as the moon by day. What it is under the horizon is not seen but gives back the light that
// the ground throws up: the shade on everything gets it from there.

#include "highland_cloud.gdshaderinc"

uniform vec3 above : source_color = vec3(0.2, 0.36, 0.62);
uniform vec3 around : source_color = vec3(0.68, 0.76, 0.84);
uniform vec3 around_low : source_color = vec3(0.86, 0.68, 0.52);
uniform vec3 above_low : source_color = vec3(0.2, 0.29, 0.46);
// What the ground gives back of what falls on it.
uniform vec3 ground : source_color = vec3(0.42, 0.38, 0.3);
// Which way the giant is, how large, and its axis, which the ring goes round.
uniform vec3 giant = vec3(-0.6, 0.4, 0.68);
uniform float giant_size = 0.2;
uniform vec3 axis = vec3(0.3, 0.86, 0.4);
// The way to the sun and its light: not read from the engine's sun, for all of the sky's light is worked out anew each time that changes, and clouds dim it.
uniform vec3 to_the_sun = vec3(0.0, 1.0, 0.0);
uniform vec3 sun_light = vec3(0.0);

// How bright the giant and its ring are along a way, before the air in between.
vec2 giant_light(vec3 way, vec3 sun) {
	float lit = 0.0;
	float there = 0.0;
	float along = dot(way, giant);
	float inside = along * along - (1.0 - giant_size * giant_size);
	float nearest = 1e6;
	if (along > 0.0 && inside > 0.0) {
		nearest = along - sqrt(inside);
		vec3 out_ = (way * nearest - giant) / giant_size;
		float belt = dot(out_, axis);
		float bands = texture(chance, vec2(0.13, belt * 0.55 + 0.03 * sin(9.0 * out_.x))).x;
		// The side that the sun does not reach has a little of the ring's light: its edge is just seen.
		lit = (max(dot(out_, sun) + 0.06, 0.0) + 0.1 + 0.16 * ramp(0.55, 0.0, inside / (giant_size * giant_size))) * mix(0.62, 1.0, bands);
		there = ramp(0.0, 0.012, inside);
	}
	float reach = dot(giant, axis) / dot(way, axis);
	if (reach > 0.0) {
		vec3 out_ = (way * reach - giant) / giant_size;
		float r = length(out_);
		float ring = smoothstep(1.3, 1.42, r) * (1.0 - smoothstep(2.2, 2.4, r));
		if (ring > 0.0) {
			float grain = textureLod(chance, vec2(r * 0.9, 0.37), 1.5).y * 0.8 + textureLod(chance, vec2(r * 2.3, 0.71), 2.5).z * 0.4;
			ring *= smoothstep(0.25, 0.95, grain) * (1.0 - 0.9 * smoothstep(1.9, 1.96, r) * (1.0 - smoothstep(2.01, 2.08, r)));
			// The giant's own shadow lies across it.
			float behind = dot(out_, sun);
			float beside = length(out_ - behind * sun);
			ring *= behind < 0.0 ? 0.3 + 0.7 * smoothstep(0.8, 1.12, beside) : 1.0;
			// What is behind the giant shines through its thin upper air, and is gone a little farther in.
			ring *= reach < nearest ? 1.0 : 0.75 * (1.0 - ramp(0.0, 0.42 * giant_size * giant_size, inside));
			lit = mix(lit, 0.95, ring * 0.85);
			there = max(there, ring * 0.8);
		}
	}
	return vec2(lit, there);
}

// Stars, each a point of its own in one of many small cells all round, most of them faint: a pixel or two wide, and still, for the air up here is clear.
vec3 stars_along(vec3 way) {
	vec3 place = way * 95.0;
	vec3 cell = floor(place);
	vec3 of = fract(sin(vec3(dot(cell, vec3(127.1, 311.7, 74.7)), dot(cell, vec3(269.5, 183.3, 246.1)), dot(cell, vec3(113.5, 271.9, 124.6)))) * 43758.5453);
	float there = step(0.94, fract(of.x * 7.0 + of.y * 3.0));
	float away = length(normalize(cell + 0.25 + 0.5 * of) - way);
	float strong = 0.05 + 0.85 * pow(of.z, 9.0);
	return there * strong * (1.0 - smoothstep(0.0004, 0.0008 + 0.0009 * strong, away)) * mix(vec3(0.75, 0.85, 1.0), vec3(1.0, 0.86, 0.7), of.y);
}

void sky() {
	float shines = how_bright();
	vec3 sun = to_the_sun;
	vec3 light = sun_light;
	float high = EYEDIR.y;
	float to_sun = max(dot(EYEDIR, sun), 0.0);
	// On the side where the sun is low all is warm, and on the other cold.
	float side = low * (0.35 + 0.65 * (0.5 + 0.5 * dot(normalize(EYEDIR.xz + vec2(1e-4)), normalize(sun.xz + vec2(1e-4)))));
	vec3 rim = mix(around, around_low, side);
	vec3 top = mix(above, above_low, low);
	// After sunset the glow is left low down where the sun went, and it is soon only a green-blue rim there; over all the rest it is night.
	float glow = pow(max(0.5 + 0.5 * dot(normalize(EYEDIR.xz + vec2(1e-4)), normalize(sun.xz + vec2(1e-4))), 0.0), 3.0);
	vec3 dark_rim = mix(vec3(0.16, 0.21, 0.32), mix(vec3(0.95, 0.6, 0.36), vec3(0.3, 0.42, 0.5), ramp(0.3, 0.8, night)), glow * (1.0 - ramp(0.85, 1.0, night)));
	rim = mix(rim, dark_rim, ramp(0.0, 0.35, night));
	top = mix(top, vec3(0.075, 0.105, 0.2), night);
	float up = max(high, 0.0);
	vec3 colour = mix(top, rim, exp(-up * 4.2) * 0.85 + 0.15 * exp(-up * 1.4));
	colour *= shines;
	colour += light * (0.035 * pow(to_sun, 6.0) + 0.12 * pow(to_sun, 90.0)) * mix(1.0, 0.7, low);

	if (high > 0.0) {
		vec2 seen = giant_light(EYEDIR, sun);
		// By day it is a pale disc: the air's own light lies over it.
		colour += seen.x * seen.y * mix(vec3(0.115, 0.135, 0.165), vec3(0.17, 0.17, 0.175), night) * mix(1.0, 0.85, low) * smoothstep(-0.02, 0.3, high);
		if (night > 0.4 && !AT_CUBEMAP_PASS) {
			colour += stars_along(EYEDIR) * ramp(0.4, 1.0, night) * (1.0 - min(1.6 * seen.y, 1.0)) * smoothstep(0.02, 0.3, high) * 0.85;
		}
		if (AT_CUBEMAP_PASS) {
			// What is seen of it is drawn on a dome of its own, and drifts.
			vec4 cloud = cloud_along(EYEDIR, 0.0, sun, light);
			colour = mix(colour, cloud.rgb, cloud.a);
		}
		if (!AT_CUBEMAP_PASS) {
			colour += light * 12.0 * smoothstep(0.999982, 0.99999, dot(EYEDIR, sun));
		}
	} else {
		vec3 falls = light * max(sun.y, 0.0) + mix(top, rim, 0.45) * shines;
		colour = mix(colour, ground * falls, ramp(0.0, 0.06, -high));
	}
	if (overcast > 0.0) {
		colour = mix(colour, grey_along(EYEDIR) * (high > 0.0 ? 1.0 : 0.4), overcast);
	}
	COLOR = colour;
}

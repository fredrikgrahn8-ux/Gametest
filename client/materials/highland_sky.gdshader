shader_type sky;
// A high, cold sky over the highland place (client/PlaceLight.cs gives the values): clear above and pale towards the horizon, thin cloud that the wind
// has drawn out, and the gas giant with its ring, faint as the moon by day. What it is under the horizon is not seen but gives back the light that
// the ground throws up: the shade on everything gets it from there.

// HighlandNoise's four fields of chance.
uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
// How bright the sky is at this hour, by the match's own.
uniform float bright = 1.0;
// How low the sun is: 0 by day, 1 when it touches the horizon.
uniform float low = 0.0;
uniform vec3 above : source_color = vec3(0.2, 0.36, 0.62);
uniform vec3 around : source_color = vec3(0.68, 0.76, 0.84);
uniform vec3 around_low : source_color = vec3(0.86, 0.68, 0.52);
uniform vec3 above_low : source_color = vec3(0.2, 0.29, 0.46);
// What the ground gives back of what falls on it.
uniform vec3 ground : source_color = vec3(0.42, 0.38, 0.3);
uniform float cloud = 1.0;
// Which way the giant is, how large, and its axis, which the ring goes round.
uniform vec3 giant = vec3(-0.6, 0.4, 0.68);
uniform float giant_size = 0.2;
uniform vec3 axis = vec3(0.3, 0.86, 0.4);
uniform float giant_seen = 1.0;

float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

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
		lit = max(dot(out_, sun) + 0.06, 0.0) * mix(0.62, 1.0, bands);
		there = ramp(0.0, 0.012, inside);
	}
	float reach = dot(giant, axis) / dot(way, axis);
	if (reach > 0.0) {
		vec3 out_ = (way * reach - giant) / giant_size;
		float r = length(out_);
		float ring = smoothstep(1.32, 1.36, r) * (1.0 - smoothstep(2.32, 2.36, r));
		if (ring > 0.0) {
			float grain = texture(chance, vec2(r * 0.9, 0.37)).y * 0.7 + texture(chance, vec2(r * 3.7, 0.71)).z * 0.5;
			ring *= ramp(0.28, 0.85, grain) * (1.0 - 0.9 * smoothstep(1.93, 1.96, r) * (1.0 - smoothstep(2.02, 2.05, r)));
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

void sky() {
	float shines = bright * mix(1.0, 0.76, low);
	vec3 sun = LIGHT0_ENABLED ? LIGHT0_DIRECTION : vec3(0.0, -1.0, 0.0);
	vec3 light = LIGHT0_ENABLED ? LIGHT0_COLOR * LIGHT0_ENERGY : vec3(0.0);
	float high = EYEDIR.y;
	float to_sun = max(dot(EYEDIR, sun), 0.0);
	// On the side where the sun is low all is warm, and on the other cold.
	float side = low * (0.35 + 0.65 * (0.5 + 0.5 * dot(normalize(EYEDIR.xz + vec2(1e-4)), normalize(sun.xz + vec2(1e-4)))));
	vec3 rim = mix(around, around_low, side);
	vec3 top = mix(above, above_low, low);
	float up = max(high, 0.0);
	vec3 colour = mix(top, rim, exp(-up * 4.2) * 0.85 + 0.15 * exp(-up * 1.4));
	colour *= shines;
	colour += light * (0.035 * pow(to_sun, 6.0) + 0.12 * pow(to_sun, 90.0)) * mix(1.0, 0.7, low);

	if (high > 0.0) {
		vec2 seen = giant_light(EYEDIR, sun);
		// By day it is a pale disc: the air's own light lies over it.
		colour += seen.x * seen.y * giant_seen * vec3(0.19, 0.18, 0.165) * mix(1.0, 0.8, low) * smoothstep(0.0, 0.16, high);
		if (cloud > 0.0) {
			// A layer far up, drawn out along the wind and frayed at its ends.
			vec2 where = EYEDIR.xz / (high + 0.12);
			vec2 wind = vec2(0.92 * where.x + 0.39 * where.y, -0.39 * where.x + 0.92 * where.y);
			vec2 bent = wind + 0.9 * (texture(chance, wind * 0.045).xy - 0.5);
			float veil = texture(chance, bent * vec2(0.03, 0.055) + 0.11).z;
			float threads = texture(chance, bent * vec2(0.085, 0.26) + 0.3).w;
			float fine = texture(chance, bent * vec2(0.4, 1.3) + 0.7).x;
			float thick = ramp(0.0, 0.42, veil * 0.9 + 0.5 * threads + 0.22 * fine - 0.86);
			thick *= smoothstep(0.03, 0.25, high) * cloud;
			vec3 white = mix(vec3(0.93, 0.95, 0.98), vec3(1.0, 0.78, 0.6), low * 0.8) * shines + light * 0.12 * pow(to_sun, 4.0);
			colour = mix(colour, white, 0.7 * thick);
		}
		if (LIGHT0_ENABLED && !AT_CUBEMAP_PASS) {
			colour += light * 12.0 * smoothstep(cos(LIGHT0_SIZE * 0.5 + 0.006), cos(LIGHT0_SIZE * 0.5 + 0.0045), dot(EYEDIR, sun));
		}
	} else {
		vec3 falls = light * max(sun.y, 0.0) + mix(top, rim, 0.45) * shines;
		colour = mix(colour, ground * falls, ramp(0.0, 0.06, -high));
	}
	COLOR = colour;
}

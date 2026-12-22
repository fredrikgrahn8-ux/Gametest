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
uniform float giant_seen = 1.0;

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
	float shines = how_bright();
	vec3 sun = LIGHT0_ENABLED ? LIGHT0_DIRECTION : vec3(0.0, -1.0, 0.0);
	vec3 light = LIGHT0_ENABLED ? LIGHT0_COLOR * LIGHT0_ENERGY : vec3(0.0);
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
		colour += seen.x * seen.y * giant_seen * vec3(0.19, 0.18, 0.165) * mix(1.0, 0.8, low) * smoothstep(0.0, 0.16, high);
		if (AT_CUBEMAP_PASS) {
			// What is seen of it is drawn on a dome of its own, and drifts.
			vec4 cloud = cloud_along(EYEDIR, 0.0, sun, light);
			colour = mix(colour, cloud.rgb, cloud.a);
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

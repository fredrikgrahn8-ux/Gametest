shader_type sky;
// A high, cold sky over the highland place (client/PlaceLight.cs gives the values): clear above and pale towards the horizon, thin cloud that the wind
// has drawn out, and the ringed gas giant, pale as the moon by day. What it is under the horizon is not seen but gives back the light that
// the ground throws up: the shade on everything gets it from there.

#include "highland_cloud.gdshaderinc"

uniform vec3 above : source_color = vec3(0.07, 0.32, 0.44);
uniform vec3 around : source_color = vec3(0.79, 0.84, 0.75);
uniform vec3 around_low : source_color = vec3(0.86, 0.68, 0.52);
uniform vec3 above_low : source_color = vec3(0.19, 0.29, 0.37);
// What the ground gives back of what falls on it.
uniform vec3 ground : source_color = vec3(0.42, 0.38, 0.3);
// Which way the giant is, how large, and its axis, which the ring goes round: the rules' RingedGiant.
uniform vec3 giant = vec3(-0.6, 0.4, 0.68);
uniform float giant_size = 0.2;
uniform vec3 axis = vec3(0.3, 0.86, 0.4);
// The way to its other moon that is seen, Tide World, and how large it is.
uniform vec3 sister = vec3(0.9, 0.3, 0.1);
uniform float sister_size = 0.0145;
// The way to the sun and its light: not read from the engine's sun, for all of the sky's light is worked out anew each time that changes, and clouds dim it.
uniform vec3 to_the_sun = vec3(0.0, 1.0, 0.0);
uniform vec3 sun_light = vec3(0.0);

// The giant along a way: the light that comes from it, before the air in between, and how much of what is behind it is hid.
struct Giant {
	vec3 light;
	float hides;
};

// How thick the ring is so many of the giant's radii out: two broad bands with a gap between them, a faint one within, and all of them grooved.
float ring_at(float r) {
	float bands = 0.3 * smoothstep(1.24, 1.3, r) * (1.0 - smoothstep(1.42, 1.46, r))
		+ 0.95 * smoothstep(1.46, 1.52, r) * (1.0 - smoothstep(1.9, 1.94, r))
		+ 0.7 * smoothstep(2.0, 2.03, r) * (1.0 - smoothstep(2.26, 2.35, r));
	float grooves = textureLod(chance, vec2(r * 1.3, 0.37), 1.0).y * 0.7 + textureLod(chance, vec2(r * 4.1, 0.71), 1.0).z * 0.3;
	return bands * mix(0.35, 1.12, smoothstep(0.32, 0.66, grooves));
}

Giant giant_along(vec3 way, vec3 sun) {
	Giant seen = Giant(vec3(0.0), 0.0);
	float along = dot(way, giant);
	if (along < 0.7) {
		return seen;
	}
	float inside = along * along - (1.0 - giant_size * giant_size);
	float nearest = 1e6;
	// How much of the light that falls on the ring's plane is seen from this side of it: less of it when the sun is on the other.
	float over = dot(axis, sun);
	if (inside > 0.0) {
		nearest = along - sqrt(inside);
		vec3 out_ = (way * nearest - giant) / giant_size;
		float facing = max(-dot(out_, way), 0.0);
		// Belts of cloud round its axis, whose edges are drawn out into waves by the wind there.
		float belt = dot(out_, axis);
		vec3 aside = normalize(cross(axis, giant));
		float round_ = atan(dot(out_, aside), -dot(out_, cross(aside, axis)));
		float waves = textureLod(chance, vec2(round_ * 0.21, belt * 1.7), 0.0).w - 0.5;
		float wide = textureLod(chance, vec2(0.13, belt * 0.62 + 0.012 * waves), 0.0).x;
		float narrow = textureLod(chance, vec2(0.57, belt * 2.3 + 0.05 * waves), 0.0).z;
		float bands = smoothstep(0.28, 0.72, 0.68 * wide + 0.32 * narrow);
		vec3 cloud = mix(vec3(0.5, 0.36, 0.29), vec3(0.98, 0.9, 0.76), bands);
		cloud = mix(cloud, vec3(0.5, 0.58, 0.64), smoothstep(0.62, 0.95, abs(belt)) * 0.8);
		float falls = dot(out_, sun);
		float lit = smoothstep(-0.07, 0.12, falls) * max(falls + 0.04, 0.0) * mix(0.45, 1.0, pow(facing, 0.55));
		// The ring's shadow, where the sun's way to this place goes through it.
		float through = -belt / (abs(over) < 0.02 ? 0.02 : over);
		if (through > 0.0) {
			lit *= 1.0 - 0.8 * ring_at(length(out_ + through * sun));
		}
		// The night side has a little of the ring's light, on the side of it that the sun shines on.
		float ring_lit = 0.2 * smoothstep(-0.45, 0.75, belt * sign(over)) * mix(0.35, 1.0, facing);
		seen.light = cloud * (lit + ring_lit);
		seen.hides = ramp(0.0, 0.008, inside);
		// Its upper air is a thin bright line where the sun is behind it.
		seen.light += vec3(0.5, 0.6, 0.75) * 0.35 * exp(-inside * 260.0) * smoothstep(-0.35, 0.3, falls);
		seen.light *= seen.hides;
	}
	float reach = dot(giant, axis) / dot(way, axis);
	if (reach > 0.0 && reach < nearest * 1.0001) {
		vec3 out_ = (way * reach - giant) / giant_size;
		float r = length(out_);
		float ring = min(ring_at(r), 0.92);
		if (ring > 0.0) {
			// Ice and dust: bright from the side that the sun is on, and from the other as much as comes through.
			float same = smoothstep(-0.06, 0.06, -over * dot(axis, way));
			vec3 ice = mix(vec3(0.66, 0.55, 0.45), vec3(0.95, 0.88, 0.77), smoothstep(1.4, 1.8, r)) * (0.8 + 0.4 * textureLod(chance, vec2(r * 2.1, 0.13), 2.0).x);
			float shines = mix(0.2 * (1.0 - 0.55 * ring), 0.5, same);
			// The giant's own shadow lies across it.
			float behind = dot(out_, sun);
			shines *= behind < 0.0 ? 0.03 + 0.97 * smoothstep(0.97, 1.03, length(out_ - behind * sun)) : 1.0;
			seen.light = mix(seen.light, ice * shines, ring);
			seen.hides = max(seen.hides, ring);
		}
	}
	return seen;
}

// Tide World: shallow seas under white weather, lit from where we are lit from.
Giant sister_along(vec3 way, vec3 sun) {
	float along = dot(way, sister);
	float inside = along * along - (1.0 - sister_size * sister_size);
	if (along < 0.0 || inside <= 0.0) {
		return Giant(vec3(0.0), 0.0);
	}
	vec3 out_ = (way * (along - sqrt(inside)) - sister) / sister_size;
	float weather = textureLod(chance, out_.xy * 0.34 + 0.21 * out_.z, 1.0).x * 0.65 + textureLod(chance, out_.zy * vec2(0.7, 1.5) + 0.3, 1.0).y * 0.35;
	vec3 tone = mix(vec3(0.12, 0.4, 0.46), vec3(0.95, 0.97, 0.95), smoothstep(0.42, 0.6, weather));
	return Giant(tone * smoothstep(-0.06, 0.5, dot(out_, sun)) * ramp(0.0, 0.00004, inside), ramp(0.0, 0.00004, inside));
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
		// By day the air's own light lies over it, and yet it is so large and so near that its dark side stands dark in the sky, as a mountain does in the haze.
		Giant seen = giant_along(EYEDIR, sun);
		if (seen.hides <= 0.0 && !AT_CUBEMAP_PASS) {
			seen = sister_along(EYEDIR, sun);
		}
		float clear = mix(0.45, 1.0, smoothstep(-0.02, 0.32, high));
		colour *= 1.0 - seen.hides * mix(0.64, 0.5, night) * clear;
		colour += seen.light * mix(vec3(0.7, 0.66, 0.6), vec3(0.6, 0.59, 0.57), max(night, 0.6 * low)) * clear * (1.0 - overcast);
		if (night > 0.4 && !AT_CUBEMAP_PASS) {
			colour += stars_along(EYEDIR) * ramp(0.4, 1.0, night) * (1.0 - min(4.0 * seen.hides, 1.0)) * smoothstep(0.02, 0.3, high) * 0.85;
		}
		if (AT_CUBEMAP_PASS) {
			// What is seen of it is drawn on a dome of its own, and drifts.
			vec4 cloud = cloud_along(EYEDIR, 0.0, sun, light);
			colour = mix(colour, cloud.rgb, cloud.a);
		}
		if (!AT_CUBEMAP_PASS) {
			colour += light * 12.0 * smoothstep(0.999952, 0.999966, dot(EYEDIR, sun));
		}
	} else {
		vec3 falls = light * max(sun.y, 0.0) + mix(top, rim, 0.45) * shines;
		colour = mix(colour, ground * falls, ramp(0.0, 0.06, -high));
	}
	if (overcast > 0.0) {
		vec3 grey = AT_CUBEMAP_PASS || high <= 0.0 ? grey_along(EYEDIR) * (high > 0.0 ? 1.0 : 0.4) : behind_grey(EYEDIR, sun);
		if (high > 0.0 && !AT_CUBEMAP_PASS) {
			// Where the cloud thins, which the dome before this shows, something of the giant comes through.
			Giant seen = giant_along(EYEDIR, sun);
			grey += (seen.light - 0.12 * seen.hides) * overcast_colour * 0.62 * smoothstep(0.15, 0.32, high);
		}
		colour = mix(colour, grey, overcast);
	}
	COLOR = colour;
}

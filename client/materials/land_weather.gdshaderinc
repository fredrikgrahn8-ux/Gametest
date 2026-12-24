// What the weather does to the ground in the match: rain makes it dark and lets it shine, stands in its hollows and is seen to fall there; and the shore of the fjord is wet in all weathers.
// It is laid over what highland_ground.gdshaderinc has worked out.

// Rings where drops fall on standing water: each cell has a drop now and then, at a place of its own.
vec2 rings(vec2 where) {
	vec2 turned = vec2(0.0);
	for (int layer = 0; layer < 2; layer++) {
		vec2 place = where * (layer == 0 ? 2.6 : 3.9) + float(layer) * 17.3;
		vec2 cell = floor(place);
		float own = cell_chance(cell);
		float clock = TIME * 1.3 + own * 11.0;
		float age = fract(clock);
		vec2 middle = 0.3 + 0.4 * vec2(cell_chance(cell + floor(clock)), cell_chance(cell.yx + floor(clock) + 3.0));
		vec2 off = fract(place) - middle;
		float away = length(off);
		float ring = sin(48.0 * (away - 0.42 * age)) * (1.0 - smoothstep(0.0, 0.09, abs(away - 0.42 * age))) * (1.0 - age);
		turned += off / max(away, 0.02) * ring;
	}
	return turned;
}

// A place on the ground as it is seen: its colour, the way it faces, how rough it is, how it shines, how open it is to the sky, and how much mist is before it.
struct Weathered {
	vec3 tone;
	vec3 leans;
	float rough;
	float shine;
	float shade;
	float mist;
};

// How much a light is mirrored by something wet: 0 where it is dry. shine is how much of a gloss the light itself gives: little, under a closed sky.
float gloss(vec3 normal, vec3 half_way, float rough, float shine) {
	float sharp = 2.0 / max(rough * rough * rough * rough, 0.0004);
	return rough > 0.95 ? 0.0 : 0.04 * (1.0 - rough) * (sharp + 2.0) * 0.12 * min(shine, 1.0) * pow(max(dot(normal, half_way), 0.0), sharp);
}

// of: how much of a hollow it is there, how high the surface's own picture is, and how worn by wheels and feet.
Weathered weather_on(Weathered dry, vec3 at_, float from_here, vec3 facing, vec3 of, vec4 lump, vec4 fine) {
	Weathered now = dry;
	// The fjord's edge: wet as high as the waves reach.
	float shore = 1.0 - ramp(0.1, 0.9, at_.y - 0.5 * lump.x);
	float wetness = max(wet, shore);
	if (wetness > 0.01) {
		now.tone *= mix(1.0, 0.52, wetness);
		now.rough = min(now.rough, mix(1.0, 0.5 + 0.25 * fine.y, wetness));
		now.shine = max(now.shine, mix(now.shine, 0.45, wetness));
		// It gathers where it is level and low, first of all in the wheel tracks, and stones stand up out of it.
		float level = wet * (0.3 * of.x + 0.55 * lump.y + 0.3 * smoothstep(0.55, 0.95, of.z) - 0.02 - 14.0 * (1.0 - facing.y));
		// Between the stones and the straws the water stands where they are low, and the sky is seen in it: that is how one sees by day that it rains.
		float film = wet * ramp(0.62, 0.34, of.y + 0.25 * fine.x) * (1.0 - ramp(12.0, 60.0, from_here));
		now.rough = mix(now.rough, 0.2, 0.85 * film);
		now.shine = mix(now.shine, 0.55, film);
		now.leans = mix(now.leans, facing, 0.7 * film);
		float water = ramp(0.0, 0.07, level - 0.34 * of.y) * (1.0 - ramp(90.0, 260.0, from_here));
		if (water > 0.0) {
			vec2 ripples = vec2(0.0);
			if (raining > 0.0 && from_here < 22.0) {
				ripples = 0.35 * raining * (1.0 - ramp(9.0, 22.0, from_here)) * rings(at_.xz);
			}
			now.leans = mix(now.leans, vec3(ripples.x, 1.0, ripples.y), water);
			now.tone = mix(now.tone, 0.45 * now.tone, water);
			now.rough = mix(now.rough, 0.06 + 0.1 * raining * ramp(9.0, 40.0, from_here), water);
			now.shine = mix(now.shine, 0.5, water);
			now.shade = mix(now.shade, 1.0, 0.7 * water);
		}
	}
	// Mist lies in the hollows, and is seen as a veil from some way off.
	now.mist = misty_afar * ramp(-0.05, 0.42, of.x + 0.3 * lump.w) * ramp(10.0, 120.0, from_here) * 0.75;
	now.tone *= 1.0 - now.mist;
	return now;
}

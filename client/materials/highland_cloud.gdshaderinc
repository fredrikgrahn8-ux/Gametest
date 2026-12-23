// The highland place's cloud, for the sky that gives light (highland_sky.gdshader) and for the one that is seen and drifts (highland_cloud.gdshader): it takes too long to work
// out all of the sky's light in every frame, only because a cloud has moved.

// HighlandNoise's four fields of chance.
uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
// How bright the sky is at this hour, by the match's own.
uniform float bright = 1.0;
// How low the sun is: 0 by day, 1 when it touches the horizon; and how far into the night it is, 0 until it has set.
uniform float low = 0.0;
uniform float night = 0.0;
// How much of the sky one grey layer covers, as it does in rain and fog, and its colour as the light sees it.
uniform float overcast = 0.0;
uniform vec3 overcast_colour = vec3(0.5);

float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

float how_bright() {
	return bright * mix(1.0, 0.76, low);
}

// The grey layer: heavier in some places than in others, and lightest low down.
vec3 grey_along(vec3 way) {
	vec2 where = way.xz / (max(way.y, 0.0) + 0.3);
	float heavy = texture(chance, where * 0.05).x * 0.65 + texture(chance, where * 0.17 + 0.4).y * 0.35;
	return overcast_colour * mix(1.0, 0.62 + 0.62 * heavy, smoothstep(0.0, 0.3, way.y));
}

// Behind the ragged clouds that drift under it the grey layer is thinner and brighter; and brightest where the sun is behind it.
vec3 behind_grey(vec3 way, vec3 sun) {
	// As high as the mountains stand all is haze: they are lost in it, and are not to be seen against anything.
	float open = smoothstep(0.15, 0.4, way.y);
	return overcast_colour * (1.0 + open * (0.16 + 0.42 * pow(max(dot(way, sun), 0.0), 5.0) * (1.0 - night)));
}

// Those clouds: their colour, and how thick they are. Low down there is nothing but the haze, which is the same on the land.
vec4 ragged_along(vec3 way, vec2 gone) {
	vec2 where = way.xz / (max(way.y, 0.0) + 0.22);
	vec2 far = where * 0.055 - gone;
	vec2 bent = far + 0.05 * (texture(chance, far * 2.3).xy - 0.5);
	float heaps = texture(chance, bent).x * 0.6 + texture(chance, bent * 2.7 + 0.4 - gone * 0.6).y * 0.28 + texture(chance, bent * 7.9 - gone * 2.0).z * 0.12;
	float thick = smoothstep(0.36, 0.62, heaps);
	// Heavier is darker; and their lower sides are lit by what the land gives back.
	vec3 grey = overcast_colour * mix(1.12, 0.66, smoothstep(0.45, 0.78, heaps));
	return vec4(grey, mix(0.35, 0.97, thick) * smoothstep(0.15, 0.4, way.y));
}

// A layer far up, drawn out along the wind and frayed at its ends: its colour along a way, and how thick it is.
vec4 cloud_along(vec3 way, float gone_by, vec3 sun, vec3 light) {
	vec2 where = way.xz / (way.y + 0.12);
	vec2 wind = vec2(0.92 * where.x + 0.39 * where.y - gone_by, -0.39 * where.x + 0.92 * where.y);
	vec2 bent = wind + 0.9 * (texture(chance, wind * 0.045).xy - 0.5);
	float veil = texture(chance, bent * vec2(0.03, 0.055) + 0.11).z;
	float threads = texture(chance, bent * vec2(0.085, 0.26) + 0.3).w;
	float fine = texture(chance, bent * vec2(0.4, 1.3) + 0.7).x;
	float thick = ramp(0.0, 0.42, veil * 0.9 + 0.5 * threads + 0.22 * fine - 0.86) * smoothstep(0.03, 0.25, way.y);
	vec3 white = mix(vec3(0.93, 0.95, 0.98), vec3(1.0, 0.78, 0.6), low * 0.8);
	white = mix(white, vec3(0.36, 0.42, 0.56), night) * how_bright() + light * 0.12 * pow(max(dot(way, sun), 0.0), 4.0);
	return vec4(white, 0.7 * thick);
}

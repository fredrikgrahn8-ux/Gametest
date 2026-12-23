shader_type spatial;
// The light model of Godot's standard material, so that a surface without grain looks like one.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// The one surface every material set uses (client/SurfaceSets.cs gives the values). Plain on purpose: a colour, how
// metallic and how rough it is, and an irregular grain in its tone. No texture, no wear and no pattern.
uniform vec4 colour : source_color = vec4(0.5, 0.5, 0.5, 1.0);
uniform float metallic : hint_range(0.0, 1.0) = 0.0;
uniform float roughness : hint_range(0.0, 1.0) = 0.8;
// How far apart the coarser grains lie, in metres.
uniform float grain_size = 0.0015;
// How much lighter or darker than the colour a grain can be; 0 is none.
uniform float grain_strength : hint_range(0.0, 1.0) = 0.0;

// In the part's own coordinates, so that the grain is fixed to the part when it moves.
varying vec3 part_position;

void vertex() {
	part_position = VERTEX;
}

// A number from 0 to 1 for a point of the lattice. Whole numbers only (PCG), so every graphics card gives the same.
float lattice(ivec3 cell) {
	uvec3 v = uvec3(cell) * 1664525u + 1013904223u;
	v.x += v.y * v.z;
	v.y += v.z * v.x;
	v.z += v.x * v.y;
	v ^= v >> 16u;
	v.x += v.y * v.z;
	return float(v.x >> 8u) / 16777215.0;
}

// Smooth noise from -1 to 1, with the lattice points one unit apart.
float noise(vec3 p) {
	vec3 whole = floor(p);
	vec3 t = p - whole;
	t = t * t * (3.0 - 2.0 * t);
	ivec3 c = ivec3(whole);
	float near = mix(
			mix(lattice(c), lattice(c + ivec3(1, 0, 0)), t.x),
			mix(lattice(c + ivec3(0, 1, 0)), lattice(c + ivec3(1, 1, 0)), t.x), t.y);
	float far = mix(
			mix(lattice(c + ivec3(0, 0, 1)), lattice(c + ivec3(1, 0, 1)), t.x),
			mix(lattice(c + ivec3(0, 1, 1)), lattice(c + ivec3(1, 1, 1)), t.x), t.y);
	return 2.0 * mix(near, far, t.z) - 1.0;
}

// The noise at p, gone to nothing before its grains are as small as a pixel: no shimmer and no moire, only the
// surface's even tone.
float faded_noise(vec3 p, float pixel) {
	return noise(p) * (1.0 - smoothstep(0.4, 0.9, pixel));
}

void fragment() {
	// Two sizes of grain, each with its lattice turned away from the part's axes and from the other's, so that no
	// row or grid shows on a flat side.
	const mat3 turned_a = mat3(vec3(0.36, 0.48, -0.8), vec3(-0.8, 0.6, 0.0), vec3(0.48, 0.64, 0.6));
	const mat3 turned_b = mat3(vec3(0.6, 0.0, 0.8), vec3(0.64, 0.6, -0.48), vec3(-0.48, 0.8, 0.36));
	vec3 p = part_position / grain_size;
	float pixel = max(length(dFdx(p)), length(dFdy(p)));
	float grain = 0.6 * faded_noise(turned_a * p, pixel) + 0.4 * faded_noise(turned_b * p * 1.9 + 17.3, pixel * 1.9);

	ALBEDO = colour.rgb * (1.0 + grain_strength * grain);
	METALLIC = metallic;
	ROUGHNESS = roughness;
}

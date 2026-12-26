// Where the rules' ground is drawn: Terrain3D's own way of laying its rings of triangles over the heights that it holds, with the farther rings' points gliding in between the nearer ones'.
// Taken from its extras/shaders/minimum.gdshader (Copyright 2023-2026 Cory Petkovsek, Roope Palmroos and contributors, MIT; client/addons/terrain_3d/LICENSE.txt), but for what this ground does
// not have: holes, a background of its own, and parts of a cell. The names that begin with a line are Terrain3D's, which gives them their values.

uniform vec3 _target_pos = vec3(0.0);
uniform float _mesh_size = 48.0;
uniform float _subdiv = 1.0;
uniform float _vertex_spacing = 1.0;
uniform float _vertex_density = 1.0;
uniform float _region_size = 1024.0;
uniform float _region_texel_size = 0.0009765625;
uniform int _region_map_size = 32;
uniform int _region_map[1024];
uniform highp sampler2DArray _height_maps : repeat_disable;

// The place in a region of a point of the grid, and which region it is.
ivec3 region_at(vec2 point) {
	vec2 whole = round(point);
	ivec2 place = clamp(ivec2(floor(whole * _region_texel_size)) + _region_map_size / 2, ivec2(0), ivec2(_region_map_size - 1));
	return ivec3(ivec2(mod(whole, _region_size)), max(_region_map[place.y * _region_map_size + place.x] - 1, 0));
}

// So far from the camera the ground is drawn into the sun's shadow map. What stands farther off weakens the sun itself (LandHorizon has the same number), as softly as it does for the ground: this map would
// let the shadow of a ridge a kilometre away creep up people with a sharp edge.
const float CASTS_METRES = 100.0;

// The ground ends where the rules' does; what is beyond is drawn by itself. In points of the grid: the first along x and z, and the last.
vec4 land_ends(bool casts) {
	vec2 first = land.xy - land.z;
	vec2 last = land.xy + land.z;
	if (casts) {
		first = clamp(_target_pos.xz - CASTS_METRES, first, last);
		last = clamp(_target_pos.xz + CASTS_METRES, first, last);
	}
	return vec4(first * _vertex_density + 0.5, last * _vertex_density - 0.5);
}

void vertex() {
	vec3 place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float scale = MODEL_MATRIX[0][0];
	float inverse_scale = 1.0 / scale;
	float farthest = max(abs(place.x - _target_pos.x), abs(place.z - _target_pos.z));
	float glides = smoothstep(0.0, 1.0, (farthest * inverse_scale - _mesh_size - 4.0) / (_mesh_size - 4.0));
	vec2 odd = fract(VERTEX.xz * 0.5) * 2.0;
	// The innermost ring goes from its own even pattern of triangles over into the others'.
	vec2 shift = (scale < _vertex_spacing / _subdiv + 1e-6)
		? mix(odd, vec2(odd.x, -odd.y), round(fract(round(mod(place.z * inverse_scale, 4.0)) * round(mod(place.x * inverse_scale, 4.0)) * 0.25)))
		: odd * round((fract(place.xz * 0.25 * inverse_scale) - 0.5) * 4.0);
	vec2 from = place.xz * _vertex_density;
	vec2 to = (place.xz - shift * scale) * _vertex_density;
	vec4 ends = land_ends(IN_SHADOW_PASS);
	vec2 first = ends.xy;
	vec2 last = ends.zw;
	// What lies wholly beyond is sunk out of sight: drawn in to the end it would stand there on edge, as a low wall. In the shadow map it is the wall that closes the body, down from its edge.
	vec2 past = max(first - from, from - last);
	bool is_beyond = max(past.x, past.y) > 2.0 * scale * _vertex_density;
	from = clamp(from, first, last);
	to = clamp(to, first, last);
	place.xz = mix(from, to, glides) * _vertex_spacing;
	place.y = mix(texelFetch(_height_maps, region_at(from), 0).r, texelFetch(_height_maps, region_at(to), 0).r, glides);
	place.y -= is_beyond ? 500.0 : 0.0;
	at = place;
	broad_ = textureLod(chance, at.xz / 211.0, 3.0);
	traits_ = vec4(0.5, 1.0, 0.0, 0.0);
	up = vec3(0.0, 1.0, 0.0);
	VERTEX = (VIEW_MATRIX * vec4(place, 1.0)).xyz;
	NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
}

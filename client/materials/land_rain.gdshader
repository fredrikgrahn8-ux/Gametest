shader_type spatial;
// Rain round the camera in the match (client/LandAir.cs gives the values). The drops are always the same, in a box that goes with the camera and that they come round in again; so they cost the processor nothing. A drop
// is seen as a thread of the sky's own light, and so against what is dark: in the open sky hardly at all. Lengths are in metres.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform, fog_disabled;

// The box: so far to each side, and so high.
const vec3 BOX = vec3(16.0, 11.0, 16.0);

uniform float raining = 0.0;
uniform float windy = 1.0;
// So far the wind has carried them, along x and z: added up a frame at a time, for the wind changes.
uniform vec2 carried = vec2(0.0);
// The sky's light in the air, that a drop shines with.
uniform vec3 light_in = vec3(0.5);
// How broad a pixel is at one metre.
uniform float pixel = 0.0014;

// How open each place at the outpost is to the sky (OutpostSky), where that has been given: no drop falls under a roof.
uniform bool sheltered = false;
uniform vec3 around_middle = vec3(0.0);
uniform sampler3D around : filter_linear, repeat_disable;
uniform vec3 around_from = vec3(0.0);
uniform vec3 around_size = vec3(1.0);

varying float seen;
varying float across;
varying float along;

void vertex() {
	// The vertex's own place is three numbers of chance and UV2 two more. UV: which side of the drop's thread, and which end.
	vec3 chance_ = VERTEX;
	float fast = mix(8.5, 11.5, UV2.x);
	vec3 falls = vec3(0.92 * 1.5 * windy, -fast, 0.39 * 1.5 * windy);
	vec3 place = chance_ * BOX + vec3(carried.x, -fast * TIME, carried.y);
	vec3 middle = CAMERA_POSITION_WORLD + vec3(0.0, 1.0, 0.0);
	place = middle + (fract((place - middle) / BOX) - 0.5) * BOX;
	float away = distance(place, CAMERA_POSITION_WORLD);
	vec3 way = normalize(falls);
	vec3 side = normalize(cross(way, normalize(CAMERA_POSITION_WORLD - place)) + vec3(1e-5, 0.0, 0.0));
	float broad = max(0.0014, 0.6 * pixel * away);
	float thread = mix(0.07, 0.24, UV2.y * UV2.y);
	place += side * (UV.x - 0.5) * 2.0 * broad + way * (UV.y - 0.5) * thread;
	across = UV.x * 2.0 - 1.0;
	along = UV.y;
	// Thinner than a pixel it is drawn a pixel broad and so much fainter; and none is seen at the box's end, nor before one's eyes.
	seen = step(fract(chance_.x * 37.0 + chance_.z * 91.0), raining) * min(0.0014 / broad, 1.0) * smoothstep(0.35, 1.3, away) * (1.0 - smoothstep(5.5, 8.0, away));
	if (sheltered) {
		vec3 there = (place - around_middle - around_from) / around_size;
		if (all(greaterThan(there, vec3(0.0))) && all(lessThan(there, vec3(1.0)))) {
			seen *= smoothstep(0.45, 0.7, textureLod(around, there, 0.0).r);
		}
	}
	VERTEX = (VIEW_MATRIX * vec4(place, 1.0)).xyz;
}

void fragment() {
	ALBEDO = light_in * seen * (1.0 - across * across) * smoothstep(0.0, 0.25, along) * (1.0 - smoothstep(0.6, 1.0, along)) * 0.62;
}

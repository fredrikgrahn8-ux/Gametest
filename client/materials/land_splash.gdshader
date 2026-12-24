shader_type spatial;
// Where the rain hits the match's ground (client/LandAir.cs gives the values): little crowns of water round the camera, each there for a quarter of a second and then again somewhere else. As the drops they are
// worked out here alone and cost the processor nothing, and they add light and hide nothing. Lengths are in metres.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform, fog_disabled;

#define LAND
#include "highland.gdshaderinc"

// The side of the square round the camera that they fall in.
const float BOX = 13.0;

uniform sampler2D ground_high : filter_linear, repeat_disable;
// The sky's light in the air.
uniform vec3 light_in = vec3(0.5);
// How broad a pixel is at one metre.
uniform float pixel = 0.0014;

varying float seen;
varying float age;
varying vec2 on;
varying flat float own;

void vertex() {
	// The vertex's own place is three numbers of chance and UV2 two more; UV says which corner it is.
	float clock = TIME * mix(3.2, 5.0, UV2.y) + VERTEX.y * 17.0;
	age = fract(clock);
	vec2 place = fract(VERTEX.xz + floor(clock) * vec2(0.754877, 0.569840)) * BOX;
	place = CAMERA_POSITION_WORLD.xz + (fract((place - CAMERA_POSITION_WORLD.xz) / BOX) - 0.5) * BOX;
	vec3 foot = vec3(place.x, textureLod(ground_high, land_at(place), 0.0).r + 0.008, place.y);
	float away = distance(foot, CAMERA_POSITION_WORLD);
	own = UV2.x;
	float size = mix(0.016, 0.042, own * own) * (0.45 + 0.75 * age);
	float drawn = max(size, 1.2 * pixel * away);
	vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), CAMERA_POSITION_WORLD - foot) + vec3(1e-5, 0.0, 0.0));
	on = vec2(UV.x * 2.0 - 1.0, UV.y);
	seen = step(fract(VERTEX.x * 37.0 + VERTEX.z * 91.0), raining) * (1.0 - age) * size / drawn * (1.0 - smoothstep(3.5, 6.0, away));
	VERTEX = (VIEW_MATRIX * vec4(foot + side * on.x * drawn + vec3(0.0, on.y * drawn, 0.0), 1.0)).xyz;
}

void fragment() {
	// A crown seen from the side: a thin bowl that is thrown up and out, in drops at its brim.
	float out_there = length(on);
	float bowl = (1.0 - smoothstep(0.0, 0.2, abs(out_there - 0.72))) * smoothstep(0.0, 0.25, abs(on.x));
	float drops = 0.45 + 0.55 * sin(atan(on.y + 1e-5, on.x) * 15.0 + own * 40.0);
	ALBEDO = light_in * seen * 1.2 * max(bowl * drops, 0.6 * (1.0 - smoothstep(0.0, 0.22, length(on * vec2(1.0, 2.2)))) * (1.0 - age));
}

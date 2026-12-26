shader_type spatial;
// Tide World in the highland's sky (client/HighlandSky.cs gives the values): shallow seas under white weather, lit from where we are lit from. It is drawn on a square of its own before the sky and behind the
// clouds, as wide everywhere in the picture: so wide a view as the match's draws out what is near its edge, and a small globe there would be an egg.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;

#include "highland_cloud.gdshaderinc"

uniform vec3 to_sun = vec3(0.0, 1.0, 0.0);
// The way to it, and the sine of the angle from its middle to its edge.
uniform vec3 way = vec3(0.9, 0.3, 0.1);
uniform float size = 0.0145;
// Behind the farthest ridge.
uniform float metres = 8200.0;

varying vec2 on;
varying float pixel; // how much of its radius a pixel is

void vertex() {
	on = VERTEX.xy * 1.1;
	vec4 middle = PROJECTION_MATRIX * VIEW_MATRIX * vec4(CAMERA_POSITION_WORLD + way * metres, 1.0);
	vec2 wide = size * vec2(PROJECTION_MATRIX[0][0], PROJECTION_MATRIX[1][1]);
	middle.xy += on * wide * middle.w;
	pixel = 2.0 / (VIEWPORT_SIZE.y * abs(wide.y));
	POSITION = middle;
}

void fragment() {
	float out_there = length(on);
	float there = 1.0 - smoothstep(1.0 - pixel, 1.0 + pixel, out_there);
	vec3 right = normalize(INV_VIEW_MATRIX[0].xyz - way * dot(INV_VIEW_MATRIX[0].xyz, way));
	vec3 out_ = on.x * right + on.y * cross(right, way) - sqrt(max(1.0 - out_there * out_there, 0.0)) * way;
	float weather = textureLod(chance, out_.xy * 0.34 + 0.21 * out_.z, 1.0).x * 0.65 + textureLod(chance, out_.zy * vec2(0.7, 1.5) + 0.3, 1.0).y * 0.35;
	vec3 tone = mix(vec3(0.12, 0.4, 0.46), vec3(0.95, 0.97, 0.95), smoothstep(0.42, 0.6, weather));
	// As the sky has it for the giant: the air's own light lies over it by day, and yet its dark side is dark.
	float hides = mix(0.64, 0.5, night);
	ALBEDO = tone * smoothstep(-0.06, 0.5, dot(out_, to_sun)) * mix(vec3(0.7, 0.66, 0.6), vec3(0.6, 0.59, 0.57), max(night, 0.6 * low)) / hides;
	ALPHA = there * hides * mix(0.45, 1.0, smoothstep(-0.02, 0.32, way.y)) * (1.0 - overcast);
}

shader_type spatial;
// The dark that a body makes on the ground by its own feet (client/LandFeet.cs gives the values): a box round the feet, through which all that stands or lies in it is seen darker. It is laid over what is drawn and changes
// nothing of what the ground is: how rough or how wet it is, the sky and the lamps are mirrored there as sharply as beside it, and only less brightly. Lengths are in metres.
render_mode unshaded, blend_mul, depth_test_disabled, depth_draw_never, cull_front, shadows_disabled, fog_disabled;

uniform sampler2D depths : hint_depth_texture, filter_nearest, repeat_disable;

// How much of it is seen, 0 to 1, and how much of what is seen is lost in each metre of the way: the match's own haze lies before it as before the one who stands there.
uniform float share = 0.0;
uniform float haze = 0.0;

// Others who stand so near that their dark meets this one's. What is nearest to whom is his alone: where two stand close it is no darker than under one.
instance uniform vec3 beside = vec3(1e5);
instance uniform vec3 beside_too = vec3(1e5);
instance uniform vec3 beside_last = vec3(1e5);

// So far out it goes, and so dark it is in the middle.
const float METRES = 1.0;
const float DARKEST = 0.8;

varying flat vec3 feet;
varying flat mat3 lies; // the ground's own way there: along it, up from it

float off_from(vec3 other, vec3 at) {
	vec3 off = (at - other) * lies;
	return dot(off.xz, off.xz);
}

void vertex() {
	feet = MODEL_MATRIX[3].xyz;
	lies = mat3(MODEL_MATRIX);
}

void fragment() {
	float depth = texture(depths, SCREEN_UV).r;
	if (depth <= 0.0) {
		discard;
	}
	vec4 behind = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec3 seen = behind.xyz / behind.w;
	vec3 at = (INV_VIEW_MATRIX * vec4(seen, 1.0)).xyz;
	vec3 off = (at - feet) * lies;
	float away = length(seen);
	float round = dot(off.xz, off.xz);
	float own = step(round, min(off_from(beside, at), min(off_from(beside_too, at), off_from(beside_last, at))));
	float left = max(1.0 - round / (METRES * METRES), 0.0);
	// It is the ground's: gravel's height over it there is as good as none, and a wall, a crate or a leg is as light as ever. Far off it is a few pixels and is let go.
	float low = (1.0 - smoothstep(0.04, 0.14, off.y)) * smoothstep(-0.35, -0.2, off.y);
	ALBEDO = vec3(1.0 - own * share * DARKEST * left * sqrt(left) * low * exp(-haze * away) * (1.0 - smoothstep(60.0, 85.0, away)));
}

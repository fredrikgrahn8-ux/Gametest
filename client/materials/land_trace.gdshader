shader_type spatial;
// A footprint in the match's highland (client/TraceView.cs gives the values): a sole and a heel, pressed dark into the ground, at the same place, size and freshness as the plain one. It is taken to be as much nearer to the eye
// as the grass is high, so that blades before it do not hide it: what lies here is there to be followed.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// How fresh it is, 0 to 1.
instance uniform float fresh = 1.0;
uniform float grass_metres = 0.4;

void vertex() {
	vec4 there = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	POSITION = PROJECTION_MATRIX * there;
	vec4 nearer = PROJECTION_MATRIX * vec4(there.xyz * max(1.0 - grass_metres / max(length(there.xyz), 0.01), 0.3), 1.0);
	POSITION.z = nearer.z / nearer.w * POSITION.w;
}

void fragment() {
	vec2 at = (UV - 0.5) * vec2(0.15, 0.30);
	float sole = length((at + vec2(0.0, 0.045)) / vec2(0.056, 0.1));
	float heel = length((at - vec2(0.0, 0.1)) / vec2(0.046, 0.046));
	float pressed = 1.0 - smoothstep(0.78, 1.08, min(sole, heel));
	// The ridges of the sole.
	pressed *= 0.86 + 0.14 * step(0.45, fract(at.y * 52.0));
	ALBEDO = vec3(0.016, 0.012, 0.009);
	ALPHA = fresh * pressed;
}

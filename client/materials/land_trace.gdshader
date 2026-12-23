shader_type spatial;
// A footprint in the match's highland (client/TraceView.cs gives the values): a sole and a heel, pressed dark into the ground, at the same place, size and freshness as the plain one. It is taken to be as much nearer to the eye
// as the grass is high, so that blades before it do not hide it: what lies here is there to be followed.
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// How fresh it is, 0 to 1.
instance uniform float fresh = 1.0;
uniform float grass_metres = 0.4;

// The ground is busy where the plain one is even: so round the print, which has the rules' own size, what it pressed down with it is dark too, this much farther out.
const float WIDER = 1.9;

varying vec2 at;

void vertex() {
	at = (UV - 0.5) * vec2(0.15, 0.30) * WIDER;
	vec4 there = MODELVIEW_MATRIX * vec4(VERTEX * WIDER, 1.0);
	POSITION = PROJECTION_MATRIX * there;
	vec4 nearer = PROJECTION_MATRIX * vec4(there.xyz * max(1.0 - grass_metres / max(length(there.xyz), 0.01), 0.3), 1.0);
	POSITION.z = nearer.z / nearer.w * POSITION.w;
}

void fragment() {
	float sole = length((at + vec2(0.0, 0.045)) / vec2(0.056, 0.1));
	float heel = length((at - vec2(0.0, 0.1)) / vec2(0.046, 0.046));
	float pressed = 1.0 - smoothstep(0.8, 1.1, min(sole, heel));
	// The ridges of the sole.
	pressed *= 0.88 + 0.12 * step(0.45, fract(at.y * 52.0));
	float round_ = 1.0 - smoothstep(0.45, 1.0, length(at / (vec2(0.075, 0.15) * WIDER)));
	ALBEDO = vec3(0.011, 0.008, 0.006);
	// 0.6 is the freshest that there is: see TraceLook.
	ALPHA = min(fresh / 0.6, 1.0) * max(0.93 * pressed, 0.5 * round_);
}

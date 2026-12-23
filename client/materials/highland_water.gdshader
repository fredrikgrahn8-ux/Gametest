shader_type spatial;
// The highland place's tarn (client/PlaceTarn.cs gives the values): still water that mirrors the sky, dark where one looks down into it, and clear at the shore. Lengths are in metres.
render_mode blend_mix, depth_draw_never, cull_back, shadows_disabled;

#include "highland.gdshaderinc"

// How high the ground is: see highland.gdshaderinc for how far it goes.
uniform sampler2D ground_high : filter_linear, repeat_disable;

varying vec3 at;

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float deep = at.y - textureLod(ground_high, at.xz / (2.0 * SUNLIT_METRES) + 0.5, 0.0).r;
	float ragged = texture(chance, at.xz / 9.0).x - 0.5;
	// The wind has hold of it in places, and leaves it like glass in others.
	float stirred = ramp(0.45, 0.8, gust_over(at.xz)) * 0.9 + 0.1;
	vec2 ripple = texture(chance, (at.xz - WIND * TIME * 0.35) / 2.7).xy + texture(chance, (at.zx + WIND * TIME * 0.2) / 1.1).zw - 1.0;
	NORMAL = normalize((VIEW_MATRIX * vec4(ripple.x * 0.05 * stirred, 1.0, ripple.y * 0.05 * stirred, 0.0)).xyz);
	ALBEDO = mix(vec3(0.05, 0.045, 0.03), vec3(0.008, 0.012, 0.013), ramp(0.05, 0.6, deep));
	ROUGHNESS = 0.05 + 0.12 * stirred;
	SPECULAR = 0.5;
	ALPHA = ramp(0.0, 0.14, deep + 0.12 * ragged) * 0.96;
}

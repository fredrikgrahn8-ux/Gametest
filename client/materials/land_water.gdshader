shader_type spatial;
// The fjord by the rules' ground (client/LandSurface.cs gives the values): water at the height that the rules have it, dark where it is deep, clear at the shore, with small waves that the wind makes and drops in it
// when it rains. Lengths are in metres.
render_mode blend_mix, depth_draw_never, cull_back, shadows_disabled;

#define LAND
#include "highland.gdshaderinc"
#include "land_weather.gdshaderinc"

// How high the rules' ground is; beyond it the water is deep.
uniform sampler2D ground_high : filter_linear, repeat_disable;

varying vec3 at;

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 there = land_at(at.xz);
	bool known = max(abs(there.x - 0.5), abs(there.y - 0.5)) < 0.4995;
	float deep = known ? at.y - textureLod(ground_high, there, 0.0).r : 6.0;
	float far_ = length(VERTEX);
	float stirred = 0.35 + 0.65 * ramp(0.35, 0.8, gust_over(at.xz * 0.35));
	vec2 waves = (texture(chance, (at.xz - gusts_gone * 0.22) / 7.3).xy + texture(chance, (at.zx + gusts_gone.yx * 0.13) / 2.9).zw - 1.0) * (1.0 - ramp(60.0, 420.0, far_));
	waves += (texture(chance, (at.xz - gusts_gone * 0.3) / 47.0).yz - 0.5) * 0.5 * (1.0 - ramp(400.0, 2200.0, far_));
	if (raining > 0.0 && far_ < 26.0) {
		waves += 4.0 * raining * (1.0 - ramp(9.0, 26.0, far_)) * rings(at.xz);
	}
	NORMAL = normalize((VIEW_MATRIX * vec4(waves.x * 0.09 * stirred, 1.0, waves.y * 0.09 * stirred, 0.0)).xyz);
	ALBEDO = mix(vec3(0.045, 0.046, 0.034), vec3(0.006, 0.014, 0.018), ramp(0.05, 1.6, deep));
	ROUGHNESS = 0.05 + 0.1 * stirred + 0.13 * ramp(100.0, 1500.0, far_);
	SPECULAR = 0.5;
	float ragged = texture(chance, at.xz / 6.0).x - 0.5;
	// A thin white edge where it comes in over the shingle.
	float foam = ramp(0.16, 0.06, deep + 0.09 * ragged + 0.03 * sin(TIME * 0.9 + 6.0 * ragged)) * ramp(-0.02, 0.05, deep + 0.05 * ragged) * ramp(0.42, 0.62, texture(chance, at.xz / 1.7 + 0.02 * waves).w);
	ALBEDO = mix(ALBEDO, vec3(0.5), 0.5 * foam);
	ALPHA = clamp(ramp(0.0, 0.35, deep) * 0.97 + 0.4 * foam, 0.0, 1.0);
}

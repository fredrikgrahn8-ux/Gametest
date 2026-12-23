shader_type spatial;
// The bench's ground: flat, in the valley's sand or in grass's green, so that a thing is seen against what it will stand on.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform vec4 colour : source_color = vec4(0.4, 0.32, 0.22, 1.0);
uniform vec4 other_colour : source_color = vec4(0.47, 0.39, 0.28, 1.0);
// WearNoise's four numbers of chance.
uniform sampler3D chance : filter_linear, repeat_enable;
// What stands on it keeps the sky's light away: half its sides along x and z, and how much.
uniform vec3 shaded = vec3(0.0);
// How dark the ground is right at the foot of what stands flat on it, where not even the sun gets in under.
uniform float touched = 0.0;

// What has fallen from a torch on two opposite sides: how far out along x and how wide it lies there, how far along z to either side, and how much.
uniform vec4 spattered = vec4(0.0);

varying vec2 at;

vec4 noise(vec2 p, float layer, float pixel, float width) {
	float gone = clamp((pixel / width - 0.3) / 0.9, 0.0, 1.0);
	return gone < 1.0 ? mix(textureLod(chance, vec3(p / width / 32.0, layer), 0.0), vec4(0.5), gone) : vec4(0.5);
}

void vertex() {
	at = VERTEX.xz;
}

void fragment() {
	// Between a pixel's length and its breadth, or all is smeared a few steps away.
	float pixel = sqrt(length(dFdx(at)) * length(dFdy(at)));
	mat2 turned = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	vec4 broad = noise(at, 0.1, pixel, 7.0);
	vec4 patch_ = noise(turned * at, 0.3, pixel, 1.3);
	vec4 lump = noise(at.yx, 0.5, pixel, 0.16);
	vec4 grain = noise(turned * at.yx, 0.7, pixel, 0.022);
	vec4 grit = noise(at, 0.85, pixel, 0.006);
	float mixed = 0.35 * broad.x + 0.35 * patch_.x + 0.3 * lump.x;
	vec3 tone = mix(colour.rgb, other_colour.rgb, smoothstep(0.35, 0.65, mixed));
	tone *= 0.86 + 0.14 * (lump.y + patch_.y) + 0.4 * (grain.x - 0.5) + 0.45 * (grit.x - 0.5);
	vec2 away = max(abs(at) - shaded.xy, vec2(0.0));
	AO = 1.0 - shaded.z * (1.0 - smoothstep(0.0, 0.35 * max(shaded.x, shaded.y) + 0.05, length(away)));
	AO_LIGHT_AFFECT = 0.0;
	if (spattered.w > 0.0) {
		// Sand burnt dark in the middle, and single sparks round it.
		vec2 off = vec2(abs(at.x) - spattered.x, at.y) / spattered.yz;
		float near_it = clamp(1.0 - length(off), 0.0, 1.0);
		float dark = smoothstep(0.15, 1.0, near_it + 0.9 * (lump.x - 0.5) + 0.6 * (patch_.z - 0.5));
		float sparks = smoothstep(0.7, 0.76, 0.75 * grain.y + 0.25 * grit.y + 0.14 * near_it) * smoothstep(0.0, 0.3, near_it);
		tone *= 1.0 - spattered.w * max(0.5 * dark, 0.7 * sparks);
	}
	ALBEDO = tone * (1.0 - touched * exp(-length(away) * 55.0));
	ROUGHNESS = 0.95;
	SPECULAR = 0.2;
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(0.3 * (lump.z - 0.5) + 0.35 * (grain.z - 0.5) + 0.3 * (grit.z - 0.5), 0.0, 0.3 * (lump.w - 0.5) + 0.35 * (grain.w - 0.5) + 0.3 * (grit.w - 0.5), 0.0)).xyz);
}

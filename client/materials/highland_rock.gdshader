shader_type spatial;
// The highland place's rocks (client/PlaceGrowth.cs gives the values): the ground's own granite and red rock, laid against each side, with what the weather has done to
// them: lichen where the wind and the rain come from, moss in the lee, turf on ledges, and earth at the foot. Lengths are in metres.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_lambert, specular_schlick_ggx;

#include "highland.gdshaderinc"

// The ground's pictures: see highland_ground.gdshader.
uniform sampler2DArray colours : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray forms : filter_linear_mipmap_anisotropic, repeat_enable;

varying vec3 at;
varying vec3 facing;
varying vec4 traits_; // how high over the ground in one and a half metres, the rock's own chance, how much of the red rock it is, and how open it is
varying float sun_seen;

void vertex() {
	at = VERTEX;
	facing = NORMAL;
	traits_ = COLOR;
	sun_seen = sun_over(at.xz);
}

void light() {
	float falls = max(dot(NORMAL, LIGHT), 0.0) * ATTENUATION;
	DIFFUSE_LIGHT += falls * LIGHT_COLOR / PI * (LIGHT_IS_DIRECTIONAL ? max(sun_seen, 0.0) : 1.0);
}

void fragment() {
	vec3 n = normalize(facing);
	// A varying leaves its own ends a little at a form's edge, where that is smoothed.
	vec4 traits = clamp(traits_, 0.0, 1.0);
	float red = step(0.5, traits.b);
	// Against the side that it faces most. How fast that changes over a pixel is taken from the place itself, so that no line shows where two sides meet.
	vec3 lies = abs(n);
	vec2 flat_;
	vec2 right;
	vec2 down;
	vec3 along;
	vec3 upwards;
	vec3 dx = dFdx(at);
	vec3 dy = dFdy(at);
	if (lies.y > max(lies.x, lies.z)) {
		flat_ = at.xz;
		right = dx.xz;
		down = dy.xz;
		along = vec3(1.0, 0.0, 0.0);
		upwards = vec3(0.0, 0.0, -1.0);
	} else if (lies.x > lies.z) {
		flat_ = vec2(at.z, -at.y);
		right = vec2(dx.z, -dx.y);
		down = vec2(dy.z, -dy.y);
		along = vec3(0.0, 0.0, 1.0);
		upwards = vec3(0.0, 1.0, 0.0);
	} else {
		flat_ = vec2(at.x, -at.y);
		right = vec2(dx.x, -dx.y);
		down = vec2(dy.x, -dy.y);
		along = vec3(1.0, 0.0, 0.0);
		upwards = vec3(0.0, 1.0, 0.0);
	}
	float scale = mix(0.55, 0.3, red);
	// Each rock is from another place in the bedrock.
	vec3 where = vec3(flat_ * scale + vec2(traits.g * 7.3, traits.g * 3.1), 4.0 + red);
	vec4 colour = textureGrad(colours, where, right * scale, down * scale);
	vec4 form = textureGrad(forms, where, right * scale, down * scale);
	vec4 lump = texture(chance, (flat_ + vec2(traits.g * 19.0)) * 0.21) - 0.5;
	vec4 fine = texture(chance, (flat_ + vec2(traits.g * 5.0)) * 0.9) - 0.5;

	vec3 tone = colour.rgb * mix(0.72 + 0.6 * traits.g, 0.62 + 0.75 * traits.g, red) * (1.0 + 0.5 * lump.x);
	float high = traits.r * 1.5;
	float weather = dot(n, normalize(vec3(-WIND.x, 0.55, -WIND.y)));
	// Pale lichen in rings and a few spots of orange where the weather comes from; dark moss low down in the lee.
	float lichen = ramp(0.05, 0.13, 0.35 * fine.x + 0.3 * lump.y + 0.3 * weather - 0.12) * ramp(0.05, 0.3, high) * (1.0 - 0.6 * red);
	float orange_ = ramp(0.24, 0.3, 0.7 * fine.z + 0.25 * weather - 0.05) * ramp(0.1, 0.4, high) * (1.0 - red);
	tone = mix(tone, vec3(0.27, 0.28, 0.22) * (1.0 + 0.8 * fine.y), 0.6 * lichen);
	tone = mix(tone, vec3(0.3, 0.17, 0.045), 0.4 * orange_);
	// Water has run down the red edge from every ledge.
	float run = red * ramp(0.02, 0.3, texture(chance, vec2((at.x - at.z) * 0.21, at.y * 0.025)).y - 0.5) * (1.0 - ramp(0.5, 0.8, n.y));
	tone *= 1.0 - 0.45 * run;
	float moss = ramp(0.0, 0.2, 0.5 * lump.z + 0.4 * fine.w - 0.22 * weather + 0.16 * n.y - 0.5 * high) * (1.0 - 0.75 * red);
	tone = mix(tone, vec3(0.125, 0.12, 0.055) * (1.0 + 0.9 * fine.x), 0.62 * moss);
	// On the ledges of the edge there is turf where earth has come to lie.
	float turf = red * ramp(0.8, 0.95, n.y + 0.35 * lump.y) * ramp(0.35, 0.6, high) * ramp(-0.1, 0.1, lump.x + 0.3 * fine.y);
	tone = mix(tone, vec3(0.15, 0.125, 0.06) * (1.0 + 0.8 * fine.z), turf);
	// Rain has washed earth up against its foot.
	float earthy = (1.0 - ramp(0.0, 0.16, high + 0.1 * fine.x)) * 0.75;
	tone = mix(tone, vec3(0.11, 0.084, 0.052), earthy);
	// The red one is dusty and brown rather than red, some of it more than the rest: the orange that hands take hold of is the only bright colour here.
	tone = mix(tone, dot(tone, vec3(0.4, 0.4, 0.2)) * vec3(1.36, 0.86, 0.58), red * (0.4 + 0.5 * traits.g));
	ALBEDO = tone;
	float soft = max(moss, turf);
	vec2 turned = (form.rg * 2.0 - 1.0) * mix(1.6, 1.3, red) * (1.0 - 0.6 * soft);
	NORMAL = normalize((VIEW_MATRIX * vec4(n + along * turned.x + upwards * turned.y, 0.0)).xyz);
	ROUGHNESS = 1.0;
	SPECULAR = 0.2;
	AO = form.a * traits.a * mix(0.6, 1.0, ramp(-0.02, 0.3, high));
	AO_LIGHT_AFFECT = 0.15;
}

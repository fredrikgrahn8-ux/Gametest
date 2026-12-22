shader_type spatial;
// The highland place's ground (client/PlaceGround.cs gives the values): six measured surfaces, that follow the slope, the hollows and chance, each
// laid over the next by its own height, so that stones stick up out of earth and grass creeps in between gravel. At each point the two that
// weigh the most are drawn and no more, for each asks for the graphics card twice. Lengths are in metres, and all follows the world and not the form.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_lambert, specular_schlick_ggx;

// One picture a surface, in the order below: colour with height, and normal's x and y with roughness and how open it is.
uniform sampler2DArray colours : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray forms : filter_linear_mipmap_anisotropic, repeat_enable;
// HighlandNoise's four fields of chance.
uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
// 1 where the form itself says nothing of the ground it lies on, as the earth that has gathered on a thing's feet: then it is earth.
uniform float only_earth = 0.0;
// What stands on the ground and keeps the light of the sky away: the place along x and z, how far out it stands, and how much. And the silo:
// its middle along x and z, and its own direction x along those two.
const int STANDING = 4;
uniform vec4 standing[STANDING];
uniform vec4 silo = vec4(0.0, 0.0, 1.0, 0.0);
uniform float silo_shades = 0.0;

const float GRANITE = 4.0;
// The mean of each picture's colour, in its own order, as the light sees it.
const vec3 MEAN[6] = vec3[6](vec3(0.205, 0.165, 0.082), vec3(0.088, 0.082, 0.04), vec3(0.125, 0.092, 0.062), vec3(0.175, 0.163, 0.144), vec3(0.19, 0.183, 0.168), vec3(0.215, 0.108, 0.068));

varying vec3 at;
varying vec3 up;
varying vec3 traits; // how much of a hollow it is, how open to the sky, and how much of the red rock is bare
varying vec4 broad; // chance in lumps of a hundred metres

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	up = normalize(mat3(MODEL_MATRIX) * NORMAL);
	traits = mix(COLOR.rgb, vec3(0.5, 1.0, 0.0), only_earth);
	broad = textureLod(chance, at.xz / 211.0, 0.0);
}

// From 0 at one value to 1 at the other.
float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

// Puts a surface in its place among the two that weigh the most: its weight, its number, its repeats in a metre, and how much its bumps turn the light.
void consider(vec4 one, inout vec4 first, inout vec4 second) {
	if (one.x > first.x) {
		second = first;
		first = one;
	} else if (one.x > second.x) {
		second = one;
	}
}

// Where on its picture a surface is read. Rock on a steep side is laid against that side, everything else on the ground.
// The rows of a picture's repeats are bent a little, so that none runs straight.
vec3 laid(vec4 one, vec3 facing) {
	vec2 flat_ = at.xz + 7.0 * broad.wz;
	if (one.y >= GRANITE && facing.y < 0.8) {
		flat_ = abs(facing.x) > abs(facing.z) ? vec2(at.z, -at.y) : vec2(at.x, -at.y);
	}
	return vec3(flat_ * one.z, one.y);
}

void fragment() {
	vec3 facing = normalize(up);
	vec4 lump = texture(chance, (mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * at.xz) / 23.0) - 0.5;
	float hollow = traits.r * 2.0 - 1.0;
	float steep = 1.0 - facing.y;
	// What the wind takes hold of loses its grass, and wet gathers in the hollows.
	float bare = lump.x + 0.7 * (broad.x - 0.5) - 1.1 * hollow;
	vec4 first = vec4(0.62 - 1.7 * steep, 0.0, 0.42, 1.1);
	vec4 second = vec4(-1.0, 0.0, 0.42, 1.0);
	consider(vec4(0.36 + 1.6 * min(hollow, 0.3) + 1.0 * lump.y + 0.7 * lump.z + 0.8 * (broad.y - 0.5) - 4.5 * steep - 1.5 * traits.b, 1.0, 0.45, 1.1), first, second);
	consider(vec4(0.27 + 1.15 * bare + 1.2 * ramp(0.04, 0.16, steep) - 0.5 * ramp(0.16, 0.3, steep), 2.0, 0.62, 0.9), first, second);
	consider(vec4(0.11 + 1.5 * bare + 0.5 * lump.z + 0.8 * ramp(0.06, 0.18, steep), 3.0, 0.47, 0.95), first, second);
	consider(vec4(-0.1 + 3.4 * ramp(0.16, 0.42, steep) + 1.1 * ramp(0.27, 0.42, lump.w) + 0.4 * bare - 4.0 * traits.b, 4.0, 0.27, 1.5), first, second);
	consider(vec4((traits.b - 0.22) * 6.0 + lump.x, 5.0, 0.26, 1.2), first, second);
	if (only_earth > 0.5) {
		first = vec4(3.0, 2.0, 0.62, 0.9);
	}

	vec3 where = laid(first, facing);
	vec4 colour = texture(colours, where);
	vec4 form = texture(forms, where);
	float bumps = first.w;
	float ahead = first.x - second.x;
	float share = 0.0;
	if (ahead < 0.35) {
		where = laid(second, facing);
		vec4 other = texture(colours, where);
		// Where they weigh the same both are seen, each as high as it is; so that nothing jumps where they change places.
		share = ramp(-0.12, 0.12, (other.a - colour.a) * 0.5 - ahead);
		form = mix(form, texture(forms, where), share);
		colour = mix(colour, other, share);
		bumps = mix(bumps, second.w, share);
	}

	float from_here = length(VERTEX);
	// Where a picture's repeats would be seen many at once, most of what differs within it is taken away, and what is left is chance's.
	vec3 mean = mix(MEAN[int(first.y)], MEAN[int(max(second.y, 0.0))], share);
	colour.rgb = mix(colour.rgb, mean, 0.65 * ramp(14.0, 60.0, from_here) * (1.0 - ramp(3.5, 4.5, first.y)));
	if (from_here > 350.0) {
		// So far away a stone is less than a pixel. The mountains get their crags from the granite's bumps instead, as large as crags are.
		float far_ = ramp(350.0, 900.0, from_here);
		vec4 crags = texture(forms, vec3(at.xz / 410.0, GRANITE)) * 0.5 + texture(forms, vec3(at.zx / 1130.0, GRANITE)) * 0.5;
		form = mix(form, vec4(crags.rg, 0.95, crags.a), far_);
		bumps = mix(bumps, 3.2 * ramp(0.02, 0.2, steep) + 0.6, far_);
	}

	ALBEDO = colour.rgb * (0.7 + 0.6 * broad.z) * (1.0 + 0.45 * lump.w);
	vec2 turned = (form.rg * 2.0 - 1.0) * bumps;
	NORMAL = normalize((VIEW_MATRIX * vec4(facing + vec3(turned.x, 0.0, -turned.y), 0.0)).xyz);
	ROUGHNESS = 0.45 + 0.55 * form.b;
	SPECULAR = 0.2;
	float shade = form.a * mix(0.55, 1.0, traits.g);
	if (from_here < 90.0) {
		// Under the silo little is seen of the sky, and least where a foot stands on the ground; and so for the rest.
		vec2 from_silo = at.xz - silo.xy;
		vec2 own = abs(vec2(dot(from_silo, silo.zw), dot(from_silo, vec2(-silo.w, silo.z))));
		float beside = length(max(own - vec2(1.35), vec2(0.0)));
		shade *= 1.0 - silo_shades * (0.62 * (1.0 - smoothstep(0.0, 1.7, beside)) + 0.38 * exp(-7.0 * max(length(own - vec2(1.37)) - 0.12, 0.0)));
		for (int i = 0; i < STANDING; i++) {
			shade *= 1.0 - standing[i].w * (1.0 - smoothstep(0.4, 1.7, length(at.xz - standing[i].xy) / max(standing[i].z, 0.01)));
		}
	}
	AO = shade;
	AO_LIGHT_AFFECT = 0.15;
}

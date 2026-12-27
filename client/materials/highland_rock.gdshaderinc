// The highland place's scanned rock (client/PlaceRocks.cs gives the values): the red cliff (CLIFF), the stones in bulk, and the gravel at one's feet (GRAVEL). Their pictures hold the colour
// with how open a place is to the sky, and which way the scan itself faced there, as the form stands before it is turned: so the light falls on all that was scanned, however few
// triangles are left of it. Over that is what ties it to this place: earth and dust at its foot, turf on its ledges, lichen where the weather comes from. Lengths are in metres.

#include "highland.gdshaderinc"

uniform sampler2D colours : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D forms : filter_linear_mipmap_anisotropic, repeat_disable;
// How high the ground is: see highland.gdshaderinc for how far it goes.
uniform sampler2D ground_high : filter_linear, repeat_disable;
#ifdef CLIFF
// The ground's own pictures of red rock, for what is finer on the cliff than its scan has: see highland_ground.gdshaderinc.
uniform sampler2DArray fine_colours : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray fine_forms : filter_linear_mipmap_anisotropic, repeat_enable;
#endif
// How low the sun is: the red of the rock and that of the light would be too much together.
uniform float low = 0.0;
#ifdef GRAVEL
// Where small stones begin to be taken away, one after the other, and where the last is gone.
uniform float near_metres = 3.0;
uniform float gone_metres = 17.0;
#endif

const vec3 GRANITE = vec3(0.15, 0.139, 0.121);
const vec3 RED = vec3(0.156, 0.083, 0.051);
#ifdef GRAVEL
const float SOFTER = 0.9;
#else
const float SOFTER = 0.3;
#endif
// The mean of the stones' picture.
const float MEAN = 0.34;

varying vec3 at;
varying float over; // how high over the ground
varying float sun_seen;
varying flat vec4 own; // its number of chance, how much of the red rock it is, its place in the order, its size
varying flat vec3 first_way;
varying flat vec3 second_way;
varying flat vec3 third_way;

void vertex() {
#ifdef CLIFF
	own = vec4(0.5, 1.0, 0.0, 5.0);
#else
	own = INSTANCE_CUSTOM;
#endif
	// Its three ways, each by how much smaller it is made along it: a normal is turned so.
	first_way = MODEL_MATRIX[0].xyz / dot(MODEL_MATRIX[0].xyz, MODEL_MATRIX[0].xyz);
	second_way = MODEL_MATRIX[1].xyz / dot(MODEL_MATRIX[1].xyz, MODEL_MATRIX[1].xyz);
	third_way = MODEL_MATRIX[2].xyz / dot(MODEL_MATRIX[2].xyz, MODEL_MATRIX[2].xyz);
#ifdef GRAVEL
	// Only here is the form itself changed: a shader that does so is asked again for each shadow and for the depths, which costs.
	float away = distance(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD);
	float left = pow(near_metres / max(away, near_metres), 1.2) * (1.0 - ramp(0.5 * gone_metres, gone_metres, away));
	VERTEX *= clamp((left * 1.25 - own.z) * 5.0, 0.0, 1.0);
#endif
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = at.y - textureLod(ground_high, land_at(at.xz), 0.0).r;
	sun_seen = sun_over(at.xz);
}

void light() {
	float falls = max(dot(NORMAL, LIGHT), 0.0) * ATTENUATION;
	DIFFUSE_LIGHT += falls * LIGHT_COLOR / PI * (LIGHT_IS_DIRECTIONAL ? max(sun_seen, 0.0) : 1.0);
}

void fragment() {
	// A little softer than the picture asks for: what is finer than a pixel glitters when the camera turns, and most on the smallest.
	vec4 colour = texture(colours, UV, SOFTER);
	vec3 form = texture(forms, UV, SOFTER).xyz * 2.0 - 1.0;
	vec3 n = normalize(form.x * first_way + form.y * second_way + form.z * third_way);
	float red = clamp(own.y, 0.0, 1.0);
	// Against the side that it faces most, for what is laid over it.
	vec2 flat_ = abs(n.y) > 0.7 ? at.xz : vec2(at.x - at.z, at.y);
	vec4 lump = texture(chance, (flat_ + vec2(own.x * 19.0)) * 0.21) - 0.5;
	vec4 fine = texture(chance, (flat_ + vec2(own.x * 5.0)) * 0.9) - 0.5;
	vec3 tone;
#ifdef CLIFF
	vec3 dx = dFdx(at);
	vec3 dy = dFdy(at);
	tone = pow(colour.rgb / vec3(0.25, 0.132, 0.085), vec3(1.15)) * vec3(0.15, 0.077, 0.044) * (1.0 + 0.55 * lump.x);
	float near = 1.0 - ramp(9.0, 24.0, length(VERTEX));
	if (near > 0.0) {
		// Laid against the side it faces most: from above, from the one side or from the other.
		vec3 lies = abs(n);
		bool above = lies.y > max(lies.x, lies.z);
		bool aside = lies.x > lies.z;
		vec2 where = above ? at.xz : aside ? vec2(at.z, -at.y) : vec2(at.x, -at.y);
		vec2 right = above ? dx.xz : aside ? vec2(dx.z, -dx.y) : vec2(dx.x, -dx.y);
		vec2 down = above ? dy.xz : aside ? vec2(dy.z, -dy.y) : vec2(dy.x, -dy.y);
		vec4 fine_colour = textureGrad(fine_colours, vec3(where * 0.31, 5.0), right * 0.31, down * 0.31);
		vec4 fine_form = textureGrad(fine_forms, vec3(where * 0.31, 5.0), right * 0.31, down * 0.31);
		vec2 turned = (fine_form.rg * 2.0 - 1.0) * 1.8 * near;
		n = normalize(n + (above ? vec3(turned.x, 0.0, -turned.y) : aside ? vec3(0.0, turned.y, turned.x) : vec3(turned.x, turned.y, 0.0)));
		tone *= mix(1.0, pow(max(dot(fine_colour.rgb, vec3(0.4, 0.4, 0.2)) / 0.137, 0.0), 1.35), near);
		colour.a *= mix(1.0, fine_form.a, near);
	}
	// Its beds: some paler, some darker, all lying one way through the whole of it.
	float bed = at.y + 0.06 * at.x + 0.35 * lump.y;
	vec4 beds = textureLod(chance, vec2(bed * 0.19, 0.31), 0.0);
	float band = beds.x + 0.6 * beds.w - 0.8;
	tone *= mix(vec3(1.0), band > 0.0 ? vec3(1.32, 1.4, 1.5) : vec3(0.66, 0.6, 0.6), min(abs(band) * 1.9, 0.75) * (1.0 - ramp(0.6, 0.9, n.y)));
#else
	tone = colour.rgb / MEAN * mix(GRANITE, RED, red) * (0.72 + 0.5 * own.x) * (1.0 + 0.4 * lump.x);
#ifdef LAND
	// The smaller they are the more alike, and the nearer to the ground's own colour: else they are what one sees first.
	tone = mix(tone, mix(GRANITE, RED, red) * 0.92, 0.55 * (1.0 - ramp(0.08, 0.4, own.w)));
#endif
#endif
	float weather = dot(n, normalize(vec3(-WIND.x, 0.55, -WIND.y)));
#ifndef GRAVEL
	if (own.w > 0.1) {
		// Pale lichen in rings where the weather comes from; dark moss low down in the lee.
		float lichen = ramp(0.05, 0.14, 0.35 * fine.x + 0.3 * lump.y + 0.3 * weather - 0.13) * ramp(0.05, 0.3, over) * (1.0 - 0.75 * red);
#ifdef LAND
		// More of it than on the bench's own place, and in this world's colours.
		vec4 spots = texture(chance, (flat_ + vec2(own.x * 11.0)) * 3.1) - 0.5;
		lichen = ramp(0.02, 0.09, 0.5 * fine.x + 0.25 * lump.y + 0.5 * spots.z + 0.18 * weather - 0.08) * ramp(0.02, 0.16, over) * (1.0 - 0.4 * red);
		tone = mix(tone, lichen_here(at.xz, own.x) * (1.0 + 0.9 * fine.y + 0.8 * spots.x), 0.74 * lichen);
#else
		tone = mix(tone, vec3(0.25, 0.26, 0.2) * (1.0 + 0.8 * fine.y), 0.5 * lichen);
#endif
		float moss = ramp(0.0, 0.2, 0.5 * lump.z + 0.4 * fine.w - 0.22 * weather + 0.16 * n.y - 0.5 * over) * (1.0 - 0.7 * red);
		tone = mix(tone, vec3(0.115, 0.11, 0.05) * (1.0 + 0.9 * fine.x), 0.55 * moss);
	}
#endif
#ifdef CLIFF
	// Turf where earth has come to lie, and dust on what is less level.
	float level = n.y + 0.3 * lump.y + 0.25 * fine.x;
	tone = mix(tone, vec3(0.165, 0.11, 0.072) * (1.0 + 0.7 * fine.y), 0.55 * ramp(0.45, 0.8, level));
	float turf = ramp(0.78, 0.98, level) * ramp(-0.02, 0.1, lump.x + 0.5 * fine.w + 0.03 * over - 0.06);
	tone = mix(tone, vec3(0.17, 0.138, 0.07) * (1.0 + 1.1 * fine.z), turf);
#endif
	// Rain has splashed earth up against its foot: higher on what is large.
	float splashed = clamp(0.35 * own.w, 0.012, 0.9);
	float earthy = 1.0 - ramp(0.0, 1.0, over / splashed + 0.9 * lump.z + 0.7 * fine.x);
	tone = mix(tone, mix(vec3(0.115, 0.088, 0.056), vec3(0.15, 0.092, 0.058), red), 0.72 * earthy);
	float grey = dot(tone, vec3(0.35, 0.5, 0.15));
	tone = mix(tone, vec3(grey) * vec3(1.02, 0.95, 0.88), red * 0.62 * low);
	ALBEDO = max(tone, vec3(0.0));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	ROUGHNESS = 1.0;
	SPECULAR = 0.15;
	AO = colour.a * mix(0.5, 1.0, ramp(-0.02, 0.4 * min(own.w, 2.0), over));
	AO_LIGHT_AFFECT = 0.25;
}

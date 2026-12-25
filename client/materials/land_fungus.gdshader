shader_type spatial;
// What grows on the match's ground without leaves (client/LandPlants.cs gives the values; the forms are LandFungus'): its colour is in its points. It is wet flesh and not wood: light goes some way into it, and
// its skin shines a little of the sky. Lengths are in metres.
render_mode blend_mix, depth_draw_opaque, cull_back;

#define LAND
#include "highland.gdshaderinc"

// Where the last of them is gone.
uniform float gone_metres = 40.0;
// 1 for the wind combs, which are stiff and dry: nothing shines on them, and no light goes through. Their number of chance is how old they are.
uniform float dry = 0.0;

varying float sun_seen;
varying float small; // how far on the way it is to being no larger than a pixel or two
varying vec3 at;
varying flat vec4 own; // its number of chance, its place in the order, how wet its bed is, its size

void vertex() {
	own = INSTANCE_CUSTOM;
	vec3 root = MODEL_MATRIX[3].xyz;
	float away = distance(root, CAMERA_POSITION_WORLD);
	float left = 1.0 - ramp(0.35 * gone_metres, gone_metres, away);
	small = ramp(4.0, 14.0, away);
	// One after the other they sink down, the small ones first, and none is seen to vanish.
	VERTEX *= clamp((left * 1.3 - own.y * (1.0 - 0.8 * own.w)) * 5.0, 0.0, 1.0);
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	sun_seen = sun_over(root.xz);
}

void light() {
	float falls = dot(NORMAL, LIGHT);
	// Round the edge of the shade it is red with what comes through.
	vec3 wraps = vec3(clamp((falls + 0.42) / 1.42, 0.0, 1.0), clamp((falls + 0.16) / 1.16, 0.0, 1.0), clamp((falls + 0.13) / 1.13, 0.0, 1.0));
	float sun = LIGHT_IS_DIRECTIONAL ? max(sun_seen, 0.0) : 1.0;
	DIFFUSE_LIGHT += wraps * ATTENUATION * LIGHT_COLOR / PI * sun;
	float shine = pow(max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.0), 38.0);
	SPECULAR_LIGHT += shine * mix(0.22 + 0.5 * wet, 0.12 * wet, dry) * SPECULAR_AMOUNT * max(falls, 0.0) * ATTENUATION * LIGHT_COLOR * sun * (1.0 - small);
}

void fragment() {
	// At a form's edge the engine reckons on past its last point.
	vec4 own_colour = clamp(COLOR, 0.0, 1.0);
	vec3 tone = own_colour.rgb * own_colour.rgb;
	vec4 fine = texture(chance, at.xz * 1.7 + own.x) - 0.5;
	// No two bunches are quite alike, and old ones are browner.
	tone *= mix(0.8 + 0.45 * own.x, 1.12 - 0.4 * own.x, dry) * (1.0 + 0.7 * fine.x);
	tone = mix(tone, dot(tone, vec3(0.4, 0.4, 0.2)) * vec3(1.3, 0.92, 0.66), 0.5 * fract(own.x * 7.3) * (1.0 - dry));
	// A comb is pale when it is young and rusts with the years.
	tone = mix(tone, dot(tone, vec3(0.4, 0.4, 0.2)) * mix(vec3(1.15, 1.0, 0.72), vec3(1.72, 0.74, 0.4), smoothstep(0.1, 0.7, own.x + 0.6 * fine.y)), 0.75 * dry);
	// Dry they sleep, and in the wet they wake: then their colour comes out.
	float grey = dot(tone, vec3(0.35, 0.5, 0.15));
	tone = mix(tone, max(grey + (tone - grey) * 1.5, vec3(0.0)) * 1.25, wet);
	// A pale cap of a pixel is a white point that goes on and off as one walks, and is taken for a lamp. So small it is no lighter than what it stands on.
	tone *= mix(1.0, min(0.14 / max(dot(tone, vec3(0.35, 0.5, 0.15)), 0.01), 1.0), small);
	ALBEDO = tone * mix(1.0, 0.8, wet);
	ROUGHNESS = 0.55 - 0.25 * wet;
	SPECULAR = 0.35;
	AO = own_colour.a * own_colour.a;
	AO_LIGHT_AFFECT = 0.4;
}

// The highland place's grass that stands up (client/PlaceGrowth.cs gives the values). Each tuft has the ground's own colour, so that where the last of them ends nothing is
// seen of it. The farther off, the fewer tufts are left and the broader their blades, so that none is thinner than a pixel and nothing crawls. They
// bend in one wind that goes over the land in gusts. Lengths are in metres.

#include "highland.gdshaderinc"

// From here on tufts are taken away, and here the last is gone; and how broad a pixel is at one metre.
uniform float near_metres = 6.0;
uniform float gone_metres = 40.0;
uniform float pixel = 0.0014;

#ifdef LAND
// Who stands in it: the place along x and z, and more that the ground's shader uses.
const int STANDING = 4;
uniform vec4 standing[STANDING];
#endif

varying float up_blade;
varying float sun_seen;
varying vec3 tone;
varying vec3 upright;
varying float close_by; // 1 where a blade is seen as a blade, and 0 where it is to be one with the ground

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	float away = distance(root, CAMERA_POSITION_WORLD);
	// Its place in the order decides when it goes: it sinks into the ground before that, so that none is seen to vanish.
	float left = pow(near_metres / max(away, near_metres), 1.25) * (1.0 - ramp(0.55 * gone_metres, gone_metres, away));
	float stands = clamp((left * 1.25 - INSTANCE_CUSTOM.x) * 5.0, 0.0, 1.0);
	up_blade = UV2.x;
	vec3 along = vec3(UV.x, 0.0, UV.y);
	float wide = length(MODEL_MATRIX[0].xyz);
	vec3 place = VERTEX;
	float half_blade = UV2.y;
	// What has sunk is drawn together to a point, or it would lie on the ground and be seen in rows of dots.
	place *= vec3(step(0.03, stands), stands, step(0.03, stands));
	vec3 world = (MODEL_MATRIX * vec4(place, 1.0)).xyz;
	// The gusts are seen as they go over the grass, and in them each blade shakes by itself.
	float high = (world.y - root.y);
	float gust = gust_over(root.xz);
	float bend = (0.2 + 0.95 * smoothstep(0.35, 0.85, gust)) * INSTANCE_CUSTOM.y;
	float shake = sin(TIME * 9.0 + root.x * 7.0 + root.z * 5.0 + INSTANCE_CUSTOM.x * 40.0) * 0.12 * bend;
	// More and more towards the end, as a blade bends and not as a stick breaks.
	world.xz += WIND * high * (bend + shake) * up_blade * up_blade * 0.62;
	world.y -= high * 0.1 * bend * bend * up_blade * up_blade;
#ifdef LAND
	// Whoever stands or walks in it treads it down and parts it.
	for (int i = 0; i < STANDING; i++) {
		vec2 off = root.xz - standing[i].xy;
		float near = (1.0 - smoothstep(0.12, 0.5, length(off))) * step(0.01, standing[i].w);
		world.xz += normalize(off + vec2(1e-3)) * near * 0.16 * up_blade;
		world.y -= high * 0.75 * near * up_blade;
	}
#endif
	// Never thinner than a pixel as it is seen: what is lacking is added square to the blade and to the way to the eye, also when it is seen from its edge.
	if (dot(UV, UV) > 0.0 && stands > 0.03) {
		vec3 goes = normalize(mat3(MODEL_MATRIX) * NORMAL * vec3(1.0, stands, 1.0) + vec3(WIND.x, 0.0, WIND.y) * bend * up_blade * 0.12);
		vec3 to_eye = normalize(CAMERA_POSITION_WORLD - world);
		vec3 side = normalize(cross(goes, to_eye) + vec3(1e-5));
		vec3 flat_way = normalize(mat3(MODEL_MATRIX) * along);
		float leans = dot(flat_way, side);
		float broad = 0.55 * pixel * away * (1.0 - 0.1 * up_blade) - half_blade * wide * (1.0 - 0.8 * up_blade) * abs(leans);
		world += side * (leans < 0.0 ? -1.0 : 1.0) * max(broad, 0.0);
	}
	VERTEX = (VIEW_MATRIX * vec4(world, 1.0)).xyz;
	upright = normalize((VIEW_MATRIX * vec4(0.35 * along.x, 1.0, 0.35 * along.z, 0.0)).xyz);
	NORMAL = upright;
	// So near the camera the clouds take as much as there, and the sun's own strength has that already.
	sun_seen = sun_past_the_ground(root.xz) / hills_here;
	// Dark at the root and pale at the end, as long as a blade is as broad as a pixel. When it is less, its end is seen as a row of dots: then it has the
	// ground's own colour, all of it, and nothing is seen to sparkle.
	float seen = clamp(1.5 * half_blade * wide / (pixel * away) - 0.35, 0.0, 1.0);
	close_by = seen * (1.0 - ramp(0.25 * gone_metres, 0.75 * gone_metres, away));
	tone = mix(grown_here(COLOR.rgb), COLOR.rgb, INSTANCE_CUSTOM.w) * mix(INSTANCE_CUSTOM.z, 1.0, close_by) * mix(1.0, mix(0.5, 1.35, up_blade), close_by) * (1.0 + 0.25 * bend * up_blade * close_by);
}

void light() {
	// A blade lets some of the light through, and so it is lighter than the ground when the sun is low; but not where it is to be one with it.
	float level = max(dot(NORMAL, LIGHT), 0.0);
	float through = (0.225 + 0.675 * level) * smoothstep(-0.02, 0.12, dot(NORMAL, LIGHT));
	DIFFUSE_LIGHT += mix(level, max(level, through), close_by) * ATTENUATION * LIGHT_COLOR / PI * (LIGHT_IS_DIRECTIONAL ? max(sun_seen, 0.0) : 1.0);
}

void fragment() {
	// Both sides of a blade take the light as the ground does.
	NORMAL = upright;
	ALBEDO = max(tone, vec3(0.0));
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
	AO = clamp(mix(1.0, mix(0.5, 1.0, up_blade), close_by), 0.0, 1.0);
}

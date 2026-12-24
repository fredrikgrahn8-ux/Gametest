shader_type spatial;

// An eye: a wet ball whose picture coordinates say where on it one is, seen from before. The iris lies behind the clear cornea, and the lids and their
// lashes throw their shade on it from where they are, however the ball turns under them.

uniform sampler2D ball_map : source_color, filter_linear_mipmap_anisotropic;
// How far the eye is turned to the left and up, in radians, and how far it is shut.
instance uniform vec2 turned = vec2(0.0);
instance uniform float shut = 0.0;

const float IRIS = 0.49;
// The angles from the ball's middle at which the lids rest.
const float UPPER = 0.12;
const float LOWER = -0.47;

void fragment() {
	vec2 at = (UV - 0.5) * vec2(2.0, -2.0);
	float r = length(at);
	vec3 seen = vec3(dot(VIEW, TANGENT), dot(VIEW, BINORMAL), max(dot(VIEW, NORMAL), 0.25));
	float clear = 1.0 - smoothstep(IRIS * 0.55, IRIS * 1.02, r);
	vec2 behind = at - seen.xy * vec2(1.0, 1.0) / seen.z * 0.17 * clear;
	vec3 colour = texture(ball_map, 0.5 + vec2(behind.x, -behind.y) * 0.5).rgb;
	float white = smoothstep(IRIS * 0.97, IRIS * 1.10, r);
	// The white of an eye is not white, and in the corners it is red.
	vec2 way = vec2(asin(clamp(at.x, -0.98, 0.98)), asin(clamp(at.y, -0.98, 0.98))) + turned;
	float corner = smoothstep(0.45, 0.85, abs(way.x));
	colour *= mix(vec3(1.05), mix(vec3(0.66, 0.60, 0.56), vec3(0.55, 0.36, 0.33), corner), white);
	float upper = UPPER + 0.75 * turned.y - 0.62 * way.x * way.x - shut * 0.55;
	float lower = LOWER + 0.55 * way.x * way.x;
	float under = smoothstep(upper - 0.34, upper + 0.02, way.y);
	float bed = 1.0 - smoothstep(lower - 0.02, lower + 0.10, way.y);
	float shade = (1.0 - 0.80 * under) * (1.0 - 0.45 * bed) * (1.0 - 0.45 * corner);
	ALBEDO = colour * mix(vec3(0.62, 0.52, 0.50), vec3(1.0), shade) * mix(0.42, 1.0, shade);
	AO = shade;
	AO_LIGHT_AFFECT = 0.55;
	// The cornea stands out from the ball, and where the lower lid meets it a little water lies.
	float water = 1.0 - smoothstep(lower + 0.055, lower + 0.11, way.y);
	vec3 n = NORMAL + (TANGENT * at.x + BINORMAL * at.y) * 0.30 * (1.0 - smoothstep(IRIS * 0.8, IRIS * 1.15, r));
	NORMAL = normalize(n + BINORMAL * 0.75 * water);
	ROUGHNESS = mix(0.05, 0.22, white * (1.0 - water));
	SPECULAR = mix(0.36, 0.45, water);
}

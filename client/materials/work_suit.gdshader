shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

// The padded work suit of WorkSuit.cs. CUSTOM0 is where a point is on the suit at rest, in metres: standing, the arms
// straight out along x, the feet at y = 0, facing +z. Everything is told by that place.

uniform vec3 skin : source_color = vec3(0.6, 0.45, 0.35);
uniform vec3 cloth : source_color = vec3(0.392, 0.404, 0.353);
uniform vec3 patch_cloth : source_color = vec3(0.314, 0.322, 0.286);
uniform vec3 leather : source_color = vec3(0.157, 0.145, 0.133);
uniform vec3 glove : source_color = vec3(0.204, 0.192, 0.176);
uniform vec3 knit : source_color = vec3(0.216, 0.224, 0.212);

const float GLOVE_FROM = 0.69;
const float SLEEVE_FROM = 0.215;
const float COLLAR_TOP = 1.57;
const float BOOT_TOP = 0.30;

varying vec3 rest;

void vertex() {
	rest = CUSTOM0.xyz;
}

float hash(vec3 p) {
	p = fract(p * vec3(0.1031, 0.11369, 0.13787));
	p += dot(p, p.yzx + 19.19);
	return fract((p.x + p.y) * p.z);
}

float noise(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

float square(float x) {
	return x * x;
}

// 1 on a line of so many metres' width, 0 beside it.
float line(float off, float width) {
	float soft = fwidth(off) + 0.0004;
	// What is thinner than a point of the picture is fainter, and not broken up.
	return (1.0 - smoothstep(width * 0.5, width * 0.5 + soft, abs(off))) * min(1.0, width / (2.0 * fwidth(off) + 1e-6));
}

// The same as a height: its sides slope, and more so from far off, so that they do not glitter.
float ridge(float off, float width) {
	float soft = 0.003 + 2.0 * fwidth(off);
	return 1.0 - smoothstep(width * 0.5 - soft * 0.5, width * 0.5 + soft, abs(off));
}

// The normal, bent as if the surface stood so high; what is too small to be seen from here is left out.
vec3 bumped(vec3 n, vec3 at, float height) {
	vec3 dx = dFdx(at);
	vec3 dy = dFdy(at);
	vec3 r1 = cross(dy, n);
	vec3 r2 = cross(n, dx);
	float det = dot(dx, r1);
	vec3 slope = sign(det) * (dFdx(height) * r1 + dFdy(height) * r2);
	// Never so steep that a point flashes.
	float most = 0.45 * abs(det);
	float steep = length(slope);
	return normalize(abs(det) * n - slope * min(1.0, most / max(steep, 1e-12)));
}

void fragment() {
	float out_x = abs(rest.x);
	bool arm = rest.y > 1.25 && out_x > SLEEVE_FROM;
	bool head = rest.y > COLLAR_TOP && out_x < 0.13;
	// Along the limb, for the quilting's seams across it.
	float along = arm ? out_x : rest.y;
	float seen = 1.0 - smoothstep(0.004, 0.02, fwidth(along));

	vec3 colour = cloth;
	float rough = 0.95;
	float height = 0.0;
	float grain = noise(rest * 420.0) - 0.5;
	float drift = noise(rest * 9.0) - 0.5;

	if (head) {
		float edge = 1.742 + 0.55 * (rest.z - 0.08);
		float over = rest.y - edge;
		colour = skin * (1.0 + 0.08 * drift);
		rough = 0.7;
		// A knitted tube round the neck, up to the jaw.
		float tube = 1.592 - 0.42 * rest.z - rest.y;
		if (tube > 0.0) {
			float rows = atan(rest.x, rest.z + 0.03) * 34.0;
			colour = knit * (0.8 + 0.2 * smoothstep(0.004, 0.006, tube));
			rough = 1.0;
			height = 0.0015 * smoothstep(0.0, 0.006, tube) + 0.0006 * sin(rows) * (1.0 - smoothstep(0.5, 1.5, fwidth(rows)));
		}
		if (over > 0.0) {
			// The cap, with a hem turned up round it.
			float hem = 1.0 - smoothstep(0.024, 0.029, over);
			colour = knit * mix(1.0, 0.82, hem);
			rough = 1.0;
			float ribs = atan(rest.x, rest.z + 0.02) * 60.0;
			height = 0.002 * hem + 0.0007 * sin(ribs) * (1.0 - smoothstep(0.5, 1.5, fwidth(ribs)));
		}
	} else if (arm && out_x > GLOVE_FROM) {
		colour = glove * (1.0 + 0.25 * drift);
		rough = 0.8;
		height = 0.0025 * ridge(out_x - GLOVE_FROM - 0.012, 0.02);
	} else if (!arm && rest.y < BOOT_TOP) {
		float sole = 1.0 - smoothstep(0.018, 0.021, rest.y);
		colour = mix(leather * (1.0 + 0.3 * drift), leather * 0.55, sole);
		rough = 0.72;
		// The shaft's upper edge and its laces' flap.
		height = 0.003 * ridge(rest.y - BOOT_TOP + 0.012, 0.022);
	} else {
		// Quilted over the chest and the upper arms: seams across with the padding between them, but not on the patches.
		const float every = 0.088;
		float seam = (fract(along / every + 0.5) - 0.5) * every;
		float knee = (1.0 - smoothstep(0.0, 0.012, abs(rest.y - 0.53) - 0.085)) * smoothstep(-0.03, 0.0, rest.z);
		float elbow = arm ? (1.0 - smoothstep(0.0, 0.012, abs(out_x - 0.463) - 0.065)) * (1.0 - smoothstep(-0.085, -0.055, rest.z)) : 0.0;
		float yoke = !arm ? smoothstep(1.385, 1.392, rest.y) : 0.0;
		float quilted = arm ? (1.0 - smoothstep(0.39, 0.40, out_x)) * smoothstep(0.29, 0.30, out_x) : smoothstep(1.04, 1.05, rest.y);
		float patched = clamp(knee + elbow + yoke, 0.0, 1.0);
		height = -0.005 * square(1.0 - clamp(abs(seam) / 0.018, 0.0, 1.0)) * (1.0 - patched) * quilted + 0.0015 * max(knee, elbow);
		colour = mix(cloth, patch_cloth, patched) * (1.0 - 0.28 * line(seam, 0.003) * seen * (1.0 - patched) * quilted);
		// The seam that the sleeve is set in with.
		float set_in = rest.y > 1.25 ? out_x - SLEEVE_FROM : 1.0;
		colour *= 1.0 - 0.3 * line(set_in, 0.003) * seen;
		height -= 0.003 * square(1.0 - clamp(abs(set_in) / 0.012, 0.0, 1.0));
		// A seam down the outside of each leg.
		float side = line(rest.z + 0.03, 0.003) * step(0.13, out_x) * (arm ? 0.0 : 1.0 - step(0.97, rest.y));
		colour *= 1.0 - 0.3 * side * seen;
		height -= 0.0015 * side * seen;

		// Cloth gathers where it bends: the waist, the crook of the arm, behind the knee, over the boots.
		float bends = exp(-square((rest.y - 1.02) / 0.09)) * float(!arm) + exp(-square((rest.y - BOOT_TOP - 0.03) / 0.05))
			+ (arm ? exp(-square((out_x - 0.46) / 0.06)) + exp(-square((out_x - 0.655) / 0.03)) : 0.0);
		height += 0.006 * bends * (noise(vec3(rest.x * 14.0, rest.y * 60.0, rest.z * 14.0) * (arm ? vec3(4.3, 0.25, 1.0) : vec3(1.0))) - 0.5);
		height += 0.004 * drift;

		// The front's closing, and the belt over all.
		float front = arm ? 0.0 : smoothstep(0.0, 0.03, rest.z) * smoothstep(1.02, 1.03, rest.y);
		colour = mix(colour, patch_cloth, line(rest.x - 0.012, 0.03) * 0.7 * front);
		height += 0.002 * ridge(rest.x - 0.012, 0.03) * front;
		float belt = line(rest.y - 1.0, 0.046) * (arm ? 0.0 : 1.0);
		colour = mix(colour, leather, belt);
		rough = mix(rough, 0.7, belt);
		height += 0.005 * ridge(rest.y - 1.0, 0.046) * (arm ? 0.0 : 1.0);
		float collar = !arm ? smoothstep(COLLAR_TOP - 0.035, COLLAR_TOP - 0.03, rest.y) * (1.0 - smoothstep(0.12, 0.16, out_x)) : 0.0;
		colour = mix(colour, patch_cloth * 0.8, collar);
	}

	ALBEDO = colour * (1.0 + 0.10 * grain * seen + 0.10 * drift);
	ROUGHNESS = rough;
	SPECULAR = head ? 0.4 : 0.25;
	NORMAL = bumped(NORMAL, VERTEX, height * seen);
}

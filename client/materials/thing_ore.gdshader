shader_type spatial;
// Grains of ore behind a thick glass, as in a gauge: what is seen moves a little against the frame, and the glass is what shines. It is a shader of its own and not one more sort of
// surface in worn.gdshaderinc: behind a glass nothing is worn.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// WearNoise's four numbers of chance.
uniform sampler3D chance : filter_nearest, repeat_enable;

varying vec3 place; // in millimetres
varying vec3 facing;
varying vec3 to_eye;
varying vec4 borders; // down from the glass's upper border, up from its lower one, and in from either side, in millimetres

const float DEEP = 16.0;
const float GRAIN = 12.0;
// The hole before it, as SiloForm has it: how far out, and between which heights and sides.
const float HOLE_OUT = 1272.0;
const float HOLE_LOW = 1130.0;
const float HOLE_HIGH = 2040.0;
const float HOLE_HALF = 450.0;

void vertex() {
	place = VERTEX * 1000.0;
	facing = NORMAL;
	to_eye = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz - VERTEX;
	borders = vec4(UV, UV2) * 1000.0;
}

float ramp(float from, float to, float x) {
	return clamp((x - from) / (to - from), 0.0, 1.0);
}

void fragment() {
	vec3 eye = normalize(to_eye);
	vec2 at = (place - eye / max(abs(dot(eye, normalize(facing))), 0.35) * DEEP).zy / GRAIN;
	vec2 cell = floor(at);
	vec2 nearest = vec2(8.0);
	vec4 grain = vec4(0.5);
	vec2 off = vec2(0.0);
	for (int i = 0; i < 9; i++) {
		vec2 next = cell + vec2(float(i % 3) - 1.0, float(i / 3) - 1.0);
		vec4 one = texelFetch(chance, ivec3(ivec2(next), 9) & ivec3(31), 0);
		vec2 to_one = next + 0.5 + 0.8 * (one.xy - 0.5) - at;
		float far = dot(to_one, to_one);
		if (far < nearest.x) {
			nearest = vec2(far, nearest.x);
			grain = one;
			off = to_one;
		} else {
			nearest.y = min(nearest.y, far);
		}
	}
	// Each has its own faces, lit from above, and it is dark between them. Most are dull stone, and what the harvester was after shines among them.
	float gap = 1.0 - ramp(0.02, 0.16, sqrt(nearest.y) - sqrt(nearest.x));
	vec2 split = vec2(grain.w - 0.5, grain.z - 0.5) + vec2(0.01);
	float face = dot(off, normalize(split)) > 0.08 ? 1.0 : 0.0;
	float lit = clamp(0.62 - 0.7 * off.y + 0.45 * face * (grain.y - 0.3) + 0.3 * (grain.z - 0.5), 0.1, 1.4);
	float rich = step(0.42, grain.w);
	vec3 tone = mix(vec3(0.12, 0.1, 0.085), mix(vec3(0.62, 0.32, 0.1), vec3(0.85, 0.58, 0.22), grain.x), rich) * lit * (1.0 - 0.8 * gap);
	// The frame shades what is near it, most from above.
	tone *= 0.3 + 0.7 * ramp(2.0, 36.0, min(borders.x - 14.0 * eye.y, min(borders.z, borders.w)));
	// The glass gives back what it looks out on: a bright patch where that is the sky in the hole that somebody has cut, and it moves as one moves.
	vec3 back = reflect(-eye, normalize(facing));
	vec2 through = place.yz + back.yz * ((HOLE_OUT - abs(place.x)) / max(abs(back.x), 0.05));
	float sky = ramp(HOLE_LOW, HOLE_LOW + 40.0, through.x) * (1.0 - ramp(HOLE_HIGH - 40.0, HOLE_HIGH, through.x)) * (1.0 - ramp(HOLE_HALF - 40.0, HOLE_HALF, abs(through.y)));
	tone = mix(tone, vec3(0.4, 0.47, 0.53), 0.26 * sky * (0.35 + 0.65 * ramp(-0.05, 0.05, back.y)));
	ALBEDO = tone;
	METALLIC = 0.0;
	ROUGHNESS = 0.12;
	SPECULAR = 0.6;
}

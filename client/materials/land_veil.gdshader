shader_type spatial;
// What is farther off in the air in the match (client/LandAir.cs gives the values): rain in sheets that the wind drives past, on two walls round the camera. Under a grey sky they are seen before hills and people hardly at
// all: they are behind everyone whom the rules let one see (LandWeather.VeilMetres).
render_mode unshaded, blend_mix, depth_draw_never, cull_front, shadows_disabled, fog_disabled;

uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
uniform float raining = 0.0;
uniform vec3 light_in = vec3(0.5);

const float ROUND = 6.283185;
// The way that the wind goes, along x and z: highland.gdshaderinc has it too.
const vec2 WIND = vec2(0.92, 0.39);

varying flat float farther;

void vertex() {
	farther = step(400.0, length(VERTEX.xz));
}

void fragment() {
	// From the top of the wall to its foot: the engine gives a cylinder's side the upper half of a picture.
	float down = 2.0 * UV.y;
	// Before one and behind one the wind leans them away and towards, and at one's sides to the side. Once round is a whole number of the picture's repeats, or there would be a seam.
	float way = UV.x * ROUND;
	float leans = dot(vec2(cos(way), -sin(way)), WIND);
	float on = UV.x + 0.022 * leans * down + 0.37 * farther;
	// A few broad curtains out of the cloud, no two as broad or as thick, with clear air between them; each begins at a height of its own, and they go slowly by.
	float broad = textureLod(chance, vec2(on - TIME * 0.0011, 0.65 - 0.3 * farther + 0.02 * down), 3.0).z;
	float narrow = textureLod(chance, vec2(on * 3.0 - TIME * 0.0042, 0.77 + 0.045 * down), 2.0).x;
	float curtain = smoothstep(0.5, 0.62, broad * 0.68 + narrow * 0.32);
	float begins = 0.3 * textureLod(chance, vec2(on * 2.0, 0.12 + 0.4 * farther), 2.0).w;
	// Within them threads are only just seen, or they would stand like a fence.
	float threads = texture(chance, vec2(on * 37.0, down * 0.15 - TIME * 0.5)).x - 0.5;
	// Darker than the sky behind them, as rain far off is.
	ALBEDO = light_in * (0.74 + 0.08 * threads);
	ALPHA = raining * (0.03 + 0.55 * curtain * (1.0 + 0.35 * threads)) * smoothstep(begins, begins + 0.16, down) * (1.0 - smoothstep(0.7, 0.95, down));
}

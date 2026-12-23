shader_type spatial;
// What is farther off in the air in the match (client/LandAir.cs gives the values): rain in sheets that the wind drives past, on two walls round the camera. Under a grey sky they are seen before hills and people hardly at
// all: they are behind everyone whom the rules let one see (LandWeather.VeilMetres).
render_mode unshaded, blend_mix, depth_draw_never, cull_front, shadows_disabled, fog_disabled;

uniform sampler2D chance : filter_linear_mipmap, repeat_enable;
uniform float raining = 0.0;
uniform vec3 light_in = vec3(0.5);

void fragment() {
	// Threads that lean with the wind, thick here and thin there.
	float falls = texture(chance, vec2(UV.x * 26.0 + UV.y * 0.4, UV.y * 0.35 + TIME * 0.55)).x * 0.6 + texture(chance, vec2(UV.x * 61.0 + UV.y * 0.9, UV.y * 0.8 + TIME * 0.8)).y * 0.4;
	float sheets = texture(chance, vec2(UV.x * 2.0 - TIME * 0.02, UV.y * 0.12 + 0.3)).z;
	ALBEDO = light_in * (0.92 + 0.25 * (falls - 0.5));
	ALPHA = raining * 0.34 * smoothstep(0.35, 0.75, 0.55 * falls + 0.65 * sheets) * smoothstep(0.0, 0.12, UV.y) * (1.0 - smoothstep(0.75, 1.0, UV.y));
}

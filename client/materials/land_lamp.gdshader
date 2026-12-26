shader_type spatial;
// The glass of the buoy's lamp in the match (client/LandThings.cs): a ribbed drum under a hood. Lit it is as orange as the match's own sign, brightest across its middle and darker in each groove, so that one sees a lamp and
// not a ball of light; and it shines out and down, not up.
render_mode blend_mix, depth_draw_opaque, cull_back;

uniform bool lit = false;
// The lamp's lower and upper end over the ground under it.
uniform vec2 ends = vec2(2.024, 2.196);

varying float up;
varying vec3 looks_from;

void vertex() {
	up = (VERTEX.y - ends.x) / (ends.y - ends.x);
	looks_from = normalize(CAMERA_POSITION_WORLD - (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz);
}

void fragment() {
	float faces = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float ribs = 0.5 + 0.5 * cos(up * 37.7);
	if (lit) {
		// Multiplied by itself and not by pow, which says nothing of what is less than nothing.
		float off = (up - 0.45) * 3.4;
		float core = exp(-off * off) * faces * faces;
		vec3 glass = mix(vec3(0.5, 0.1, 0.0), vec3(1.0, 0.254, 0.0), 0.3 + 0.7 * ribs);
		ALBEDO = vec3(0.02);
		EMISSION = (glass * (0.55 + 0.45 * faces) + vec3(0.25, 0.16, 0.05) * core) * mix(0.55, 1.0, 1.0 - smoothstep(0.1, 0.75, looks_from.y));
	} else {
		ALBEDO = mix(vec3(0.05, 0.018, 0.006), vec3(0.13, 0.05, 0.018), ribs * faces);
	}
	ROUGHNESS = 0.22;
	SPECULAR = 0.5;
}

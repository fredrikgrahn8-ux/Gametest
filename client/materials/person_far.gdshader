shader_type spatial;

// A person far away: one form, whose colours are in its points.

uniform float light : hint_range(0.0, 2.0) = 1.0;

void fragment() {
	ALBEDO = COLOR.rgb * light;
	ROUGHNESS = 0.9;
	SPECULAR = 0.2;
}

shader_type spatial;
render_mode cull_disabled, depth_prepass_alpha;

// Hair in shells over the scalp, with a few loose tufts and the lashes. Its picture has the strands and where they end; its form which way they lie
// (red and green) and how high in the lock each strand is (blue). In the form's own colour: how far out it stands (red, in three centimetres), how loose it
// is (green) and which layer it is (blue). Light runs along strands and not round a surface: Kajiya and Kay's way, with two streaks.

uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D form_map : filter_linear_mipmap_anisotropic;
// How hard a hat or a hood presses it down, from 0 to 1.
uniform float pressed : hint_range(0.0, 1.0) = 0.0;
uniform float wind : hint_range(0.0, 1.0) = 0.25;
// How wet it is of rain: darker, and it shines in narrower streaks.
instance uniform float wet : hint_range(0.0, 1.0) = 0.0;

varying vec3 along;
varying float high;
varying float soaked;

void vertex() {
	float out_there = COLOR.r * 0.03;
	VERTEX -= NORMAL * max(out_there - 0.0015, 0.0) * 0.85 * pressed;
	float gust = sin(TIME * 2.3 + VERTEX.y * 23.0) + 0.6 * sin(TIME * 5.1 + VERTEX.x * 31.0);
	VERTEX.xz += vec2(0.0045, 0.0028) * gust * wind * COLOR.g * COLOR.g * (1.0 - pressed);
}

void fragment() {
	soaked = wet;
	vec4 colour = texture(colour_map, UV);
	colour.rgb *= 1.0 - 0.45 * wet;
	vec3 form = texture(form_map, UV).rgb;
	vec2 way = form.rg * 2.0 - 1.0;
	high = form.b;
	along = normalize(TANGENT * way.x - BINORMAL * way.y + NORMAL * (high - 0.5) * 0.35);
	if (!FRONT_FACING) {
		NORMAL = -NORMAL;
	}
	float inner = 1.0 - COLOR.b;
	ALBEDO = colour.rgb * mix(1.0, 0.65, inner) * (FRONT_FACING ? 1.0 : 0.45);
	// Small and far away the strands are too fine to be counted, and the lock is as thick as it is.
	vec2 size = fwidth(UV) * vec2(textureSize(colour_map, 0));
	ALPHA = clamp(colour.a * (1.15 + 0.3 * max(log2(max(size.x, size.y)), 0.0)), 0.0, 1.0);
	ROUGHNESS = 0.55;
	SPECULAR = 0.18;
	AO = mix(0.6, 1.0, high);
}

void light() {
	float nl = dot(NORMAL, LIGHT);
	float tl = dot(along, LIGHT);
	float tv = dot(along, VIEW);
	float through = sqrt(max(1.0 - tl * tl, 0.0));
	float lit = clamp((nl + 0.25) / 1.25, 0.0, 1.0);
	DIFFUSE_LIGHT += mix(lit, lit * through, 0.7) * mix(0.6, 1.0, high) * ATTENUATION * LIGHT_COLOR / PI;
	vec3 h = normalize(LIGHT + VIEW);
	float th = dot(along, h);
	float one = pow(max(1.0 - (th + 0.06) * (th + 0.06), 0.0), 60.0);
	float two = pow(max(1.0 - (th - 0.12) * (th - 0.12), 0.0), 22.0);
	SPECULAR_LIGHT += (vec3(0.045) * one * (1.0 + 2.0 * soaked) + ALBEDO * 0.30 * two) * lit * high * ATTENUATION * LIGHT_COLOR;
}

shader_type spatial;
// The small ready-made things at the outpost, drawn in bulk (client/OutpostThings.cs gives the values): their own pictures, darker and shining where they are wet, and no lighter than the place they stand in is open to the sky.
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// Colour with how much of it is metal, and the normal's x and y with how rough and how open it is.
uniform sampler2D colours : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D forms : filter_linear_mipmap_anisotropic, repeat_disable;
// See outpost.gdshader.
uniform sampler3D around : filter_linear, repeat_disable;
uniform vec3 around_from = vec3(0.0);
uniform vec3 around_size = vec3(1.0);
uniform vec3 town_at = vec3(0.0);
uniform float wet = 0.0;
uniform float lit = 0.0;
uniform vec3 lamp_light = vec3(1.0, 0.69, 0.39);

varying vec3 at;
varying vec3 facing;

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz - town_at;
	facing = mat3(MODEL_MATRIX) * NORMAL;
}

void fragment() {
	vec4 colour = texture(colours, UV);
	vec4 form = texture(forms, UV);
	vec3 n = normalize(facing);
	// The ways that U and V go over the form, from how both change over a pixel.
	vec3 right = dFdx(at);
	vec3 down = dFdy(at);
	vec2 uv_right = dFdx(UV);
	vec2 uv_down = dFdy(UV);
	vec3 across = cross(down, n);
	vec3 along = cross(n, right);
	vec3 u = across * uv_right.x + along * uv_down.x;
	vec3 v = across * uv_right.y + along * uv_down.y;
	float size = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
	vec2 bump = form.rg * 2.0 - 1.0;
	n = normalize(n + (u * bump.x - v * bump.y) * size);
	vec2 lies = texture(around, (at + normalize(facing) * 0.3 + vec3(0.0, 0.15, 0.0) - around_from) / around_size).rg;
	float open = clamp(lies.r / mix(0.52, 0.94, clamp(n.y, 0.0, 1.0)), 0.0, 1.0);
	float damp = wet * clamp(lies.r * 1.5 - 0.25, 0.0, 1.0);
	ALBEDO = colour.rgb * (1.0 - 0.35 * damp * (1.0 - colour.a));
	METALLIC = colour.a;
	ROUGHNESS = mix(form.b, max(0.5 * form.b, 0.18), damp);
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	AO = form.a * mix(0.08, 1.0, open);
	AO_LIGHT_AFFECT = 0.15;
	EMISSION = ALBEDO * (1.0 - 0.8 * METALLIC) * lamp_light * lies.g * lies.g * lit * 1.6 * form.a;
}

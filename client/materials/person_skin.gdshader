shader_type spatial;
// The inside is seen through the mouth's corners, and is dark.
render_mode cull_disabled;

// Skin. Its picture has all of its colour, and its form how it stands (red and green), how dry it is (blue) and how much of the sky a hollow
// sees (alpha); tools/person/skin.py paints both. Blood just under it carries the light a little way: where the light grazes, the red is the last to go.

uniform sampler2D colour_map : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D form_map : hint_default_white, filter_linear_mipmap_anisotropic;
// How far the red, the green and the blue reach over the edge of the shade.
uniform vec3 reach = vec3(0.82, 0.95, 1.0);
uniform float oil : hint_range(0.0, 1.0) = 0.12;
// How much of its colour is taken away. The picture's tones are made to be darker the steeper the darker they are, which also draws the red and the blue of whatever is in shade apart: skin that is right by itself came out orange there.
uniform float calm : hint_range(0.0, 1.0) = 0.24;
// How much of a coloured light's colour it does not take on: light that has been under the skin comes out again more like the skin than like the light, and the last sun is so red that a face was a coal beside a coat.
uniform float own : hint_range(0.0, 1.0) = 0.3;
// How wet it is of rain.
instance uniform float wet : hint_range(0.0, 1.0) = 0.0;

varying float shade;
varying float film;

void fragment() {
	vec4 form = texture(form_map, UV);
	vec3 colour = texture(colour_map, UV).rgb;
	ALBEDO = mix(colour, vec3(dot(colour, vec3(0.2126, 0.7152, 0.0722))), calm);
	NORMAL_MAP = vec3(form.rg, 1.0);
	// Water lies on it as a film, most on what is turned up, and gathers in small patches.
	vec3 faces = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	film = wet * smoothstep(-0.9, 0.5, faces.y + 0.35 * sin(UV.x * 190.0 + 3.0 * sin(UV.y * 70.0)) * sin(UV.y * 150.0));
	ALBEDO *= 1.0 - 0.18 * film;
	ROUGHNESS = mix(form.b, 0.34, 0.8 * film);
	SPECULAR = 0.35;
	shade = form.a;
	AO = form.a;
	AO_LIGHT_AFFECT = 0.0;
	if (!FRONT_FACING) {
		ALBEDO *= 0.06;
		SPECULAR = 0.0;
		AO = 0.1;
		shade = 0.0;
	}
}

float spread(float nh, float rough) {
	float a = rough * rough;
	float d = nh * nh * (a * a - 1.0) + 1.0;
	return a * a / (PI * d * d);
}

void light() {
	float nl = dot(NORMAL, LIGHT);
	float nv = max(dot(NORMAL, VIEW), 0.05);
	vec3 h = normalize(LIGHT + VIEW);
	float nh = max(dot(NORMAL, h), 0.0);
	float lh = max(dot(LIGHT, h), 0.0);
	float lit = max(nl, 0.0);
	vec3 soft = pow(vec3(lit), reach);
	// The down that all skin has catches a light from beside.
	float down = 0.10 * pow(max(1.0 - nv, 0.0), 4.0) * smoothstep(0.0, 0.5, nl);
	vec3 falls = mix(LIGHT_COLOR, vec3(dot(LIGHT_COLOR, vec3(0.2126, 0.7152, 0.0722))), own);
	DIFFUSE_LIGHT += (soft + down) * mix(0.55, 1.0, shade) * ATTENUATION * falls / PI;
	// Dry skin, and a thin film of oil on it.
	float k = (ROUGHNESS + 1.0) * (ROUGHNESS + 1.0) / 8.0;
	float seen = 0.25 / ((nv * (1.0 - k) + k) * (max(nl, 0.02) * (1.0 - k) + k));
	float shine = mix(spread(nh, ROUGHNESS), spread(nh, ROUGHNESS * 0.62), max(oil, 0.5 * film));
	float fresnel = 0.028 + 0.972 * pow(max(1.0 - lh, 0.0), 5.0);
	SPECULAR_LIGHT += shine * seen * fresnel * lit * mix(0.3, 1.0, shade) * ATTENUATION * LIGHT_COLOR * SPECULAR_AMOUNT;
}

shader_type spatial;
// The shine round each of the outpost's lamps (client/OutpostLights.cs gives the values): a square that always turns to the camera, as large as the air makes it by day or in rain, and never so small far off that the lamp is lost. Its
// normal is the way that the lamp shines, UV2 how large it is and how many pixels it has at the least, and COLOR its number and its sort.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled, skip_vertex_transform;

uniform float lit = 0.0;
uniform float misty = 0.0;
uniform vec3 lamp_light = vec3(1.0, 0.69, 0.39);

varying float seen;
varying float far_; // how nearly it is no more than a point
varying float dome; // whether it is the light that lies over all of the yard

void vertex() {
	vec3 at = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 way = normalize(mat3(MODELVIEW_MATRIX) * NORMAL);
	vec3 here = normalize(-at);
	float sort = floor(COLOR.g * 255.0 + 0.5);
	float before = dot(here, way);
	// One sees little of a lamp from over its dish, and most when it shines into one's eyes; a beacon is seen from everywhere.
	seen = sort > 2.5 ? 1.0 : sort > 0.5 && sort < 1.5 ? 0.12 + 1.6 * pow(max(before, 0.0), 5.0) : smoothstep(-0.25, 0.35, before);
	float away = length(at);
	float pixel = away * 2.0 / (PROJECTION_MATRIX[1][1] * VIEWPORT_SIZE.y);
	float size = max(UV2.x * (1.0 + 1.6 * misty), UV2.y * pixel);
	far_ = 1.0 - clamp(UV2.x / max(UV2.y * pixel, 1e-4), 0.0, 1.0);
	dome = step(3.5, sort);
	if (dome > 0.5) {
		// Over the roofs one sees from afar that somebody is at home: the air itself is lit.
		seen = smoothstep(70.0, 220.0, away) * (0.6 + 0.6 * misty);
	}
	seen *= exp(-away * (0.0004 + 0.0022 * misty)) * mix(1.0, 0.8, step(UV2.x, UV2.y * pixel));
	at += here * min(0.14, 0.3 * away);
	at.xy += UV * size;
	VERTEX = at;
	NORMAL = vec3(0.0, 0.0, 1.0);
}

void fragment() {
	float r = length(UV);
	float core = exp(-r * r * mix(90.0, 16.0, far_)) * 1.5 * (1.0 - dome);
	float halo = pow(max(1.0 - r, 0.0), 2.6) * (0.16 + 0.2 * misty) + 0.1 * exp(-r * r * 14.0);
	halo = mix(halo, 0.13 * exp(-r * r * 5.0) * smoothstep(1.0, 0.6, r), dome);
	ALBEDO = mix(lamp_light, vec3(1.0, 0.86, 0.66), clamp(core, 0.0, 1.0)) * (core + halo) * seen * lit;
}

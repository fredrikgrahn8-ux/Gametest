shader_type spatial;
// What is seen of each of the outpost's lamps beside its own face (client/OutpostLights.cs gives the values): far off, where a lamp is a pixel or two, a point; near by nothing but what mist and rain show, a faint shine that follows the
// strip and lies on the side that it shines to, and a cone down from it. Its normal is the way that the lamp shines, UV2 how large it is and how many pixels it has at the least, and COLOR its number, its sort, which way its strip lies
// and how long that is.
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled, skip_vertex_transform;

uniform float lit = 0.0;
uniform float misty = 0.0;
// How bright the middle of a point is; where what is bright spreads over the picture of itself, it has to be less, or a lamp far off is a sun.
uniform float bright = 1.9;
// What is left of a lamp half a kilometre off, where all of them lie in the same few pixels and their light is added up.
uniform float among_others = 1.0;
uniform vec3 lamp_light = vec3(1.0, 0.69, 0.39);

const float BEACON = 3.0, DOME = 4.0, CONE = 5.0;

varying float seen;
varying float far_; // how nearly it is no more than a point
varying flat float sort;
varying vec2 spread; // how far aside of the cone's middle, and how wide it is there: a share of the two would bend where its two halves meet
varying flat vec2 strip; // half of its strip, in the square's own measure
varying flat vec2 onward; // which way it shines there

void vertex() {
	vec3 at = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 way = normalize(mat3(MODELVIEW_MATRIX) * NORMAL);
	vec3 here = normalize(-at);
	sort = floor(COLOR.g * 255.0 + 0.5);
	float before = dot(here, way);
	float away = length(at);
	// The engine turns the picture over in this matrix, so its sign says nothing.
	float pixel = away * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
	float mist = smoothstep(0.05, 0.6, misty);
	// It is what hangs in the air between that shows a lamp's light: close to it there is next to nothing of that.
	mist *= smoothstep(5.0, 28.0, away);
	spread = vec2(0.0, 1.0);
	strip = vec2(0.0);
	onward = vec2(0.0);
	far_ = 0.0;
	if (sort > CONE - 0.5) {
		// It stands along the way of the light, and turns round that to the camera; in clear air it is nothing at all.
		vec3 aside = normalize(cross(way, here) + vec3(1e-5, 0.0, 0.0));
		float on = UV.y * 0.5 + 0.5;
		spread = vec2(UV.x, 1.0) * mix(0.08, UV2.y, on);
		at += way * on * UV2.x + aside * spread.x;
		// A flood lights so much more air that its cone has to be stronger to be seen at all.
		seen = mist * (1.0 - 0.75 * abs(before)) * (1.0 - smoothstep(40.0, 90.0, away)) * step(0.001, lit) * (UV2.x > 10.0 ? 1.8 : 1.0);
		VERTEX = seen > 0.001 ? at : vec3(0.0);
	} else {
		float least = UV2.y * pixel;
		far_ = sort > DOME - 0.5 ? 0.0 : smoothstep(0.5, 1.7, least / UV2.x);
		// From where one comes home a lamp is less than a pixel, and what the eye makes of it is more than that.
		least *= 1.0 + 0.7 * far_;
		bool is_beacon = sort > BEACON - 0.5 && sort < DOME - 0.5;
		float size = max(UV2.x * (0.35 + (is_beacon ? 0.45 : 1.1) * mist), least);
		// Near by one sees nothing of a lamp from over its housing; far off there is always something that it lights.
		seen = sort > BEACON - 0.5 ? 1.0 : sort > 0.5 && sort < 1.5 ? 0.1 + 1.3 * pow(max(before, 0.0), 5.0) : mix(smoothstep(-0.1, 0.4, before), smoothstep(-0.7, 0.3, before), far_);
		if (sort > DOME - 0.5) {
			// Over the roofs one sees from afar that somebody is at home: the air itself is lit.
			seen = smoothstep(70.0, 220.0, away) * (0.6 + 0.6 * misty);
		} else if (is_beacon) {
			// It is seen from everywhere; but close to it one sees its lit face, and hardly more.
			seen = mix(0.5, 1.0, far_);
		} else if (sort > 0.5 && sort < 1.5) {
			// What rain shows of a flood is its cone.
			seen *= far_;
		} else {
			seen *= max(mist, far_);
		}
		seen *= exp(-away * (0.0004 + 0.0022 * misty)) * mix(1.0, 0.8, far_) * mix(1.0, among_others, smoothstep(100.0, 450.0, away));
		float turn = COLOR.b * PI;
		vec3 half_ = mat3(MODELVIEW_MATRIX) * vec3(cos(turn), 0.0, sin(turn)) * COLOR.a * 2.0;
		strip = half_.xy / max(size, 1e-3) * (1.0 - far_);
		onward = way.xy;
		// Far off its own housing must not hide what is made larger than it is.
		at += here * min(0.14 + 1.6 * far_, 0.3 * away);
		at.xy += UV * size;
		VERTEX = at;
		if (seen < 0.001) {
			VERTEX = vec3(0.0);
		}
	}
	NORMAL = vec3(0.0, 0.0, 1.0);
}

void fragment() {
	float shine;
	float core = 0.0;
	if (sort > CONE - 0.5) {
		float on = UV.y * 0.5 + 0.5;
		shine = 0.16 * (1.0 - smoothstep(0.0, 1.0, abs(spread.x) / spread.y)) * (1.0 - on) * (1.0 - on) * smoothstep(0.0, 0.04, on);
	} else if (sort > DOME - 0.5) {
		float r = length(UV);
		shine = 0.13 * exp(-r * r * 5.0) * (1.0 - smoothstep(0.6, 1.0, r));
	} else {
		// How far it is from the strip, and most of it on the side that is lit.
		vec2 off = UV - strip * clamp(dot(UV, strip) / max(dot(strip, strip), 1e-5), -1.0, 1.0);
		float r = length(off);
		float side = mix(0.5 + 0.5 * smoothstep(-0.3, 0.3, dot(UV, onward)), 1.0, far_);
		core = exp(-r * r * 16.0) * bright * far_ * (sort > BEACON - 0.5 ? 0.8 : 1.0);
		shine = pow(max(1.0 - r, 0.0), 2.6) * 0.17 * side * (1.0 - smoothstep(0.7, 1.0, length(UV)));
	}
	ALBEDO = mix(lamp_light, vec3(1.0, 0.78, 0.52), clamp(core, 0.0, 1.0)) * (core + shine) * seen * lit;
}

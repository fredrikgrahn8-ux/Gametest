shader_type spatial;
// The strands that hang from the lift's line (LandTether): the wind moves them, so slowly that one sees it only when one stands and looks. The line itself hangs still.
// Far off one is thinner than a pixel and would be drawn as a row of dashes: it is drawn a pixel broad there, and so much fainter, until it is not there at all.

// The way that the wind goes, along x and z: highland.gdshaderinc has it too.
const vec2 WIND = vec2(0.92, 0.39);

// So far each is moved at the most.
uniform float metres = 1.1;

// Half of the thinnest, from corner to corner.
const float HALF = 0.05;

// Where they begin to go, and where the last is gone.
const float ENDS_FROM = 300.0;
const float ENDS_AT = 750.0;

varying flat vec3 tone;
varying float seen;

void vertex() {
	// How much each point is moved lies beside its colour; and each strand has a time of its own, for they hang apart.
	float when = dot(VERTEX.xz, vec2(0.021, 0.034));
	float sways = 0.65 * sin(TIME * 0.41 + when) + 0.35 * sin(TIME * 0.67 + 2.3 * when);
	VERTEX.xz += COLOR.a * metres * (WIND * sways + vec2(-WIND.y, WIND.x) * 0.3 * sin(TIME * 0.53 + 1.7 * when));
	// Its points look away from its middle (WreckMaker.Beam).
	float away = length((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz);
	float needs = 0.7 * away * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
	VERTEX += NORMAL * max(needs - HALF, 0.0);
	// The root, or they would be seen no farther than a stone's throw.
	seen = sqrt(min(HALF / needs, 1.0)) * (1.0 - smoothstep(ENDS_FROM, ENDS_AT, away));
	tone = mix(pow(max((COLOR.rgb + 0.055) / 1.055, 0.0), vec3(2.4)), COLOR.rgb / 12.92, lessThan(COLOR.rgb, vec3(0.04045)));
}

void fragment() {
	ALBEDO = tone;
	ALPHA = seen;
	METALLIC = 0.25;
	ROUGHNESS = 0.66;
}

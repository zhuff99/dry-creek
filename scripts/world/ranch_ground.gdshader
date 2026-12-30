shader_type canvas_item;

// World-space detail, fixed to the dirt as the camera follows the player.
varying vec2 ground;

void vertex() {
	ground = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

float hash(vec2 p) {
	vec3 q = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float noise(vec2 p) {
	vec2 f = smoothstep(vec2(0.0), vec2(1.0), fract(p));
	vec2 g = floor(p);
	return mix(mix(hash(g), hash(g + vec2(1, 0)), f.x),
			   mix(hash(g + vec2(0, 1)), hash(g + vec2(1, 1)), f.x), f.y);
}

void fragment() {
	vec2 p = floor(ground);
	vec3 pigment = texture(TEXTURE, UV).rgb;
	if (pigment.b > pigment.r + 0.15) {
		// Short, stepped glints in the current. Leave the bank intact.
		float t = floor(TIME * 8.0) / 8.0;
		float wave = noise(vec2(p.x * 0.13 - t, p.y * 0.8 + t * 0.35));
		COLOR.rgb *= vec3(0.78, 0.96, 0.99) + step(0.66, wave) * 0.06;
		COLOR.rgb += vec3(0.42, 0.28, 0.16) * step(0.85, wave);
	} else {
		// Broad bands of ochre, broken up with small grains of sand.
		float clay = noise(p / vec2(41.0, 20.0)) * 0.68 + noise(p / vec2(8.0, 4.0)) * 0.32;
		float band = floor(clay * 5.0) - 2.0;
		float grain = hash(p);
		COLOR.rgb *= vec3(1.075, 1.01, 0.925) + band * vec3(0.022, 0.032, 0.038);
		COLOR.rgb *= 1.0 + step(0.978, grain) * 0.085 - step(grain, 0.018) * 0.08;
	}
}

shader_type canvas_item;
render_mode unshaded;

// Blue Marble solo aporta el albedo y la máscara de nubes ya acreditados.
// La esfera, la atmósfera y el cielo son propios y no simulan condiciones en vivo.
uniform sampler2D earth_albedo : source_color, filter_linear, repeat_enable;
uniform sampler2D earth_clouds : filter_linear, repeat_enable;

float star_hash(vec2 seed) {
	vec3 v = fract(vec3(seed.xyx) * 0.1031);
	v += dot(v, v.yzx + 33.33);
	return fract((v.x + v.y) * v.z);
}

vec3 star_field(vec2 field, float cells, float cutoff, float amplitude) {
	vec2 grid = field * cells;
	vec2 id = floor(grid);
	float seed = star_hash(id);
	if (seed < cutoff) {
		return vec3(0.0);
	}
	vec2 center = 0.25 + vec2(star_hash(id + 19.7), star_hash(id + 91.2)) * 0.5;
	float energy = star_hash(id + 274.3);
	float radius = mix(0.07, 0.19, energy * energy);
	float dist = length(fract(grid) - center);
	float core = 1.0 - smoothstep(radius * 0.23, radius, dist);
	float halo = 1.0 - smoothstep(radius, radius * 2.4, dist);
	vec3 tint = mix(vec3(0.58, 0.74, 1.0), vec3(1.0, 0.83, 0.61), star_hash(id + 45.9));
	return tint * (core + halo * 0.10) * mix(0.26, 1.0, energy) * amplitude;
}

void fragment() {
	float aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
	vec2 screen = UV;
	vec2 sky = screen * vec2(aspect, 1.0);
	vec3 space = mix(vec3(0.009, 0.015, 0.029), vec3(0.018, 0.032, 0.052),
		smoothstep(0.28, 1.0, screen.y));
	space += star_field(sky + vec2(0.37, 0.71), 108.0, 0.995, 0.36);
	space += star_field(sky + vec2(0.81, 0.16), 67.0, 0.995, 0.27);

	// Escena de portada; la nave y las ventanas no dependen de este encuadre.
	vec2 p = (screen - vec2(0.82, 0.39)) * vec2(aspect, -1.0) / 0.47;
	float radius = length(p);
	vec3 sun = normalize(vec3(-0.41, 0.57, 0.62));
	vec3 result = space;
	if (radius < 1.044) {
		// El día, la atmósfera y las nubes reciben luz de la misma dirección.
		vec2 edge_dir = p / max(radius, 0.0001);
		float edge_day = smoothstep(-0.24, 0.73, dot(edge_dir, sun.xy));
		float outside = max(0.0, radius - 1.0);
		float air = exp(-outside * 118.0) * (1.0 - smoothstep(0.020, 0.044, outside));
		vec3 blue = mix(vec3(0.080, 0.162, 0.250), vec3(0.20, 0.46, 0.72), edge_day);
		result += blue * air * mix(0.14, 0.79, edge_day);

		if (radius < 1.002) {
			float front = sqrt(max(0.0, 1.0 - radius * radius));
			vec3 n = normalize(vec3(p, front));
			// Cámara oblicua sobre el Atlántico, fija para no distraer al jugar.
			vec3 globe = p.x * vec3(0.7071068, 0.7071068, 0.0)
				+ p.y * vec3(0.2418448, -0.2418448, 0.9396926)
				+ front * vec3(0.6644630, -0.6644630, -0.3420201);
			vec2 coords = vec2(atan(globe.y, globe.x) / TAU + 0.5,
				0.5 - asin(clamp(globe.z, -1.0, 1.0)) / PI);
			vec3 land = texture(earth_albedo, coords).rgb;
			float clouds = smoothstep(0.28, 0.89, texture(earth_clouds, coords).r);
			vec3 surface = mix(land * vec3(0.88, 0.95, 1.0), vec3(0.68, 0.76, 0.85), clouds * 0.56);
			float mu = dot(n, sun);
			float day = smoothstep(-0.075, 0.18, mu);
			vec3 shade = surface * (vec3(0.033, 0.048, 0.072)
				+ vec3(0.88, 0.91, 0.97) * day * (0.32 + 0.62 * max(mu, 0.0)));
			float haze = pow(1.0 - front, 3.0) * day;
			shade += vec3(0.12, 0.30, 0.54) * haze * 0.74;
			float rim = 1.0 - smoothstep(0.978, 1.0, radius);
			shade += blue * (1.0 - rim) * mix(0.12, 0.74, edge_day);
			result = mix(result, shade, 1.0 - smoothstep(0.998, 1.002, radius));
		}
	}
	result = mix(result * 0.10, result, smoothstep(0.22, 0.70, screen.x));
	COLOR = vec4(result, 1.0);
}

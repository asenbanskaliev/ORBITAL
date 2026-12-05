shader_type canvas_item;
render_mode unshaded;

// Ilustración de Ajustes, nunca el lienzo ni el contenido de Inicio.
// Texturas cartográficas ya acreditadas en Assets/PlanetMaps/SOURCES.md.
uniform sampler2D earth_albedo : source_color, filter_linear, repeat_enable;
uniform sampler2D earth_clouds : filter_linear, repeat_enable;

float star_seed(vec2 location) {
	vec3 v = fract(vec3(location.xyx) * 0.1031);
	v += dot(v, v.yzx + 33.33);
	return fract((v.x + v.y) * v.z);
}

void fragment() {
	vec2 uv = UV;
	float ratio = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
	vec3 ink = vec3(0.057);
	vec3 result = ink;
	// Grano estelar en los márgenes, nunca detrás de la lectura.
	vec2 pixel = uv / SCREEN_PIXEL_SIZE;
	vec2 grid = pixel / 19.0;
	vec2 id = floor(grid);
	vec2 local = (fract(grid) - vec2(star_seed(id + 12.0), star_seed(id + 37.0))) * 19.0;
	float outside_reading = max(1.0 - smoothstep(0.016, 0.025, uv.x),
		smoothstep(0.957, 0.993, uv.y) * (1.0 - smoothstep(0.72, 0.84, uv.x)));
	float star = (1.0 - smoothstep(0.55, 1.12, length(local)))
		* step(0.88, star_seed(id)) * outside_reading;
	result += vec3(0.049, 0.058, 0.065) * star;

	// Un limbo quieto, fuera de las áreas de Teclas y de la ayuda contextual.
	vec2 p = (uv - vec2(0.938, 1.132)) * vec2(ratio, -1.0) / 0.317;
	float r = length(p);
	float safe = smoothstep(0.64, 0.75, uv.x) * smoothstep(0.775, 0.849, uv.y);
	if (r < 1.035 && safe > 0.0) {
		float sky_edge = 1.0 - smoothstep(0.985, 1.035, r);
		vec3 limbo = 0.33 * vec3(0.21, 0.38, 0.50) * sky_edge;
		result += limbo * safe;
		if (r < 1.0) {
			float front = sqrt(max(0.0, 1.0 - r*r));
			vec3 n = normalize(vec3(p, front));
			vec3 globe = p.x * vec3(0.7071068, 0.7071068, 0.0)
				+ p.y * vec3(0.2418448, -0.2418448, 0.9396926)
				+ front * vec3(0.6644630, -0.6644630, -0.3420201);
			vec2 coords = vec2(atan(globe.y, globe.x) / TAU + 0.5,
				0.5 - asin(clamp(globe.z, -1.0, 1.0)) / PI);
			vec3 map = texture(earth_albedo, coords).rgb;
			float clouds = smoothstep(0.22, 0.89, texture(earth_clouds, coords).r);
			float day = smoothstep(-0.19, 0.70, dot(n, normalize(vec3(-0.60, 0.59, 0.54))));
			vec3 surface = vec3(0.054, 0.063, 0.074)
				+ day * (vec3(0.048, 0.062, 0.075) + map * 0.09 + clouds * 0.029);
			surface += pow(1.0 - front, 3.0) * day * vec3(0.045, 0.075, 0.102);
			result = mix(result, surface, (1.0 - smoothstep(0.993, 1.0, r)) * safe);
		}
	}
	COLOR = vec4(result, 1.0);
}

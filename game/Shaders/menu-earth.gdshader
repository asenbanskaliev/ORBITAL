shader_type canvas_item;
render_mode unshaded;

// Blue Marble solo aporta el albedo y la máscara de nubes ya acreditados.
// La esfera, la atmósfera y el cielo son propios y no simulan condiciones en vivo.
uniform sampler2D earth_albedo : source_color, filter_linear, repeat_enable;
uniform sampler2D earth_clouds : filter_linear, repeat_enable;
uniform float ambient_phase = 0.0;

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

// Silueta civil puramente gráfica. Sus medidas son de pantalla y no
// representan una nave, trayectoria, velocidad o cámara de la simulación.
vec3 rocket_ink(vec2 uv, float aspect, float t) {
	float step = mod(t + 4.5, 23.0) / 23.0;
	float appear = smoothstep(0.0, 0.13, step) * (1.0 - smoothstep(0.75, 0.98, step));
	vec2 center = mix(vec2(0.73, 1.01), vec2(0.86, 0.47), step);
	vec2 local = (uv - center) * vec2(aspect, 1.0);
	vec2 craft = mat2(vec2(0.96, -0.28), vec2(0.28, 0.96)) * local;
	float ax = abs(craft.x);
	float y = craft.y;
	float nose = clamp((y + 0.027) / 0.015, 0.0, 1.0);
	float width = mix(0.0, 0.005, nose);
	float body = (1.0 - smoothstep(width, width + 0.0013, ax))
		* smoothstep(-0.027, -0.025, y) * (1.0 - smoothstep(0.013, 0.015, y));
	float fins = (1.0 - smoothstep(0.007, 0.009, ax))
		* smoothstep(0.005, 0.009, y) * (1.0 - smoothstep(0.015, 0.017, y));
	float plume_width = max(0.001, 0.004 - max(0.0, y - 0.017) * 0.13);
	float plume = (1.0 - smoothstep(plume_width, plume_width + 0.002, ax))
		* smoothstep(0.014, 0.018, y) * (1.0 - smoothstep(0.022, 0.038, y));
	return appear * (vec3(0.49, 0.53, 0.56) * max(body, fins) + vec3(0.63, 0.52, 0.40) * plume * 0.57);
}

void fragment() {
	float aspect = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x;
	vec2 screen = UV;
	vec2 sky = screen * vec2(aspect, 1.0);
	float sway = sin(ambient_phase * 0.092);
	float small_sway = sin(ambient_phase * 0.055);
	vec2 drift = vec2(sway, small_sway);
	vec3 space = mix(vec3(0.009, 0.015, 0.029), vec3(0.018, 0.032, 0.052),
		smoothstep(0.28, 1.0, screen.y));
	space += star_field(sky + vec2(0.37, 0.71) + drift * 0.0029, 108.0, 0.995, 0.36);
	space += star_field(sky + vec2(0.81, 0.16) + drift * 0.0011, 67.0, 0.995, 0.27);

	// Escena de portada; la nave y las ventanas no dependen de este encuadre.
	vec2 p = (screen - vec2(0.82, 0.39) - drift * 0.007) * vec2(aspect, -1.0) / 0.47;
	float radius = length(p);
	vec3 sun = normalize(vec3(-0.41 + small_sway * 0.016, 0.57, 0.62));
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
	result = mix(vec3(0.008, 0.011, 0.017), result, smoothstep(0.43, 0.72, screen.x));
	COLOR = vec4(clamp(result + rocket_ink(screen, aspect, ambient_phase), 0.0, 1.0), 1.0);
}

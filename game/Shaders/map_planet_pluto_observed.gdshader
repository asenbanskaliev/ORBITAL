shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_disable;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

void fragment() {
    // Retrato fijo de la cara observada por New Horizons. No es una textura de todo el globo.
    // La iluminación del montaje original se conserva; no se gira ni se intenta reconstruir la cara oculta.
    vec3 n = normalize(sphere_direction);
    vec2 uv = vec2(0.5) + vec2(n.x, -n.y) * 0.491;
    vec3 observed = texture(surface_map, uv).rgb;
    ALBEDO = mix(observed, vec3(0.42, 0.38, 0.34), 0.045);
}

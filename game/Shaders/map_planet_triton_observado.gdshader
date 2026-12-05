shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_disable;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

void fragment() {
    // Solo la cara registrada: no hay textura posterior, giro ni reiluminación.
    vec3 n = normalize(sphere_direction);
    vec2 uv = vec2(0.5) + vec2(n.x, -n.y) * 0.491;
    vec4 observed = texture(surface_map, uv);
    vec3 plain_night = vec3(0.028, 0.029, 0.032);
    ALBEDO = mix(plain_night, max(observed.rgb, plain_night * .75), observed.a);
}

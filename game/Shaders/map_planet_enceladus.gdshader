shader_type spatial;
render_mode unshaded, cull_back;

uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    // Encuadre editorial fijo del mosaico, sin geología inferida ni órbita solar.
    float lat = radians(-43.0);
    float c = cos(lat);
    float s = sin(lat);
    vec3 q = vec3(n.x, c * n.y + s * n.z, c * n.z - s * n.y);
    vec2 uv = vec2(0.5 + (atan(q.x, q.z) + radians(-76.0)) / TAU,
        clamp(0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI, 0.0007, 0.9993));
    float brightness = texture(surface_map, uv).r;
    vec3 terrain = vec3(0.90, 0.965, 1.0) * mix(0.21, 1.06, brightness);
    vec3 light = normalize(vec3(-0.49, 0.46, 0.74));
    float ndl = dot(n, light);
    float day = smoothstep(-0.05, 0.19, ndl);
    // Sin rim, halo, polvo, plumas ni relieve fabricado.
    ALBEDO = terrain * (0.047 + day * (0.42 + 0.50 * max(ndl, 0.0)));
}

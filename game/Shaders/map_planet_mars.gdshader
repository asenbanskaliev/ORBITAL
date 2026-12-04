shader_type spatial;
render_mode unshaded, cull_back;

uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.65, 0.70, 0.49);
uniform float surface_longitude = 0.0;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    // Encuadre editorial fijo, no depende de la cámara ni da una hora local.
    float lat = radians(16.0);
    float c = cos(lat);
    float s = sin(lat);
    vec3 q = vec3(n.x, c * n.y + s * n.z, c * n.z - s * n.y);
    vec2 uv = vec2(0.5 + (atan(q.x, q.z) + radians(-51.0) + surface_longitude) / TAU,
        clamp(0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI, 0.0007, 0.9993));
    vec3 mosaic = texture(surface_map, uv).rgb;
    float polar = (1.0 - smoothstep(0.015, 0.08, uv.y)) * smoothstep(0.48, 0.86, mosaic.r);
    vec3 clay = mosaic * vec3(1.09, 0.78, 0.71);
    clay = mix(clay, mosaic * vec3(0.70, 0.70, 0.71), polar * 0.83);
    vec3 light = normalize(sun_direction);
    float ndl = dot(n, light);
    float day = smoothstep(-0.04, 0.22, ndl);
    // Reborde interno cálido: nunca dibuja por fuera del radio del mapa.
    float grazing = pow(1.0 - max(0.0, n.z), 7.0);
    vec3 rim = vec3(0.41, 0.16, 0.077) * grazing * smoothstep(0.1, 0.65, ndl) * 0.40;
    ALBEDO = clay * (0.043 + day * (0.55 + 0.42 * max(ndl, 0.0))) + rim;
}

shader_type spatial;
render_mode unshaded, cull_back;

uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.65, 0.70, 0.49);
uniform float surface_longitude = 0.0;
uniform bool live_inputs = false;
uniform bool measured_relief = false;
uniform sampler2D relief_map : filter_linear_mipmap, repeat_enable;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

vec2 mars_uv(vec3 n) {
    // Conserva la inclinación editorial y desplaza sólo la longitud de superficie.
    float lat = radians(16.0);
    float c = cos(lat);
    float s = sin(lat);
    vec3 q = vec3(n.x, c * n.y + s * n.z, c * n.z - s * n.y);
    return vec2(0.5 + (atan(q.x, q.z) + radians(-51.0) + surface_longitude) / TAU,
        clamp(0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI, 0.0007, 0.9993));
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    vec2 uv = mars_uv(n);
    vec3 mosaic = texture(surface_map, uv).rgb;
    float polar = (1.0 - smoothstep(0.015, 0.08, uv.y)) * smoothstep(0.48, 0.86, mosaic.r);
    vec3 clay = mosaic * vec3(1.09, 0.78, 0.71);
    clay = mix(clay, mosaic * vec3(0.70, 0.70, 0.71), polar * 0.83);
    vec3 light = normalize(sun_direction);
    float ndl = dot(n, light);
    float day = smoothstep(-0.04, 0.22, ndl);
    float slope = 0.0;
    if (live_inputs && measured_relief) {
        vec3 step_n = normalize(n + (light - n * ndl) * 0.006);
        float lift = texture(relief_map, mars_uv(step_n)).r - texture(relief_map, uv).r;
        slope = clamp(lift * 1.15, -0.07, 0.07);
    }
    // Reborde interno cálido: nunca dibuja por fuera del radio del mapa.
    float grazing = pow(1.0 - max(0.0, n.z), 7.0);
    vec3 rim = vec3(0.41, 0.16, 0.077) * grazing * smoothstep(0.1, 0.65, ndl) * 0.40;
    ALBEDO = clay * (0.043 + day * (0.55 + 0.42 * max(ndl, 0.0) - slope)) + rim;
}

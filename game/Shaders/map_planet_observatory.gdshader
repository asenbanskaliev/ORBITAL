shader_type spatial;
render_mode unshaded, cull_back;

uniform bool lunar = false;
uniform bool live_inputs = false;
uniform vec3 sun_direction = vec3(-0.70, 0.65, 0.44);
uniform float surface_longitude = 0.0;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D detail_map : filter_linear_mipmap, repeat_enable;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

vec2 surface_uv(vec3 normal, float latitude, float longitude) {
    float c = cos(latitude);
    float s = sin(latitude);
    vec3 n = vec3(normal.x, c * normal.y + s * normal.z, c * normal.z - s * normal.y);
    return vec2(0.5 + (atan(n.x, n.z) + longitude) / TAU,
                clamp(0.5 - asin(clamp(n.y, -1.0, 1.0)) / PI, 0.0005, 0.9995));
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    if (lunar) {
        // La elevación afecta solo a la luz, nunca al contorno de selección.
        vec2 uv = surface_uv(n, radians(4.0), radians(5.0));
        vec3 sun = normalize(vec3(-0.30, 0.79, 0.58));
        vec3 light_step = normalize(n + (sun - dot(n, sun) * n) * 0.006);
        float lift = texture(detail_map, surface_uv(light_step, radians(4.0), radians(5.0))).r
            - texture(detail_map, uv).r;
        float lambert = dot(n, sun);
        float direct = smoothstep(-0.01, 0.18, lambert);
        float relief = clamp(lift * 2.4, -0.17, 0.17);
        float gray = dot(texture(surface_map, uv).rgb, vec3(0.2126, 0.7152, 0.0722));
        gray = smoothstep(0.08, 0.84, gray);
        float exposure = 0.063 + direct * (0.50 + 0.48 * max(lambert, 0.0) - relief);
        ALBEDO = vec3(1.0, 0.989, 0.970) * gray * exposure;
    } else {
        float longitude = radians(15.0) + (live_inputs ? surface_longitude : 0.0);
        vec2 uv = surface_uv(n, radians(15.0), longitude);
        vec3 sun = live_inputs ? normalize(sun_direction) : normalize(vec3(-0.70, 0.65, 0.44));
        float lambert = dot(n, sun);
        float daylight = smoothstep(-0.055, 0.25, lambert);
        vec3 ground = texture(surface_map, uv).rgb;
        float cloud = smoothstep(0.24, 0.87, texture(detail_map, vec2(uv.x + 0.018, uv.y)).r);
        float cloud_shadow = smoothstep(0.32, 0.92, texture(detail_map, uv + vec2(0.0195, -0.0016)).r);
        float coast_or_water = smoothstep(0.015, 0.065, ground.b - ground.r);
        vec3 sea = ground * vec3(0.82, 0.98, 1.28) + vec3(0.006, 0.022, 0.040);
        ground = mix(ground * vec3(1.14, 1.06, 0.98), sea, coast_or_water);
        vec3 color = mix(ground * (1.0 - 0.17 * cloud_shadow),
                         vec3(0.91, 0.95, 1.0), cloud * 0.83);
        float grazing = pow(1.0 - max(0.0, n.z), 5.0);
        float lit_edge = smoothstep(-0.14, 0.35, lambert);
        vec3 atmos = vec3(0.16, 0.53, 0.79) * grazing * (0.03 + 0.50 * lit_edge);
        ALBEDO = color * (0.036 + daylight * (0.46 + 0.56 * max(lambert, 0.0))) + atmos;
    }
}

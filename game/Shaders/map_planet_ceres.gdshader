shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.57, 0.53, 0.64);
uniform float surface_longitude = 0.85;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

vec2 surface_uv(vec3 n) {
    // Mosaico Dawn FC2, centrado a 180° E, con el norte arriba.
    float lat = radians(12.0);
    vec3 surface = vec3(n.x, n.y * cos(lat) + n.z * sin(lat), n.z * cos(lat) - n.y * sin(lat));
    return vec2(0.5 + (atan(surface.x, surface.z) + surface_longitude) / TAU,
                clamp(0.5 - asin(clamp(surface.y, -1.0, 1.0)) / PI, 0.0005, 0.9995));
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    vec3 sun = normalize(sun_direction);
    vec2 uv = surface_uv(n);
    float source_gray = texture(surface_map, uv).r;
    float polar_mix = smoothstep(0.36, 0.485, abs(uv.y - 0.5));
    // En polos con gran contraste y cobertura incompleta, se atenúa el mosaico sin rellenar con cráteres ficticios.
    float gray = mix(source_gray, 0.49, polar_mix * 0.84);
    float rock = 0.21 + 0.55 * smoothstep(0.16, 0.86, gray);
    float solar = dot(n, sun);
    float daylight = smoothstep(-0.025, 0.15, solar);
    float exposure = daylight * (0.32 + 0.76 * pow(max(solar, 0.0), 0.72));
    // Occator es albedo brillante en el mosaico, nunca luz emitida.
    ALBEDO = vec3(0.030, 0.029, 0.028) + vec3(0.94, 0.925, 0.90) * rock * exposure;
}

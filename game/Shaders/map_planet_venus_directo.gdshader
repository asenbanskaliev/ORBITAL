shader_type canvas_item;
render_mode unshaded;

// Este mapa contiene nubes superiores, nunca la superficie de radar de Magallanes.
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.63, 0.43, 0.64);
uniform float surface_longitude = -0.15;
uniform float cloud_phase = 0.0;
uniform float edge_width = 0.003;
uniform bool editorial_depth = false;

void fragment() {
    // Mismo retrato de nubes, giro retrógrado editorial con el reloj de juego;
    // cloud_phase queda fijo: no se modelan vientos en este banco.
    vec2 p = (UV - vec2(0.5)) * vec2(2.0, -2.0);
    float r2 = dot(p, p);
    if (r2 >= 1.0) {
        discard;
    }
    vec3 n = vec3(p, sqrt(max(1.0-r2, 0.0)));
    vec3 sun = normalize(sun_direction);
    vec2 uv = vec2(0.5 + (atan(n.x, n.z) + surface_longitude + cloud_phase) / TAU,
                   clamp(0.5 - asin(clamp(n.y, -1.0, 1.0)) / PI, 0.0005, 0.9995));
    float soft_cloud = texture(surface_map, uv).r;
    float veil = smoothstep(0.43, 0.86, soft_cloud);
    vec3 cloud_tone = mix(vec3(0.72, 0.61, 0.47), vec3(0.99, 0.955, 0.858), veil);
    float solar = dot(n, sun);
    float diffuse = smoothstep(-0.22, 0.33, solar);
    float broad = 0.38 + 0.60 * pow(max(solar, 0.0), 0.44);
    // La dispersión suave se queda dentro de la silueta y sigue al Sol;
    // no crea halo exterior, no modifica radio, y no realza nubes en la noche.
    float limb = pow(1.0 - clamp(n.z, 0.0, 1.0), 3.8) * smoothstep(-0.21, 0.64, solar);
    vec3 shade = vec3(0.044, 0.033, 0.025) + cloud_tone * (diffuse * broad * 0.94)
        + vec3(0.16, 0.117, 0.068) * limb;
    if (editorial_depth) {
        // Dos lecturas del mismo mapa de nubes, a distinta altura aparente;
        // la segunda no es un mapa de relieve ni una capa meteorológica.
        float grazing = 1.0 - n.z;
        vec2 shift = vec2(0.010, -0.003) * (0.32 + grazing)
            + vec2(sun.x * 0.004, -sun.y * 0.003);
        float lower_cloud = texture(surface_map, uv + shift).r;
        float density = smoothstep(0.30, 0.81, soft_cloud);
        float lower = smoothstep(0.33, 0.80, lower_cloud);
        vec3 under = mix(vec3(0.75, 0.65, 0.53), vec3(0.923, 0.863, 0.765), lower);
        vec3 over = mix(vec3(0.83, 0.76, 0.66), vec3(0.993, 0.963, 0.900), density);
        vec3 cloud = mix(under * (1.0 - 0.09 * density), over, 0.28 + 0.41 * density);
        // Añade curvatura al terminador y dispersión cálida, confinada al disco.
        float curved = solar + 0.072 * grazing;
        float light = smoothstep(-0.15, 0.30, curved);
        float lambert = 0.27 + 0.68 * pow(max(curved, 0.0), 0.56);
        float rim = pow(grazing, 4.8) * smoothstep(-0.07, 0.50, curved);
        float twilight = smoothstep(-0.17, 0.04, curved) * (1.0 - smoothstep(0.08, 0.29, curved));
        shade = vec3(0.033, 0.026, 0.022) + cloud * light * lambert
            + vec3(0.17, 0.115, 0.068) * rim
            + vec3(0.16, 0.106, 0.070) * twilight * (0.17 + 0.22 * grazing);
    }
    COLOR = vec4(shade, 1.0 - smoothstep(1.0 - edge_width, 1.0, sqrt(r2)));
}

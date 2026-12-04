shader_type spatial;
render_mode unshaded, cull_back;

// Este mapa contiene nubes superiores, nunca la superficie de radar de Magallanes.
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.63, 0.43, 0.64);
uniform float surface_longitude = -0.15;
uniform float cloud_phase = 0.0;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

void fragment() {
    vec3 n = normalize(sphere_direction);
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
    ALBEDO = vec3(0.044, 0.033, 0.025) + cloud_tone * (diffuse * broad * 0.94)
        + vec3(0.16, 0.117, 0.068) * limb;
}

shader_type spatial;
render_mode unshaded, cull_back;

uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D detail_map : filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.72, 0.46, 0.53);
uniform float surface_longitude = 0.13;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

vec2 surface_uv(vec3 n) {
    return vec2(0.5 + (atan(n.x, n.z) + surface_longitude) / TAU,
                clamp(0.5 - asin(clamp(n.y, -1.0, 1.0)) / PI, 0.0005, 0.9995));
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    vec3 sun = normalize(sun_direction);
    vec2 uv = surface_uv(n);
    float rock = texture(surface_map, uv).r;
    float solar = dot(n, sun);
    vec3 toward_light = normalize(n + (sun - n * solar) * 0.006);
    // El albedo original está centrado a 180° E; la rejilla USGS usa 0° E.
    vec2 register_dem = vec2(0.5, 0.0);
    float elevation = texture(detail_map, uv + register_dem).r;
    float lit_elevation = texture(detail_map, surface_uv(toward_light) + register_dem).r;
    float emboss = clamp((lit_elevation - elevation) * 2.25, -0.14, 0.14);
    float day = smoothstep(-0.018, 0.115, solar);
    float tone = smoothstep(0.11, 0.88, rock);
    float exposure = day * (0.34 + 0.72 * max(solar, 0.0) - emboss);
    // Mercurio carece de una atmósfera densa; sin borde luminiscente.
    ALBEDO = vec3(0.024, 0.022, 0.020) + vec3(0.88, 0.836, 0.806) * tone * exposure;
}

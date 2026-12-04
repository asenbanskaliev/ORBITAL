shader_type spatial;
render_mode unshaded, cull_back;

uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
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
    // Microrelieve de apariencia derivado de luminancia, no un DEM ni geometría.
    float lit_sample = texture(surface_map, surface_uv(toward_light)).r;
    float emboss = clamp((lit_sample - rock) * 1.7, -0.13, 0.13);
    float day = smoothstep(-0.018, 0.115, solar);
    float tone = smoothstep(0.11, 0.88, rock);
    float exposure = day * (0.34 + 0.72 * max(solar, 0.0) - emboss);
    // Mercurio carece de una atmósfera densa; sin borde luminiscente.
    ALBEDO = vec3(0.024, 0.022, 0.020) + vec3(0.88, 0.836, 0.806) * tone * exposure;
}

shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.54, 0.63, 0.60);
uniform float surface_longitude = 1.66;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    vec3 sun = normalize(sun_direction);
    vec2 uv = vec2(0.5 + (atan(n.x, n.z) + surface_longitude) / TAU,
                   clamp(0.5 - asin(clamp(n.y, -1.0, 1.0)) / PI, 0.0005, 0.9995));
    vec4 mapped = texture(surface_map, uv);
    float gray = dot(mapped.rgb, vec3(0.2126, 0.7152, 0.0722));
    vec3 deposits = mix(vec3(gray), mapped.rgb, 0.57);
    // Las regiones sin dato quedan suaves y neutras; no se clona terreno ni se emite luz.
    vec3 surface = mix(vec3(0.68, 0.59, 0.43), deposits, mapped.a);
    float solar = dot(n, sun);
    float day = smoothstep(-0.028, 0.17, solar);
    float exposure = day * (0.30 + 0.72 * pow(max(solar, 0.0), 0.59));
    ALBEDO = vec3(0.036, 0.028, 0.020) + surface * exposure;
}

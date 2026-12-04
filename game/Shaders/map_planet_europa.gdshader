shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.61, 0.52, 0.61);
uniform float surface_longitude = 2.20;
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
    // El origen es pancromático: marfil y tono pardo prudente son colorización propia, no RGB medido.
    float ice = smoothstep(0.26, 0.65, mapped.r);
    vec3 painted = mix(vec3(0.57, 0.45, 0.375), vec3(0.975, 0.95, 0.895), ice);
    vec3 surface = mix(vec3(0.84, 0.82, 0.78), painted, mapped.a);
    float solar = dot(n, sun);
    float day = smoothstep(-0.055, 0.22, solar);
    float exposure = day * (0.38 + 0.60 * pow(max(solar, 0.0), 0.68));
    ALBEDO = vec3(0.042, 0.038, 0.035) + surface * exposure;
}

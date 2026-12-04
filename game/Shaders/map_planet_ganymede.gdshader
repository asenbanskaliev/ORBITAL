shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.61, 0.52, 0.61);
uniform float surface_longitude = -1.42;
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
    // El origen es pancromático: la paleta es de presentación, no RGB medido.
    float ice = smoothstep(0.14, 0.56, mapped.r);
    vec3 painted = mix(vec3(.29, .31, .32), vec3(.84, .83, .80), ice);
    vec3 surface = mix(vec3(.50, .51, .51), painted, mapped.a);
    float solar = dot(n, sun);
    float day = smoothstep(-0.055, 0.22, solar);
    float exposure = day * (0.35 + 0.64 * pow(max(solar, 0.0), 0.68));
    ALBEDO = vec3(.033, .035, .037) + surface * exposure;
}

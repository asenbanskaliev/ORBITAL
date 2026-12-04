shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.61, 0.52, 0.61);
uniform float surface_longitude = -0.65;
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
    float ice = smoothstep(0.07, 0.58, mapped.r);
    vec3 painted = mix(vec3(.20, .178, .155), vec3(.74, .69, .63), ice);
    vec3 surface = mix(vec3(.33, .30, .27), painted, mapped.a);
    float solar = dot(n, sun);
    float day = smoothstep(-0.055, 0.22, solar);
    float exposure = day * (0.32 + 0.64 * pow(max(solar, 0.0), 0.68));
    ALBEDO = vec3(.026, .023, .020) + surface * exposure;
}

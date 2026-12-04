shader_type canvas_item;

uniform bool lunar = false;
uniform float ui_seconds = 0.0;

float cloud_hash(vec2 xy) {
    return fract(sin(dot(xy, vec2(101.3, 217.1))) * 41758.5123);
}

float cloud_noise(vec2 xy) {
    vec2 i = floor(xy);
    vec2 f = fract(xy);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(cloud_hash(i), cloud_hash(i + vec2(1.0, 0.0)), f.x),
        mix(cloud_hash(i + vec2(0.0, 1.0)), cloud_hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
    vec2 radial = UV - 0.5;
    if (lunar) {
        // Pequeña oscilación de cámara del retrato; no es rotación del planeta.
        float angle = 0.065 * sin(ui_seconds * 0.74);
        float cs = cos(angle);
        float sn = sin(angle);
        vec2 sample_uv = vec2(radial.x * cs - radial.y * sn, radial.x * sn + radial.y * cs) + 0.5;
        COLOR = texture(TEXTURE, sample_uv);
    } else {
        vec4 base = texture(TEXTURE, UV);
        // Las bandas cruzan el retrato fijo, atenuadas en el limbo y lado nocturno.
        vec2 sphere = radial * 2.37;
        float z = sqrt(max(1.0 - dot(sphere, sphere), 0.0));
        vec2 p = vec2(sphere.x * 4.3 + z * 1.65, sphere.y * 11.6) + vec2(-ui_seconds * 0.31, -ui_seconds * 0.035);
        p.y += cloud_noise(p * 0.56 + 8.0) * 0.71;
        float q = cloud_noise(p) * 0.63 + cloud_noise(p * 2.16 - 4.1) * 0.37;
        float lit = smoothstep(-0.15, 0.42, dot(vec3(sphere.x, -sphere.y, z), normalize(vec3(-0.72, 0.48, 0.77))));
        float band = smoothstep(0.52, 0.78, q) * smoothstep(0.02, 0.45, z) * lit * 0.36;
        COLOR = vec4(mix(base.rgb, vec3(0.83, 0.91, 0.99), band * base.a), base.a);
    }
}

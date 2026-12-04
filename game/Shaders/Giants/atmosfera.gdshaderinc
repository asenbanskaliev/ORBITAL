uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.56, 0.63, 0.60);
uniform float surface_longitude = 0.0;
uniform float cloud_phase = 0.0;
varying vec3 sphere_direction;

void vertex() {
    sphere_direction = VERTEX;
}

vec2 cloud_uv(vec3 n) {
    // Solo orientación visual: no inclina la órbita ni modifica la silueta.
    float c = cos(AXIS_ROLL), s = sin(AXIS_ROLL);
    vec3 nr = vec3(c*n.x + s*n.y, -s*n.x + c*n.y, n.z);
    c = cos(AXIS_TILT);
    s = sin(AXIS_TILT);
    vec3 q = vec3(nr.x, c*nr.y + s*nr.z, c*nr.z - s*nr.y);
    return vec2(0.5 + (atan(q.x, q.z) + surface_longitude + cloud_phase * sin(11.0 * q.y)) / TAU,
                clamp(0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI, 0.001, 0.999));
}

void fragment() {
    vec3 n = normalize(sphere_direction);
    vec3 sun = normalize(sun_direction);
    float ndl = dot(n, sun);
    float day = smoothstep(-0.095, 0.205, ndl);
    float soft_terminator = smoothstep(-0.25, 0.28, ndl);
    vec3 clouds = texture(surface_map, cloud_uv(n)).rgb;
    float skim = pow(1.0-max(0.0, n.z), 4.1);
    vec3 lit = clouds * (0.56 + 0.41 * pow(max(ndl, 0.0), 0.68));
    // Dispersión y bruma dentro del disco; no se emplean mapas de elevación
    // ni niebla volumétrica. La composición común conserva máscara y órbitas.
    vec3 haze = LIMB_COLOR * skim * (0.014 + LIMB_GAIN * soft_terminator);
    ALBEDO = mix(NIGHT_COLOR, lit, day) + haze;
}

shader_type spatial;
render_mode unshaded, cull_back;

uniform bool lunar = false;
varying vec3 p_local;

void vertex() {
    p_local = VERTEX;
}

float hash3(vec3 p) {
    return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453);
}

float noise3(vec3 p) {
    vec3 i = floor(p);
    vec3 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float ax = mix(hash3(i), hash3(i + vec3(1,0,0)), f.x);
    float bx = mix(hash3(i + vec3(0,1,0)), hash3(i + vec3(1,1,0)), f.x);
    float ay = mix(hash3(i + vec3(0,0,1)), hash3(i + vec3(1,0,1)), f.x);
    float by = mix(hash3(i + vec3(0,1,1)), hash3(i + vec3(1,1,1)), f.x);
    return mix(mix(ax, bx, f.y), mix(ay, by, f.y), f.z);
}

float terrain(vec3 p) {
    return noise3(p) * 0.53 + noise3(p * 2.11 + 12.4) * 0.26
        + noise3(p * 4.29 - 8.5) * 0.14 + noise3(p * 8.58 + 28.1) * 0.07;
}

// Perfil continuo de depresión y reborde; sólo sombreado, sin colisión.
float crater(vec3 p, vec3 center, float radius) {
    float x = distance(p, normalize(center)) / radius;
    float bowl = 1.0 - smoothstep(0.20, 0.84, x);
    float ridge = smoothstep(0.66, 0.92, x) * (1.0 - smoothstep(0.93, 1.20, x));
    return (ridge * 0.26 - bowl * 0.30) * radius;
}

float lunar_height(vec3 p) {
    return crater(p, vec3(-0.28, 0.27, 0.92), 0.235)
        + crater(p, vec3(0.21, -0.37, 0.92), 0.154)
        + crater(p, vec3(-0.52, -0.35, 0.78), 0.115)
        + crater(p, vec3(0.35, 0.36, 0.86), 0.104)
        + crater(p, vec3(-0.13, -0.52, 0.86), 0.081)
        + crater(p, vec3(0.43, -0.01, 0.91), 0.185)
        + crater(p, vec3(-0.51, 0.58, 0.63), 0.140)
        + crater(p, vec3(0.10, 0.10, 0.98), 0.056);
}

void fragment() {
    vec3 p = normalize(p_local);
    vec3 sun = normalize(vec3(-0.72, 0.48, 0.77));
    float ndl = dot(p, sun);
    float limb = pow(1.0 - max(p.z, 0.0), 3.2);
    if (lunar) {
        float h = lunar_height(p);
        vec3 tangent_sun = sun - p * ndl;
        float ds = (lunar_height(normalize(p + tangent_sun * 0.017)) - h) / 0.017;
        float fine = terrain(p * 19.0 + 44.0);
        float maria = smoothstep(0.45, 0.60, terrain(p * 4.3 + 30.0));
        vec3 rock = mix(vec3(0.32, 0.33, 0.36), vec3(0.58, 0.55, 0.51), 1.0 - maria * 0.56);
        rock *= 0.82 + fine * 0.32 + clamp(h * 3.0, -0.15, 0.12);
        float light = max(0.0, ndl - ds * 0.8);
        ALBEDO = rock * (0.13 + light * 0.96);
    } else {
        float landmass = terrain(p * 3.25 + vec3(5, 2, -4));
        float land = smoothstep(0.492, 0.516, landmass);
        float shoal = smoothstep(0.469, 0.510, landmass) * (1.0 - land);
        float surface = terrain(p * 12.0 - 11.0);
        vec3 sea = mix(vec3(0.025, 0.135, 0.34), vec3(0.055, 0.345, 0.49), shoal);
        vec3 ground = mix(vec3(0.12, 0.27, 0.16), vec3(0.57, 0.43, 0.24), smoothstep(0.45, 0.72, surface));
        ground = mix(ground, vec3(0.82, 0.88, 0.89), smoothstep(0.77, 0.94, abs(p.y)));
        float cloud = smoothstep(0.54, 0.67, terrain(p * vec3(5.3, 10.1, 5.3) - vec3(2, 8, 8)));
        vec3 albedo = mix(mix(sea, ground, land), vec3(0.92, 0.96, 1.0), cloud * 0.79);
        float gleam = pow(max(dot(p, normalize(sun + vec3(0,0,1))), 0.0), 52.0);
        float twilight = smoothstep(-0.21, 0.55, ndl);
        ALBEDO = albedo * (0.105 + 0.94 * max(0.0, ndl))
            + vec3(0.20, 0.46, 0.92) * limb * twilight * 0.60
            + vec3(0.47, 0.62, 0.66) * gleam * (1.0 - land) * (1.0 - cloud) * 0.45;
    }
}

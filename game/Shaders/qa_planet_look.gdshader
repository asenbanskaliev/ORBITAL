shader_type spatial;
render_mode unshaded, cull_back;

uniform bool lunar = false;
uniform float qa_tint = 1.0;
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

// Relieve puramente visual: desgaste y deformación local rompen el borde circular.
float crater(vec3 p, vec3 center, float radius, float age, float rough) {
    vec3 n = normalize(center);
    vec3 q = p - n;
    float x = length(q) / radius;
    if (x > 1.48) return 0.0;
    float warp = sin(dot(q, vec3(19.2, 17.4, -12.1)) / max(radius * 1.5, 0.045));
    x *= 1.0 + (0.008 + age * 0.015) * warp + 0.095 * dot(q, vec3(0.9,-0.5,0.3)) / radius;
    float bowl = 1.0 - smoothstep(0.12 + age * 0.14, 0.83, x);
    float ridge = smoothstep(0.60, 0.94, x) * (1.0 - smoothstep(0.92, 1.20 + age * 0.16, x));
    float wear = 1.0 - age * (0.37 + 0.40 * rough);
    return (ridge * 0.11 * wear - bowl * 0.18 * (1.0 - age * 0.24)) * radius;
}

float lunar_height(vec3 p) {
    float rough = noise3(p * 18.0 + 1.7);
    return crater(p, vec3(-0.33, 0.23, 0.92), 0.191, 0.84, rough)
        + crater(p, vec3(-0.41, 0.15, 0.90), 0.073, 0.40, rough)
        + crater(p, vec3(-0.18, 0.35, 0.92), 0.048, 0.18, rough)
        + crater(p, vec3(0.20, -0.37, 0.93), 0.128, 0.24, rough)
        + crater(p, vec3(0.27, -0.48, 0.83), 0.064, 0.61, rough)
        + crater(p, vec3(-0.56, -0.34, 0.75), 0.085, 0.51, rough)
        + crater(p, vec3(-0.49, -0.27, 0.83), 0.040, 0.24, rough)
        + crater(p, vec3(0.36, 0.37, 0.85), 0.066, 0.28, rough)
        + crater(p, vec3(0.40, 0.45, 0.81), 0.038, 0.43, rough)
        + crater(p, vec3(-0.14, -0.53, 0.84), 0.066, 0.61, rough)
        + crater(p, vec3(0.44, -0.02, 0.90), 0.146, 0.76, rough)
        + crater(p, vec3(0.34, 0.01, 0.94), 0.078, 0.37, rough)
        + crater(p, vec3(-0.50, 0.58, 0.64), 0.105, 0.79, rough)
        + crater(p, vec3(-0.56, 0.61, 0.56), 0.036, 0.17, rough)
        + crater(p, vec3(0.11, 0.10, 0.98), 0.031, 0.20, rough)
        + crater(p, vec3(0.03, -0.17, 0.99), 0.048, 0.78, rough)
        + (rough - 0.5) * 0.009;
}

float continental_mask(vec3 p) {
    vec3 q = p * 2.45 + vec3(5, 2, -4);
    vec3 warp = vec3(noise3(q * 0.96 + 9.2), noise3(q * 1.12 - 2.4), noise3(q * 0.90 + 5.2)) - 0.5;
    q += warp * 0.42;
    return noise3(q) * 0.77 + noise3(q * 2.18 - 2.6) * 0.17 + noise3(q * 4.1 + 4.2) * 0.06;
}
void fragment() {
    vec3 p = normalize(p_local);
    vec3 sun = normalize(vec3(-0.72, 0.48, 0.77));
    float ndl = dot(p, sun);
    float limb = pow(1.0 - max(p.z, 0.0), 2.1);
    if (lunar) {
        float h = lunar_height(p);
        vec3 tangent_sun = sun - p * ndl;
        float ds = (lunar_height(normalize(p + tangent_sun * 0.017)) - h) / 0.017;
        float fine = terrain(p * 27.0 + 44.0);
        float mare_basin = noise3(p * 2.35 + vec3(13.2, -10.0, 7.3)) * 0.84 + noise3(p * 5.0 + 9.3) * 0.16;
        float maria = smoothstep(0.47, 0.58, mare_basin);
        vec3 rock = mix(vec3(0.57, 0.55, 0.52), vec3(0.33, 0.34, 0.36), maria * 0.87);
        rock *= 0.89 + fine * 0.22 + clamp(h * 1.7, -0.08, 0.07);
        float light = max(0.0, ndl - ds * 0.80);
        ALBEDO = rock * (0.13 + light * 0.96);
    } else {
        float landmass = continental_mask(p);
        float coast_aa = clamp(fwidth(landmass), 0.005, 0.022);
        float land = smoothstep(0.506 - coast_aa, 0.506 + coast_aa, landmass);
        float shoal = smoothstep(0.478, 0.506, landmass) * (1.0 - land);
        float surface = terrain(p * 12.0 - 11.0);
        vec3 sea = mix(vec3(0.025, 0.135, 0.34), vec3(0.055, 0.345, 0.49), shoal);
        vec3 ground = mix(vec3(0.12, 0.27, 0.16), vec3(0.57, 0.43, 0.24), smoothstep(0.45, 0.72, surface));
        ground = mix(ground, vec3(0.82, 0.88, 0.89), smoothstep(0.77, 0.94, abs(p.y)));
        vec3 cp = p * vec3(3.9, 7.0, 4.3) - vec3(2, 8, 8);
        cp.x += 0.62 * noise3(cp * 0.85 + 14.0);
        cp.y += 0.41 * noise3(cp - 1.2);
        float cloud = smoothstep(0.51, 0.70, terrain(cp));
        float cloud_streak = noise3(cp * vec3(1.01, 1.81, 1.18) + 22.0);
        float cloud_opacity = cloud * mix(0.53, 0.78, cloud_streak);
        vec3 albedo = mix(mix(sea, ground, land), vec3(0.92, 0.96, 1.0), cloud_opacity);
        float gleam = pow(max(dot(p, normalize(sun + vec3(0,0,1))), 0.0), 52.0);
        float twilight = smoothstep(-0.21, 0.55, ndl);
        ALBEDO = albedo * (0.105 + 0.94 * max(0.0, ndl))
            + vec3(0.13, 0.35, 0.73) * limb * twilight * 0.48
            + vec3(0.47, 0.62, 0.66) * gleam * (1.0 - land) * (1.0 - cloud) * 0.45;
    }
    ALBEDO *= qa_tint;
}

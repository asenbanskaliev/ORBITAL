shader_type canvas_item;
render_mode unshaded;

uniform vec3 sun_direction;
uniform float ring_phase = 0.0;
uniform float shimmer = 0.0;
varying float near_layer;
const vec3 SUN_PAINT = vec3(-0.5411, 0.6088, 0.5799);
// Los signos reproducen SaturnRingProjection; +Y arriba y +Z a cámara.
const float CR = 0.9780309;
const float SR = -0.2084599;
const float ST = 0.3894183;
const float CT = 0.9210610;

void vertex() {
    near_layer = COLOR.r;
}

float saturn_umbra(vec3 pt, vec3 sun) {
    float along = dot(pt, sun);
    float miss = dot(pt,pt) - along * along;
    return (1.0 - smoothstep(0.951, 1.071, miss)) * (1.0 - smoothstep(-0.04, 0.02, along));
}

void fragment() {
    vec2 p = (UV - vec2(0.5)) * vec2(4.68, -2.62);
    if (near_layer < 0.5 && dot(p,p) < 1.0) discard;
    vec4 ink = texture(TEXTURE, UV);
    if (ink.a < 0.002) discard;
    float u = p.x * CR + p.y * SR;
    float v = (-p.x * SR + p.y * CR) / ST;
    vec3 world = vec3(p, -v * CT);
    // Neutraliza sólo la iluminación preexistente, sin invertir densidad
    // ni contorno. Volvemos a sombrear con el mismo Sol que ilumina el disco.
    float old_shadow = saturn_umbra(world, SUN_PAINT);
    float new_shadow = saturn_umbra(world, sun_direction);
    vec3 bands = ink.rgb / (1.0 - old_shadow * .72) * (1.0 - new_shadow * .72);
    if (shimmer > 0.0) {
        float r = length(vec2(u,v));
        float radial = max(0.0, 1.0 - abs(r - 1.75) / 0.16);
        float seam = smoothstep(0.0, .13, abs(v) / max(r, 1.0));
        float wave = max(0.0, cos(atan(v, u) * 2.0 + r - ring_phase));
        bands = mix(bands, vec3(1.0,.90,.73), shimmer * radial * seam * (1.0-new_shadow) * wave * wave);
    }
    COLOR = vec4(bands, ink.a);
}

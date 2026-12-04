shader_type canvas_item;
render_mode unshaded;

uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction = vec3(-0.56, 0.63, 0.60);
uniform float surface_longitude = 0.0;
uniform float edge_width = 0.003;
const float AXIS_ROLL = -0.10;
const float AXIS_TILT = 0.10;
const vec3 NIGHT_COLOR = vec3(0.095, 0.067, 0.058);
const vec3 LIMB_COLOR = vec3(0.870, 0.640, 0.410);

void fragment() {
    // Mismo eje que la cámara ortográfica anterior; Z es hacia el observador.
    vec2 p = (UV - vec2(0.5)) * vec2(2.0, -2.0);
    float r2 = dot(p, p);
    if (r2 >= 1.0) {
        discard;
    }
    vec3 n = vec3(p, sqrt(max(1.0-r2, 0.0)));
    float ndl = dot(n, normalize(sun_direction));
    float day = smoothstep(-0.095, 0.205, ndl);
    float soft_terminator = smoothstep(-0.25, 0.28, ndl);
    float c = cos(AXIS_ROLL), s = sin(AXIS_ROLL);
    vec3 nr = vec3(c*n.x + s*n.y, -s*n.x + c*n.y, n.z);
    c = cos(AXIS_TILT);
    s = sin(AXIS_TILT);
    vec3 q = vec3(nr.x, c*nr.y + s*nr.z, c*nr.z - s*nr.y);
    vec2 uv = vec2(0.5 + (atan(q.x, q.z) + surface_longitude) / TAU,
                   clamp(0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI, 0.001, 0.999));
    vec3 clouds = texture(surface_map, uv).rgb;
    float skim = pow(1.0 - n.z, 4.1);
    vec3 lit = clouds * (0.56 + 0.41 * pow(max(ndl, 0.0), 0.68));
    vec3 haze = LIMB_COLOR * skim * (0.014 + 0.18 * soft_terminator);
    COLOR = vec4(mix(NIGHT_COLOR, lit, day) + haze,
        1.0 - smoothstep(1.0 - edge_width, 1.0, sqrt(r2)));
}

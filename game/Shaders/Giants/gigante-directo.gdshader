shader_type canvas_item;
render_mode unshaded;

uniform sampler2D surface_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 sun_direction;
uniform float surface_longitude = 0.0;
uniform float band_phase = 0.0;
uniform float edge_width = 0.003;
uniform vec2 axes;
uniform vec3 night;
uniform vec3 rim;
uniform float rim_gain;
uniform float shear;
void fragment() {
    vec2 p = (UV - vec2(0.5)) * vec2(2.0, -2.0);
    float r2 = dot(p,p);
    if (r2 >= 1.0) discard;
    vec3 n = vec3(p, sqrt(max(1.0-r2, 0.0)));
    float ndl = dot(n, sun_direction);
    float day = smoothstep(-0.15, 0.21, ndl);
    float terminator = smoothstep(-0.25, 0.32, ndl);
    float c = cos(axes.x), s = sin(axes.x);
    vec3 nr = vec3(c*n.x + s*n.y, -s*n.x + c*n.y, n.z);
    c = cos(axes.y);
    s = sin(axes.y);
    vec3 q = vec3(nr.x, c*nr.y + s*nr.z, c*nr.z - s*nr.y);
    // Única muestra: el pequeño cizallamiento de la capa alta no es viento medido.
    float band = shear * sin(q.y * 19.0 + band_phase);
    vec2 uv = vec2(0.5 + (atan(q.x, q.z) + surface_longitude + band) / TAU,
                   clamp(0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI, 0.001, 0.999));
    vec3 clouds = texture(surface_map, uv).rgb;
    float skim = pow(1.0 - n.z, 4.1);
    vec3 lit = clouds * (0.56 + 0.41 * pow(max(ndl, 0.0), 0.68));
    vec3 haze = rim * skim * (0.014 + rim_gain * terminator);
    COLOR = vec4(mix(night, lit, day) + haze,
        1.0 - smoothstep(1.0 - edge_width, 1.0, sqrt(r2)));
}

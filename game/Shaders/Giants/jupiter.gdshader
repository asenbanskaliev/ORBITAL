shader_type spatial;
render_mode unshaded, cull_back;

const float AXIS_ROLL = -0.10;
const float AXIS_TILT = 0.10;
const vec3 NIGHT_COLOR = vec3(0.095, 0.067, 0.058);
const vec3 LIMB_COLOR = vec3(0.870, 0.640, 0.410);
const float LIMB_GAIN = 0.18;

#include "res://Shaders/Giants/atmosfera.gdshaderinc"

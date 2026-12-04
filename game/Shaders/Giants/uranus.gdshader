shader_type spatial;
render_mode unshaded, cull_back;

const float AXIS_ROLL = -1.22;
const float AXIS_TILT = 0.42;
const vec3 NIGHT_COLOR = vec3(0.048, 0.097, 0.111);
const vec3 LIMB_COLOR = vec3(0.470, 0.780, 0.760);
const float LIMB_GAIN = 0.22;

#include "res://Shaders/Giants/atmosfera.gdshaderinc"

shader_type spatial;
render_mode unshaded, cull_back;

const float AXIS_ROLL = -0.21;
const float AXIS_TILT = 0.40;
const vec3 NIGHT_COLOR = vec3(0.099, 0.077, 0.058);
const vec3 LIMB_COLOR = vec3(0.890, 0.710, 0.460);
const float LIMB_GAIN = 0.18;

#include "res://Shaders/Giants/atmosfera.gdshaderinc"

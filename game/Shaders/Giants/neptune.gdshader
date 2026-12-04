shader_type spatial;
render_mode unshaded, cull_back;

const float AXIS_ROLL = -0.18;
const float AXIS_TILT = 0.19;
const vec3 NIGHT_COLOR = vec3(0.038, 0.078, 0.113);
const vec3 LIMB_COLOR = vec3(0.410, 0.700, 0.840);
const float LIMB_GAIN = 0.20;

#include "res://Shaders/Giants/atmosfera.gdshaderinc"

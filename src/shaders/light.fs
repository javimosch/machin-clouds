#version 330
// One slice of the light cache: optical depth from each voxel towards the sun (r) and towards the sky (g).
uniform sampler3D uDensity;
uniform vec3 uSun;
uniform float uSlice;
in vec2 vUv;
out vec2 oDepth;
const vec3 BMIN = vec3(-4.0, 0.0, -4.0), BSIZE = vec3(8.0, 4.0, 8.0);
float march(vec3 p, vec3 dir) {
    float sum = 0.0, t = 0.05, dt = 0.08;
    for (int i = 0; i < 28; i++) {
        vec3 uv = (p + dir * (t + dt * 0.5) - BMIN) / BSIZE;
        if (any(lessThan(uv, vec3(0.0))) || any(greaterThan(uv, vec3(1.0)))) break;
        sum += texture(uDensity, uv).r * dt;
        t += dt;
        dt *= 1.08;
    }
    return sum;
}
void main() {
    vec3 p = BMIN + vec3(vUv, uSlice) * BSIZE;
    oDepth = vec2(march(p, uSun), march(p, vec3(0.0, 1.0, 0.0)));
}

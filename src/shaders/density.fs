#version 330
// One slice of the density volume: smooth union of the lobes, pushed around by noise, with a flat base.
uniform sampler3D uNoise;
uniform vec4 uLobes[128];
uniform int uCount;
uniform float uSlice;
in vec2 vUv;
out float oDensity;
const vec3 BMIN = vec3(-4.0, 0.0, -4.0), BSIZE = vec3(8.0, 4.0, 8.0);
void main() {
    vec3 p = BMIN + vec3(vUv, uSlice) * BSIZE;
    vec3 warp = texture(uNoise, p * 0.21).gba - 0.5;
    vec3 q = p + warp * 0.45;
    float d = 10.0;
    for (int i = 0; i < uCount; i++) {
        vec3 c = uLobes[i * 2].xyz, r = uLobes[i * 2 + 1].xyz;
        float e = (length((q - c) / r) - 1.0) * min(r.x, min(r.y, r.z));
        float h = clamp(0.5 + 0.5 * (e - d) / 0.22, 0.0, 1.0);
        d = mix(e, d, h) - 0.22 * h * (1.0 - h);
    }
    vec4 n = texture(uNoise, q * 0.38);
    float cover = clamp(0.5 - d * 1.9, 0.0, 1.0);
    float body = clamp((cover - (1.0 - n.r) * 0.55) / 0.45, 0.0, 1.0);
    float base = smoothstep(0.18, 0.5, p.y + warp.y * 0.12);
    oDensity = body * base;
}

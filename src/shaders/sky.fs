#version 330
uniform sampler3D uNoise, uDensity, uLight;
uniform vec3 uEye, uRight, uUp, uForward, uSun, uSunColor, uZenith, uHorizon;
uniform float uTime, uAspect, uFrame;
in vec2 vUv;
out vec4 oColor;
const vec3 BMIN = vec3(-4.0, 0.0, -4.0), BSIZE = vec3(8.0, 4.0, 8.0);
const float SIGMA = 9.0;

float density(vec3 p) {
    vec3 uv = (p - BMIN) / BSIZE;
    float d = texture(uDensity, uv).r;
    if (d <= 0.001) return 0.0;
    // fine erosion drifts upwards and downwind; strongest at the thin edges
    vec3 w = texture(uNoise, p * 1.15 - vec3(uTime * 0.035, uTime * 0.018, 0.0)).gba;
    float erode = dot(w, vec3(0.55, 0.3, 0.15));
    float wisp = mix(1.0 - erode, erode, clamp(p.y * 0.5, 0.0, 1.0));
    float cut = (1.0 - wisp) * 0.55 * (1.0 - d);
    return clamp((d - cut) / max(1.0 - cut, 0.001), 0.0, 1.0);
}

float hg(float c, float g) { return (1.0 - g * g) / (12.566 * pow(1.0 + g * g - 2.0 * g * c, 1.5)); }

vec3 sky(vec3 dir) {
    float up = clamp(dir.y, 0.0, 1.0);
    vec3 col = mix(uHorizon, uZenith, pow(up, 0.55));
    col = mix(col, uHorizon * 0.35, smoothstep(0.0, -0.25, dir.y));
    float s = max(dot(dir, uSun), 0.0);
    return col + uSunColor * (0.05 * pow(s, 8.0) + 0.25 * pow(s, 300.0) + 4.0 * smoothstep(0.99985, 0.99993, s));
}

vec3 aces(vec3 x) { return clamp(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14), 0.0, 1.0); }

void main() {
    vec2 ndc = vUv * 2.0 - 1.0;
    vec3 dir = normalize(uForward + uRight * ndc.x * uAspect * 0.46 + uUp * ndc.y * 0.46);
    vec3 inv = 1.0 / dir;
    vec3 a = (BMIN - uEye) * inv, b = (BMIN + BSIZE - uEye) * inv;
    vec3 lo = min(a, b), hi = max(a, b);
    float t0 = max(max(lo.x, max(lo.y, lo.z)), 0.0), t1 = min(hi.x, min(hi.y, hi.z));
    vec3 behind = sky(dir), light = vec3(0.0);
    float trans = 1.0;
    if (t1 > t0) {
        float dt = 0.045;
        float jitter = fract(52.9829189 * fract(dot(gl_FragCoord.xy + uFrame * 5.588238, vec2(0.06711056, 0.00583715))));
        float t = t0 + dt * jitter, mu = dot(dir, uSun);
        for (int i = 0; i < 280 && t < t1 && trans > 0.008; i++, t += dt) {
            vec3 p = uEye + dir * t;
            float d = density(p);
            if (d <= 0.0) continue;
            vec2 od = texture(uLight, (p - BMIN) / BSIZE).rg;
            // multiple scattering as a few octaves: each dimmer, less attenuated and less directional
            float sun = 0.0, amp = 1.0, ext = 1.0, ecc = 1.0;
            for (int o = 0; o < 3; o++) {
                sun += amp * exp(-od.x * SIGMA * ext) * mix(hg(mu, -0.2 * ecc), hg(mu, 0.75 * ecc), 0.55);
                amp *= 0.55; ext *= 0.3; ecc *= 0.5;
            }
            float powder = 1.0 - 0.6 * exp(-d * 7.0) * clamp(0.5 - 0.5 * mu, 0.0, 1.0);
            vec3 ambient = mix(uHorizon * 0.5, uZenith, clamp(p.y * 0.4, 0.0, 1.0)) * (0.25 + 0.75 * exp(-od.y * 2.2));
            vec3 s = uSunColor * sun * powder * 7.0 + ambient * 0.75;
            float step_trans = exp(-d * SIGMA * dt);
            light += trans * (1.0 - step_trans) * s;
            trans *= step_trans;
        }
    }
    trans = clamp((trans - 0.008) / 0.992, 0.0, 1.0);
    vec3 col = behind * trans + light;
    col = aces(col * 0.95);
    oColor = vec4(pow(col, vec3(1.0 / 2.2)) + (fract(sin(dot(gl_FragCoord.xy, vec2(12.9898, 78.233))) * 43758.5453) - 0.5) / 255.0, 1.0);
}

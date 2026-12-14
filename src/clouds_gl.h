// GL side: 3D textures, slice-by-slice bakes and the sky pass. No maths lives here.
#ifndef CLOUDS_GL_H
#define CLOUDS_GL_H
#define GL_GLEXT_PROTOTYPES
#include <GL/gl.h>
#include <GL/glext.h>
#include <stdio.h>
#include <stdlib.h>
#define CW 192
#define CH 96
#define CD 192
static struct { GLuint density_p, light_p, sky_p, noise, density, light, fbo, vao; } cc;
static GLuint cc_program(const char* vs, const char* fs) {
    const char* src[2] = { vs, fs };
    const GLenum kind[2] = { GL_VERTEX_SHADER, GL_FRAGMENT_SHADER };
    GLuint p = glCreateProgram();
    for (int i = 0; i < 2; i++) {
        GLuint s = glCreateShader(kind[i]); GLint ok = 0; char log[4096];
        glShaderSource(s, 1, &src[i], NULL); glCompileShader(s);
        glGetShaderiv(s, GL_COMPILE_STATUS, &ok);
        if (!ok) { glGetShaderInfoLog(s, sizeof log, NULL, log); fprintf(stderr, "shader: %s\n", log); exit(1); }
        glAttachShader(p, s); glDeleteShader(s);
    }
    GLint ok = 0; glLinkProgram(p); glGetProgramiv(p, GL_LINK_STATUS, &ok);
    if (!ok) { char log[4096]; glGetProgramInfoLog(p, sizeof log, NULL, log); fprintf(stderr, "link: %s\n", log); exit(1); }
    return p;
}
static GLuint cc_tex3d(GLint format, int w, int h, int d, GLenum ext, GLenum type, const void* data, GLint wrap) {
    GLuint t; glGenTextures(1, &t); glBindTexture(GL_TEXTURE_3D, t);
    glTexParameteri(GL_TEXTURE_3D, GL_TEXTURE_MIN_FILTER, GL_LINEAR);
    glTexParameteri(GL_TEXTURE_3D, GL_TEXTURE_MAG_FILTER, GL_LINEAR);
    glTexParameteri(GL_TEXTURE_3D, GL_TEXTURE_WRAP_S, wrap);
    glTexParameteri(GL_TEXTURE_3D, GL_TEXTURE_WRAP_T, wrap);
    glTexParameteri(GL_TEXTURE_3D, GL_TEXTURE_WRAP_R, wrap);
    glTexImage3D(GL_TEXTURE_3D, 0, format, w, h, d, 0, ext, type, data);
    return t;
}
static inline void cc_init(const char* quad, const char* density, const char* light, const char* sky, void* noise, int size) {
    cc.density_p = cc_program(quad, density); cc.light_p = cc_program(quad, light); cc.sky_p = cc_program(quad, sky);
    cc.noise = cc_tex3d(GL_RGBA8, size, size, size, GL_RGBA, GL_UNSIGNED_BYTE, noise, GL_REPEAT);
    cc.density = cc_tex3d(GL_R8, CW, CH, CD, GL_RED, GL_UNSIGNED_BYTE, NULL, GL_CLAMP_TO_EDGE);
    cc.light = cc_tex3d(GL_RG16F, CW / 2, CH / 2, CD / 2, GL_RG, GL_FLOAT, NULL, GL_CLAMP_TO_EDGE);
    glGenFramebuffers(1, &cc.fbo); glGenVertexArrays(1, &cc.vao);
}
#define LOC(p, n) glGetUniformLocation(p, n)
static void cc_bind(int unit, GLuint t) { glActiveTexture(GL_TEXTURE0 + unit); glBindTexture(GL_TEXTURE_3D, t); }
static void cc_slices(GLuint target, GLuint program, int w, int h, int d) {
    glBindFramebuffer(GL_FRAMEBUFFER, cc.fbo); glViewport(0, 0, w, h); glDisable(GL_BLEND); glDisable(GL_DEPTH_TEST);
    glBindVertexArray(cc.vao);
    for (int z = 0; z < d; z++) {
        glFramebufferTextureLayer(GL_FRAMEBUFFER, GL_COLOR_ATTACHMENT0, target, 0, z);
        glUniform1f(LOC(program, "uSlice"), (z + 0.5f) / d);
        glDrawArrays(GL_TRIANGLES, 0, 3);
        if (z % 16 == 15) glFinish();
    }
}
static void cc_done(void) {
    glBindFramebuffer(GL_FRAMEBUFFER, 0); glBindVertexArray(0); glUseProgram(0);
    for (int u = 2; u >= 0; u--) cc_bind(u, 0);
}
static inline void cc_bake_density(void* lobes, int count) {
    GLuint p = cc.density_p; glUseProgram(p);
    cc_bind(0, cc.noise); glUniform1i(LOC(p, "uNoise"), 0);
    glUniform4fv(LOC(p, "uLobes"), count * 2, lobes); glUniform1i(LOC(p, "uCount"), count);
    cc_slices(cc.density, p, CW, CH, CD); cc_done();
}
static inline void cc_bake_light(double x, double y, double z) {
    GLuint p = cc.light_p; glUseProgram(p);
    cc_bind(0, cc.density); glUniform1i(LOC(p, "uDensity"), 0);
    glUniform3f(LOC(p, "uSun"), x, y, z);
    cc_slices(cc.light, p, CW / 2, CH / 2, CD / 2); cc_done();
}
static inline void cc_vec(const char* name, double x, double y, double z) { glUseProgram(cc.sky_p); glUniform3f(LOC(cc.sky_p, name), x, y, z); }
static inline void cc_draw(int width, int height, double time, int frame) {
    GLuint p = cc.sky_p; glUseProgram(p);
    glBindFramebuffer(GL_FRAMEBUFFER, 0); glViewport(0, 0, width, height); glDisable(GL_DEPTH_TEST); glDisable(GL_BLEND);
    cc_bind(0, cc.noise); cc_bind(1, cc.density); cc_bind(2, cc.light);
    glUniform1i(LOC(p, "uNoise"), 0); glUniform1i(LOC(p, "uDensity"), 1); glUniform1i(LOC(p, "uLight"), 2);
    glUniform1f(LOC(p, "uTime"), time); glUniform1f(LOC(p, "uAspect"), (double)width / height); glUniform1f(LOC(p, "uFrame"), frame);
    glBindVertexArray(cc.vao); glDrawArrays(GL_TRIANGLES, 0, 3); glFinish(); cc_done(); glEnable(GL_BLEND);
}
static inline int cc_error(void) { return glGetError(); }
static inline const char* cc_renderer(void) { return (const char*)glGetString(GL_RENDERER); }
#endif

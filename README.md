<p align="center"><img src="docs/icon.svg" width="112" alt="machin-clouds icon: a cloud and a low sun"></p>

# machin-clouds

**[Website](https://javimosch.github.io/machin-clouds/)** · [awesome-machin](https://github.com/javimosch/awesome-machin)

![cumulus rendered by machin-clouds](docs/img/hero.jpg)

Real-time volumetric clouds as a native Linux binary, written in [machin](https://github.com/javimosch/machin) (MFL).

**Inspired by [Cloud Lab](https://github.com/lovisdotio/cloud-lab) by lovisdotio**
([try it](https://cloud-lab-lovis.vercel.app/)), which does far more. This is **not a port**: Cloud Lab publishes
no licence, so none of its code is used. The renderer here was written from scratch with common volumetric
cloud techniques.

**Status: spike.** Three cloud types (cumulus, tower, stratocumulus), four lights (noon, gold, dusk, moon),
seeded shapes, drifting edge erosion, orbit camera. Tested only on Linux x86-64 with Intel graphics.

## Run
Needs `machin`, a C compiler, OpenGL 3.3 and the OpenGL and X11 development headers.

```sh
./build.sh                  # fetches raylib 5.0 into vendor/ on first run
./machin-clouds             # drag orbit, wheel zoom, left/right seed, T type, L light
./machin-clouds --type tower --light dusk --seed 7 --shot cloud.png
./machin-clouds --help
./test.sh                   # formations are deterministic and stay in bounds
```
Run from the repo root, or set `CLOUDS_SHADERS` to the `src/shaders` folder.

## How it works
1. `src/noise.src`: a tileable 96³ Perlin-Worley and Worley noise volume, computed on the CPU at startup.
2. `src/formation.src`: a seed and a type give a set of ellipsoids.
3. `density.fs`: the GPU merges them into a 192 × 96 × 192 density volume with noisy edges and a flat base.
4. `light.fs`: a half-size cache of optical depth towards the sun and the sky.
5. `sky.fs`: ray march with erosion, approximate multiple scattering, sky, sun and tone mapping.

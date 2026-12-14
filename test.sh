#!/bin/sh
# Formations are deterministic per seed and stay inside the baked box.
set -e
cd "$(dirname "$0")"
mkdir -p build
machin encode src/formation.src tests/formation_test.src > build/test.mfl
machin build build/test.mfl -o build/test
timeout 20 build/test

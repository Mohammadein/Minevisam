#!/bin/sh
# The engine for the browser, twice: relaxed SIMD where the browser has it (faster), plain SIMD for the others.
# Needs once: rustup target add wasm32-unknown-unknown
set -e
cd "$(dirname "$0")"
T=wasm32-unknown-unknown
root=$(cd ../.. && (pwd -W 2>/dev/null || pwd)); home=$(cd ~ && (pwd -W 2>/dev/null || pwd))
# no paths of this computer in the published file
R="--remap-path-prefix=$(echo "$root" | tr / '\\')=app --remap-path-prefix=$(echo "$home" | tr / '\\')=home"
RUSTFLAGS="-C target-feature=+simd128 $R" cargo build --release --target $T --target-dir target/plain
RUSTFLAGS="-C target-feature=+simd128,+relaxed-simd $R" cargo build --release --target $T --target-dir target/relaxed
# the translation: one file for all, as relaxed SIMD brings it nothing
cd translate
RUSTFLAGS="-C target-feature=+simd128 $R" cargo build --release --target $T --target-dir ../target/translate

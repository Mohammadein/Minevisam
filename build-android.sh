#!/bin/bash
# Builds dist/Minevisam.apk (Git Bash on Windows). Needs Rust with the aarch64-linux-android target, the Android SDK
# and NDK (ANDROID_HOME), a JDK 17+ (JAVA_HOME) and Gradle 9.
set -e
cd "$(dirname "$0")"
export PATH="$HOME/.cargo/bin:$PATH"
NDK=$(ls -d "$(cygpath -m "$ANDROID_HOME")"/ndk/* | tail -1)
export CARGO_TARGET_AARCH64_LINUX_ANDROID_LINKER="$NDK/toolchains/llvm/prebuilt/windows-x86_64/bin/aarch64-linux-android26-clang.cmd"
export CARGO_TARGET_AARCH64_LINUX_ANDROID_RUSTFLAGS="-C link-arg=-Wl,-z,max-page-size=16384"
(cd engine/core && cargo build --release --lib --target aarch64-linux-android)
M=android/app/src/main
rm -rf $M/assets $M/jniLibs
mkdir -p $M/jniLibs/arm64-v8a $M/assets dist
cp engine/core/target/aarch64-linux-android/release/libminevisam_core.so $M/jniLibs/arm64-v8a/
cp engine/models/{en-fa.tzf,fa.tzf,silero_vad.onnx,{faen,enfa}.{model,lex,spm}} legal/{privacy-android,privacy-android.en,credits,credits.en,licenses}.txt design/help.json $M/assets/
node android/icons.mjs
(cd android && gradle --console=plain testDebugUnitTest lintRelease assembleRelease)
cp android/app/build/outputs/apk/release/app-release.apk dist/Minevisam.apk
ls -l dist/Minevisam.apk

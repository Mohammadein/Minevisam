#!/bin/bash
# Builds dist/Minevisam-Setup.exe (Git Bash on Windows). Needs Rust (x86_64-pc-windows-gnu), the .NET 10 SDK and
# Inno Setup 6 on PATH.
set -e
cd "$(dirname "$0")"
export PATH="$HOME/.cargo/bin:$PATH"
OUT=${1:-windows/publish}
(cd engine/core && cargo build --release)
rm -rf "$OUT"
dotnet publish windows/Minevisam -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -o "$OUT"
# the licenses of .NET go along with it
PACK=$(ls -d ~/.nuget/packages/microsoft.netcore.app.runtime.win-x64/* | tail -1)
cp "$PACK/LICENSE.TXT" "$OUT/legal/dotnet-LICENSE.txt"
cp "$PACK/THIRD-PARTY-NOTICES.TXT" "$OUT/legal/dotnet-THIRD-PARTY-NOTICES.txt"
MSYS_NO_PATHCONV=1 ISCC.exe /Q "/DAppFiles=$(cygpath -aw "$OUT")" windows/installer/Minevisam.iss
ls -l dist/Minevisam-Setup.exe

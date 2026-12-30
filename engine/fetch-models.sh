#!/bin/bash
# Fetches the models into engine/models (about 120 MB) and checks them. An argument: another folder.
set -e
cd "$(dirname "$0")"
SUMS="$PWD/models.sha256"
mkdir -p "${1:-models}"
cd "${1:-models}"
ASR=https://raw.githubusercontent.com/dkaraush/tinyasr/$(tr -d '[:space:]' < "$(dirname "$SUMS")/tinyasr/UPSTREAM_COMMIT")/models
# the attachments of Firefox's own translation models (collection translations-models)
FX=https://firefox-settings-attachments.cdn.mozilla.net/main-workspace/translations-models
get() { [ -f "$2" ] || { echo "$2"; curl -fL --retry 4 -sS "$1" -o "$2.part"; mv "$2.part" "$2"; }; }
for f in fa.tzf en-fa.tzf silero_vad.onnx; do
  [ -f "$f" ] || { get "$ASR/$f.gz" "$f.gz"; gzip -d "$f.gz"; }
done
get "$FX/f4aff749-de66-43df-864e-0593eb932a5a.bin" faen.model
get "$FX/7b4ebd8f-771e-4324-86b4-17c6fb7d34fc.bin" faen.lex
get "$FX/b6d1420e-9622-4f1f-8997-6731d8a9fd73.spm" faen.spm
get "$FX/8e412aee-68b4-46cd-aa00-1e7357db24c1.bin" enfa.model
get "$FX/8ec72d9b-f5b6-40bd-a23d-cedb2c757e92.bin" enfa.lex
get "$FX/203a10f4-6885-49c2-89e3-e7a4f3e3e738.spm" enfa.spm
sha256sum -c "$SUMS"

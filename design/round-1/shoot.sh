#!/bin/sh
# Pictures of the pages, with a browser that opens no window.
cd "$(dirname "$0")" && node build.mjs || exit 1
B=$(ls -d "$LOCALAPPDATA"/ms-playwright/chromium_headless_shell-*/*/*headless*shell*.exe | tail -1)
for f in ${*:-1-line 2-notebook 3-bold}; do
  "$B" --headless --disable-gpu --hide-scrollbars --force-device-scale-factor=${SCALE:-1} --virtual-time-budget=20000 --window-size=1720,${H:-1950} --screenshot="$(cygpath -w "$PWD/$f.png")" "file:///$(cygpath -m "$PWD/$f.html")" 2>&1 | tail -1
done

# The opening of the website

The teaser, drawn live on a canvas for the size of the window (nothing here is a video). Wide windows: words on one side, picture on the other; narrow ones: one above the other. It waits for the visitor first: a large button in the middle plays it with sound; below are playing without sound and skip. Then 38.3 s, and the logo flies into the headline and the page is there. Try it: `python -m http.server` in the project's folder, then `/teaser/web/demo.html` (`?en`, `?rivals`, `?light`).

## Files for the site
- `intro.js` (48 KB; written by `../build_intro.py`, change `../intro.src.js` or `../web-scenes.html` or, for the doubtful word, `../teaser.html` instead). It imports `./mascot.js`, which the site already has beside it.
- `intro.m4a` (0.7 MB; `../beat.py web`, then ffmpeg to AAC), fetched only when the visitor turns the sound on.
- `logos/` only with `rivals: true`. Not in git, like the sound.
- Fits the page's security rule as it is (`script-src`, `connect-src`, `img-src` 'self', inline styles). Uses the font `Vazirmatn` (`font:` for another name).

## Use
```js
const { play } = await import('./intro.js')
const intro = play({
  lang: 'fa',            // or 'en'
  target: logoSvg,       // the visible <svg> of the headline's logo (viewBox 80 -170 870 330). It must have its final place and size; visibility: hidden is fine
  rivals: false,         // true: real logos and names. false: internet, subscription, sign up, ads, time limits, typing by hand
  leave() {},            // the logo starts to fly, the page shows through (37.3 s... or at a skip)
  done(skipped) {},      // over: make the headline's logo visible NOW, in the same frame; the canvas fades over it
})
intro.skip()             // the visitor can too: button «رد شدن» or Esc
```
- Load it before the first picture of the page, or cover the page with #0E1512 until `play` has run, so that nothing flashes.
- The page's own entrance (headline being written, rows) should not run behind it. After `done(false)` the headline is already "written": show it at once and let the talk button, the rows and the microphone come. After a skip do the same or the normal entrance.
- Show it by itself once per browser (remember it in the settings when `leave` is called), only at the first page without a `#address`, and give it a small link to see it again.
- Reduced motion: it does not play, `leave` and `done(true)` are called at once. `anyway: true` plays it when the visitor asked for it.
- It stops while the tab is hidden, makes everything else in the body `inert` until the end, and draws fewer pixels on weak devices.

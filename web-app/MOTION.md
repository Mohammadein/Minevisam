# Motion of the website (1.1.1), for the app's first page

Source: `site/app.css`, from the comment "motion: everything arrives the way it is written" to the end; the wave: `site/js/line.js` (`arrive`, `ripple`); `glide`: `site/js/common.js`. Changed after the user's first remark (2026-12-30): the talk button comes after the headline.

Idea: things arrive the way Persian is written, from right to left; dividers are drawn like a pen stroke. Mirrored for English.

Curves: out = cubic-bezier(.23, 1, .32, 1); ease = cubic-bezier(.32, .72, 0, 1); pen = cubic-bezier(.45, .1, .35, 1).

## First look, once per opening
| What | Start | Duration | Curve | How |
|---|---|---|---|---|
| Icon and name at the top | 0 | 600 | ease-out | fade |
| «تو حرف بزن،» | 50 | 500 | pen | revealed right to left, soft edge |
| «من» | 400 | 300 | pen | the same |
| Logo | 550 | 1250 | pen | the stroke is written; dots fade in at 1700, 180 |
| Talk button | 1850 | 800 | ease | only when the headline is written (the user's wish); until then its place is empty; fades in during the first 18%, and the pill opens sideways from a 76 px circle in its middle |
| Wave in the button | 2200 | 900 | cubic ease-out | drawn right to left |
| Status line | 2350 | 500 | ease-out | fade |
| Divider of a row | 350 + 2d | 900 | out | scaleX 0 to 1 from the right edge |
| Content of a row | 400 + 2d | 600 | out | fade, and 18 px leftwards into place |

d, row by row: 0, 50, 90, 130, 160, 190, 210, 230, then 240 ms. On the web row one is "speak", hidden on phones, so the first visible one there has d = 50.

## Afterwards
- Another page: divider at d, 500, out; content at d, 380, out, 18 px. On phones a deeper page comes from the left, home from the right.
- Buttons under the text, after speaking: 300, out, at 0, 40, 70, 100, 120.
- What a change pushes up or down glides: 320, ease.
- New words: 220 fade; words that stay do not appear again.
- Translation: text fades in 400; its green line grows from the top, 500, out.
- The copy icon turns into a tick that is drawn: 280, out.
- Idle, without text: one wave along the resting line every 7 s, about 1.4 s long.
- Reduced motion: nothing moves, only a 200 ms fade.

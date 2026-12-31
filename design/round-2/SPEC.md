# «یک خط»: what the apps must match

Approved by the user on 2026-12-30 as it is in the prototype. The prototype decides: `index.html` (readable source: `src.html`). Pictures of every state in both themes: `ref/` (390 × 800 dp at 2×; `python shoot.py` makes them again). CSS px = dp on Android = DIP in WPF. Text sizes are sp on Android.

The strip with the tabs, «تیره», «از اول» and «صدا نمایشی است» belongs to the demo, not to the app. So does the chat app around the button.

## Idea
One line, the logo's, does everything: mark on the button, voice while recording, path through the setup. Colour is only on that line, on switches that are on, and on small "done" words. Everything else is black, white and grey-green. No turquoise, no cards, no shadows except the floating button's.

## Colours
| | light | dark | used for |
|---|---|---|---|
| bg | #FFFFFF | #0E1512 | page, sheet |
| fg | #0E1512 | #F3F7F4 | text, main button's fill (its text is `bg`) |
| mut | #55635C | #A3B1A9 | secondary text, placeholder |
| rule | #DCE4DF | #26332C | 1 dp lines between rows |
| grn | #137A42 | #4CCB85 | «اجازه دادی», «روشن شد» |
| off | #7F8D85 | #6F7E76 | switch off, input border, empty radio |
| base | #C2CEC7 | #3A4941 | setup path not reached yet |
| pill | #0E1512 | #1A2520 | wide talk button |
| switch on, chosen radio | #158347 | #158347 | |
| scrim | rgba(4,8,6,.5) | same | behind a sheet |

The same in both themes: floating button #0E1512; voice keyboard #0E1512 with keys and talk area #1A2520, text #FFFFFF, status #D5DFD9; the line green #1FA35B, white #FFFFFF, red #E0393E. Theme follows the system.

## Type: Vazirmatn
Weights 300, 400, 500, 600, 700. The apps hold only Regular and Bold now: add Light, Medium and SemiBold from the same Vazirmatn release (SIL OFL, already covered by the licence page). The light large text is a big part of the look, so do not replace it with Regular.

| | size / line height | weight |
|---|---|---|
| setup heading | 33 / 48 | 300 |
| spoken text on home | 27 / 44.5, at least 90 high | 300; placeholder in `mut` |
| spoken text on Windows | 25 | 300 |
| spoken text in setup step 3 | 21 / 35 | 400, placeholder 400 `mut` |
| sheet title | 21 / 31 | 700 |
| setup step title | 19 / 28 | 700, a step not reached 500 `mut` |
| app name on top, main button, talk label | 17 | 700, 700, 600 |
| settings row | 16 | 500, its value 15 / 400 `mut` |
| body in setup, links | 15 / 26 | 400 `mut`, link 600 `fg` with 1 dp underline 7 below |
| body in sheets | 15.5 / 26 | 400 `mut` |
| privacy line, field labels, message in the button | 14 | 400 |

## Sizes
- Page side margin 24. Top bar: 20 above, icon 34, gap 10. Content starts at the right.
- Main button: height 56, radius 28, full width. Quiet button under it: 50 high, no fill, 600.
- Talk button: height 76, radius 38 (64 / 32 in setup and on Windows). 16 under the spoken text.
- Settings start 20 under it. Rows at least 58 high (52 on Windows), 1 dp `rule` on top of each, no icons in front, chevron 20 at the left end.
- Switch 48 × 28, knob 22, inset 3. On = knob at the left (RTL).
- Sheet: from the bottom, top radius 28, padding 26 24 22. Choice rows 60 high, radio 24.
- Words page: two inputs side by side (52 high, radius 14, 1 dp `off`), then «اضافه کن», then rows of 56 with a 48 delete target. Deleting is at once, with «حذف شد / برگردان» for 5 s.
- Voice keyboard: padding 12 10, gap 8; talk area 128 high, radius 28; keys 52 high, radius 14, gap 6, space 2.4 × wide. Keys from right to left: keyboard icon (back to own keyboard), ، , فاصله, . , ؟ , backspace, enter. Icons are drawn paths (`BACK`, `ENTER` and the keyboard in `src.html`, 24 box, 2 stroke, round), not font glyphs. Backspace repeats: first after 420 ms, then every 60 ms.
- Icons everywhere: 24 viewport, stroke 2, round caps and joins.

## The line
Points: N = 120, `u = i / 119`. `u = 0` is the right, green end. `u = 1` is the left, red end. Draw 119 short round-capped segments, each in its own colour.

**Colour at u:** `a = u < .5 ? clamp((u - .12) / .20) : 1 - clamp((u - .66) / .22)`, then mix(green or red, white, a): green for u < .5, red after.

**Mark («می»):** sample this path evenly by length (Android `PathMeasure`, WPF `GetPointAtFractionLength`):

`M356 4C326.2 4 302 -20.2 302 -50C302 -79.8 326.2 -104 356 -104C385.8 -104 410 -79.8 410 -50C410 -20.2 385.8 4 356 4C324.7 4 293.3 4 262 4C224.3 4 188 23.8 188 58C188 78 202.5 94.8 222 100C244 105.9 258 127 258 150C258 195 212.6 224 164 224C106.8 224 63.1 174.8 58 116`

On the button: `x = cx + (px - 235) / 510 * 30`, `y = cy + (py - 110) / 510 * 30`. Two red dots, radius 1.75, at path points (208, 312) and (134, 312).

**Wave:** with t in seconds,

    env  = sin(PI * u) ^ 0.8
    amp  = level(t - 0.45 * u)          // 0..1, the voice enters at the right and runs to the left, as writing does
    x    = mix(x1, x0, u)               // x1 right end, x0 left end
    y    = cy - env * amp * H * sin(2 * PI * waves * u - 7.5 * t)

Keep about half a second of levels with their times (smooth them a little: about 50 ms up, 120 ms down) and read them delayed. In silence the line is flat: that is wanted. If normal speech stays under about 0.5, scale the level up until ordinary talking fills the height; shouting must not be needed.

| | H | waves | stroke | x0..x1 |
|---|---|---|---|---|
| floating button | 14 | 4 | 2.9 mark, 3 wave | 17 from the inner end .. 44 from the outer end |
| talk button, recording | 0.34 × height | 7 | 3.5 | 26 .. width - 62 |
| talk button, idle | same | 3.5 | 3.5 | 78 wide, 16 right of the label, both centred together |
| keyboard, recording | 36, centre 15 above the middle | 8 | 4 | 26 .. width - 26 |
| keyboard, idle | same | 4 | 4 | 30% .. 70% of the width |

Idle talk button and keyboard: amp is constant (0.55 and 0.42) and `- 7.5 * t` becomes `- 1.2`, so nothing moves.

**Finishing** (after stop, until the last text comes): the level is 0, and one small bump runs along the flat line: `amp += 0.3 * exp(-90 * (u - b)^2)`, `b = (1.9 * (t - tStop)) mod 1.3 - 0.15`.

**From mark to wave:** every point goes straight from its place in the mark to its place in the wave: `mix(mark[i], wave[i], m)`. The dots fade as `1 - 2.5 m`, the stop square appears as `2 m - 1` and grows from 60% to 100%. See `ref/opening-1..6.png`.

## Motion
Springs (mass 1, start from the present speed, so a tap in the middle turns it around):

| | stiffness | damping |
|---|---|---|
| m of the floating button | 260 | 27 |
| its width | 320 | 31 |
| its text | 300 | 34 |
| its place after a drag | 300 | 30 |
| m of the talk button and keyboard | 220 | 28 |
| setup path | 70 | 17 |

- Pressing a wide button: scale .98 in 140 ms, ease-out.
- Sheet: 320 ms, cubic-bezier(.32, .72, 0, 1); scrim 220 ms.
- Setup step opening: height 380 ms with the same curve, opacity 250 ms. Switch knob 240 ms, its colour 200 ms. New page: 220 ms fade.
- Draw frames only while something moves. Idle must cost nothing.
- When the system's animations are off (Android animator scale 0, Windows "animation effects" off): jump to the end states, and keep only the wave's height following the voice, without `- 7.5 * t`.

## Floating button
- **Idle:** circle 44, #0E1512, the mark in it. Touch area 56. 8 from the screen's edge. Shadow 0 4 12 rgba(6,14,10,.38) and a 1 dp ring rgba(255,255,255,.22), so that it shows on dark apps.
- **Tap:** short haptic, becomes a 136 × 44 pill. It widens away from the screen's edge. The edge side never moves. The white stop square (12, radius 3) comes 23 from the edge, under the finger that started it.
- **Recording:** the whole pill is the stop button. On the left edge the stop square is at the left; the line still runs from green right to red left.
- **Finishing:** same pill, running bump, taps do nothing. Then back to the circle; the line writes «می» again.
- **Message** («چیزی نشنیدم. دوباره بزن.» and the others in `Talk`): same black pill, white 14 text, no line. One line is 196 wide in the prototype; longer texts wrap as they do now, with radius 22. Goes away after a while or with a tap.
- **Drag:** starts after 9 dp, follows the finger exactly, can be caught while it is still moving. On release it goes on by 0.12 s of its speed, then springs to the nearer side. Side and height are kept.
- **Hold** 550 ms without moving: opens the app.
- **Windows:** the same button. It stays where it is put (no snapping) and widens from its centre.

## Pages (Android)
**Setup** is shown until everything is ready, one open step at a time:
1. «میکروفون»: «فقط وقتی گوش می‌دهم که خودت دکمه را زده باشی.» / «اجازه می‌دهم»
2. «دکمهٔ شناور»: «کنار کیبورد خودت، در هر برنامه‌ای که می‌نویسی.» / «روشنش کن» opens the explanation sheet first («موافقم، ادامه» / «الان نه»), then Accessibility. Link: «به‌جایش کیبورد صوتی می‌خواهم». Once the person has come back without turning it on, also the link «گوشی اجازه نداد؟» with the three steps for restricted settings. The real buttons and hints of the present guide stay: that sheet may hold more than the prototype's.
3. «یک جمله امتحان کن»: spoken text, talk button; after the first sentence «تمام، برویم» and «یک بار دیگر».

A finished step shrinks to its title and a green word. The path is the logo's line: stroke 5, a loop of radius 12.5 at each title's middle, straight between them, down the right side. Path with the line at x = 54 of an 80 wide strip at the right edge: `M54 y0 A12.5 12.5 0 0 1 29 y0 A12.5 12.5 0 0 1 54 y0 L54 y1 …`. First all of it in `base`, over it the part already reached. Its vertical gradient runs over the whole path: green to 22%, `fg` from 42% to 72%, red at 95%. Texts keep 86 from the right edge (24 + 62). The privacy line with the lock stays at the bottom.

**Home:** spoken text, talk button, then زبان, انگلیسی با حروف انگلیسی, کلمه‌های من, دکمهٔ شناور, کیبورد صوتی, مدل مخصوص فارسی, درباره و مجوزها. With English chosen, the rows انگلیسی با حروف انگلیسی, کلمه‌های من and مدل مخصوص فارسی are hidden. «دکمهٔ شناور» shows the truth of the Accessibility service; tapping it goes where it can be changed.

The word being heard is at 55% opacity until it is settled, on the app's own pages only.

**About and licences** and the privacy text stay as they are, in the new colours and type.

## Windows settings
Same parts: spoken text, talk button 64, then زبان, انگلیسی با حروف انگلیسی, میان‌بر, دکمه همیشه دیده شود, با روشن شدن ویندوز اجرا شود. The prototype leaves out کلمه‌های من and درباره here: keep both in the app, as rows with a chevron like on Android. Window corner 12, title bar 40 in `bg` with `icon-tiny.svg` at 18.

## Accessibility
Names: «نوشتن با صدا» idle, «تمام، بنویس» recording, «کمی صبر کن» finishing. Messages are announced. Switches and radios are real ones to TalkBack and Narrator. Everything tappable is at least 48.

## Changes since (user's wishes, 2.1 to 3.5)
- All Persian texts are spoken Persian; the wording above is older than the apps' own.
- The talk button shows only the wave, in the middle.
- Floating button: a microphone, white with two green eyes, red cradle, on #0E1512. Idle: the disc at 50% by default, the microphone at 80%; full while touched, listening or telling something.
- 2.5, several files at the same time: «صدا و فایل به متن» is a list of cards (name, state, bar, last words; stop, then copy, save, translate), with tools for all above it; a tap opens one in full. A single file opens in full at once. At the same time: 2 on phones (1 when hot, slow or small), up to 6 on computers.
- 2.5, translation (Persian and English, offline): the translation stands under each paragraph of the original, beside a 3 dp green line, always with a word that it may contain mistakes.
- 2.5, the floating button can write the translation instead (off by default): a white chip FA→EN / EN→FA at the bottom of the disc, also while listening, in place of the EN badge.
- 2.6 (Android): the home page has no icon and name at the top; there stands the headline «تو حرف بزن، من می‌نویسم», the logo written as by a pen (1.25 s, then its dots), as on the website. What is said takes its place. The talk button comes when the headline is written and unfolds from its round mark, the rows come from the reading side (18 dp, 600 ms, cubic-bezier(.23,1,.32,1)), their lines are drawn. Only when the page is first opened, and not when animations are off in Android.
- 2.6, holding the floating button opens a menu around it (discs of 42 dp, 62 dp from its middle, toward the inside of the screen): copy, language, translate (then: bring the text back), share. Each can be turned off; with all off nothing opens. Tapping an item, or sliding to it and letting go, both work. The button itself never moves or changes its size for this; the new language is shown for 1.3 s inside the disc.
- 2.6, the microphone waves for 2 s after a minute without a touch, then after 2, 3, 4 and 5 minutes; can be turned off. Not while listening, in battery saver, with the screen off, or with animations off.
- 2.7, the microphone has eight acts (`design/MASCOT.md`): the first after 30 s without a touch. It also stands at the top of the home page, opposite to where reading begins.
- 2.7, a tap turns the microphone into the line of the voice and back (the spring `m`); while the menu or the list is open it is a white wheel with the same eyes (stiffness 240, damping 22). A tap on the wheel only closes the menu.
- 2.7, fifth disc: a star, for up to five phrases, in a dark list beside the button. One is written at the cursor, followed by a space; nothing is replaced or sent. With five discs in a corner they stand on a wider circle (84 to 146 dp). In the history a star makes a phrase of what was said.
- 2.7, under the talk button: «بزن روش و حرف بزن», hidden while listening. The help (`design/help.json`) is offered once after the setup and is a row on the home page; its videos are only on the website.
- 2.7, Windows has all of this, and what came to Android with 2.6. Its setup is in English, in the colours of the app, light or dark as Windows is.
- 2.8, files in Persian are always read by the Persian-only model (`fa.tzf`); the setting for it is only about live speech now.
- 2.8, «کلمه‌های مشکوک رو رنگی کن» in «صدا و فایل به متن», off by default, only when the speech language is Persian: when the text is ready the file is read once more by the other model, after all files and never while somebody dictates. Where the two differ the words are in `doubt` (#9A5700, dark #F2B65C; never red) with a dotted line. The colour means "look here": nothing is changed by itself. A tap opens «کدوم درسته؟» with what is written and the second guess, both alike, and «خودم می‌نویسم»; after a change there is «برگردان». Copies, Word, PDF, the translation and the history get the corrected text, without colours. Not on phones with little memory, and given up when the phone is hot.
- 2.9, an icon from `design/icons` beside every option, menu entry and setting; see its README. Android gets them as drawables with `node android/icons.mjs`.
- 2.9, «بزن روش و حرف بزن» stands in the talk button, beside the wave (17, semibold, white, 14 from it), and fades while listening. No line under the button any more.
- 2.9, the entrance of the floating button: the disc fades in over 320 ms; from 260 ms the microphone scales 0.35 to 1 in 460 ms, cubic-bezier(.3,1.6,.5,1), and waves 1.3 s after the start (not again within a minute). «انیمیشن‌های میکروفون» on the first settings page turns all of its movement off.
- 2.9, doubtful words after speaking with the floating button, on by default, Persian only: the recording stays in memory (up to 2 minutes), the other model reads it when the text is written, and a dark card beside the button shows up to 3 places. A tap swaps the word, another tap brings it back. Nothing waits for it; it is dropped after 6 s, or when the user goes on. On Android not with «کم‌مصرف».
- 2.9 (Windows): «شکل دکمه» makes the floating button a small line (66 x 20, larger under the mouse) with the wave of the website, whose movement has a setting; what cannot be written is copied, and a card says «متنت کپی شد»; the shortcut can be any keys the user presses.
- 2.9, the last word is written after about 0.7 s of silence, not 1.7. «الان», not «الآن».
- 3.0, «کلمه‌های من» also lists the English words the engine knows (`engine/core/src/english.tsv`, one line for each), with a search that takes both spellings. Each can be turned back to Persian; 30 are shown, then «بیشتر».
- 3.0, doubtful words: nothing opens by itself. A thin line (#F5B32E) stands under the word in the text itself, for about 9 s, or until something is typed. A tap on the word opens two choices right at it: the other word, or «✓ همین درسته». Where a program does not tell the places of its words, a small count stands at the floating button instead, and opens the card of 2.9 when tapped.
- 3.0 (Windows): the line is the shape of the floating button by default. «کپی شد» is a small line of text. The button is shown only where text is written, also in chat programs.
- 3.0 (Android): when the text field closes while somebody speaks, the button stays and listening goes on until they end it, or the silence limit does. Then all of the text is copied: «متنت کپی شد».
- 3.1, «منوی دکمهٔ شناور» is a page of its own in the settings. At its top, always in sight, stands the floating button with its menu open, in the shape and on the side the user has; it changes with every switch (springs: places 260/26, coming and going 300/30). A sixth disc (icon `again`) writes what was said last once more; the text is kept in memory only, also while no history is kept. Six discs stand on a circle of 84; around the small line of Windows five or fewer stand on 72.
- 3.2 (Windows): the menu beside the clock, also on a right click on the button, is the app's own: `Bg`, `Fg`, `Rule`, `Hover`, corners 16, rows of 36 with their icon, the value at the far side in `Mut`. Speech language, translation and the shape of the button change with a click while the menu stays open. Both apps: «دیدن انیمیشن معرفی» in the settings (icon `play`) opens `https://minevisamapp.ir/#intro`, which always shows the opening.
- 3.4, the menu of the button begins with four (copy, again, phrases, language); translate and share are off at first. Who has never changed the menu gets the four, too; who has, keeps theirs. After the setup one sheet shows the button with its menu, «ویدیوی معرفی رو ببین» (opens `#intro`), the help, and «بعداً». The help begins with the same picture and the topics `button` and `menu`; its last row opens `#help/android` or `#help/windows`, so that videos newer than the app are found. The apps never know which topics have a video: the website shows it.
- 3.5 (Windows): two shortcuts, each with its own row and sheet: «میان‌بر بزن و بگو» (Ctrl+Shift+Space, press to start and to stop) and «میان‌بر نگه دار و بگو» (Alt+Shift+Space, writes while it is held; 0.25 s after it is let go it stops, so that the last word is whole). A tap shorter than 0.35 s in which nothing was heard says «این میان‌بر رو نگه دار و حرف بزن.»

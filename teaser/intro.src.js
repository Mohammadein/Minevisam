// The opening of the website: the teaser, drawn live for the size of the window. Written by teaser/build_intro.py, do not edit here.
// How to use it: README.md beside it.
import { pose } from './mascot.js'

/** o: { lang: 'fa' | 'en', target: the <svg> of the headline's logo, rivals: real logos or not, logos: their folder, sound: address of the music, font, done(skipped), leave() }
 *  Gives { skip(), el }. */
export function play(o = {}) {
  const DIR = o.lang == 'en' ? 1 : -1, tr = (fa, en) => o.lang == 'en' ? en : fa, F = o.font || 'Vazirmatn', here = f => new URL(f, import.meta.url).href
  o = { logos: here('logos/'), sound: here('intro.m4a'), ...o }
  if (matchMedia('(prefers-reduced-motion: reduce)').matches && !o.anyway) { o.leave?.(); o.done?.(true); return { skip() {}, el: null } }
  const BPM = 120, LEAD = 4, LAND = 62.6, GONE = 64.6, DOUBT = 8 /* the beats of the doubtful word, 40 to 48; everything after it, LAND and GONE too, is written as if it had not been there */, CX = 540
  const el = document.createElement('div'), cv = document.createElement('canvas'); let c = cv.getContext('2d')
  el.setAttribute('role', 'dialog'); el.setAttribute('aria-label', tr('معرفی کوتاه می‌نویسم', 'A short introduction to Minevisam')); el.dir = tr('rtl', 'ltr')
  el.style.cssText = 'position:fixed;inset:0;z-index:1000;overflow:hidden;color-scheme:dark;touch-action:none'
  cv.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;display:block'; cv.setAttribute('aria-hidden', 'true')
  const light = o.light ?? (getComputedStyle(document.body).backgroundColor.match(/[\d.]+/g) || []).slice(0, 3).reduce((a, x) => a + +x, 0) > 380
  const BG = '#0E1512', FG = '#F3F7F4', MUT = '#A3B1A9', PILL = '#1A2520', G = [31,163,91], WH = [255,255,255], R = [224,57,62]
  // the window: everything below is drawn in units with the middle at (540, 960); a wide window has words on one side and the picture on the other
  let wide = false, k = 1, w = 0, h = 0, dpr = 1, most = 2, OY = 900, VX = 0, soft = 1
  function fit() {
    w = el.clientWidth || innerWidth; h = el.clientHeight || innerHeight; dpr = Math.min(devicePixelRatio || 1, most)
    cv.width = Math.round(w * dpr); cv.height = Math.round(h * dpr); wide = w / h > 1.05
    k = wide ? Math.min(w / 1960, h / 1110) : Math.min(w / 1080, h / 1500); OY = wide ? 985 : 880; VX = wide ? DIR * 440 : 0
  }
  /** a picture that is around y in the narrow layout stands beside the words in the wide one */
  const at = (y, f) => { c.save(); if (wide) c.translate(VX, 960 - y); f(); c.restore() }

//@BASE@

// what it eats when it does not eat rivals: the things nobody misses here
function drawn(k, s) {
  const h = s / 2, col = { net: '#22403a', card: '#3f3413', user: '#1f2f52', ad: '#4d2a19', limit: '#33274d', wispr: '#232a27' }[k]; c.fillStyle = col; c.fillRect(-h, -h, s, s)
  c.save(); c.scale(s / 100, s / 100); c.strokeStyle = c.fillStyle = '#fff'; c.lineWidth = 6; c.lineCap = c.lineJoin = 'round'; c.beginPath()
  if (k == 'net') { for (const r of [14, 28, 42]) { c.moveTo(r * cos(-2.36), 24 + r * sin(-2.36)); c.arc(0, 24, r, -2.36, -.78) } c.stroke(); c.beginPath(); c.arc(0, 23, 5, 0, 7); c.fill() }
  else if (k == 'card') { c.roundRect(-31, -21, 62, 42, 8); c.moveTo(-31, -7); c.lineTo(31, -7); c.moveTo(-19, 9); c.lineTo(-5, 9); c.stroke() }
  else if (k == 'user') { c.arc(0, -13, 13, 0, 7); c.moveTo(-26, 28); c.bezierCurveTo(-24, 4, 24, 4, 26, 28); c.stroke() }
  else if (k == 'ad') { c.moveTo(-28, -8); c.lineTo(-10, -8); c.lineTo(20, -25); c.lineTo(20, 25); c.lineTo(-10, 8); c.lineTo(-28, 8); c.closePath(); c.moveTo(-18, 10); c.lineTo(-13, 27); c.moveTo(31, -8); c.lineTo(31, 8); c.stroke() }
  else if (k == 'limit') { c.moveTo(-19, -28); c.lineTo(19, -28); c.moveTo(-19, 28); c.lineTo(19, 28); c.moveTo(-14, -28); c.bezierCurveTo(-14, -8, 14, 8, 14, 28); c.moveTo(14, -28); c.bezierCurveTo(14, -8, -14, 8, -14, 28); c.stroke() }
  else { c.lineWidth = 3; c.roundRect(-41, -25, 82, 50, 8); c.stroke(); for (let y = 0; y < 3; y++) for (let x = 0; x < (y == 2 ? 1 : 7); x++) { c.beginPath(); y == 2 ? c.roundRect(-20, 10, 40, 7, 3) : c.roundRect(-34.5 + x * 10 + y * 1, -17 + y * 13, 7.5, 7.5, 2); c.fill() } }
  c.restore()
}
//@OPENING@

//@SHAPES@
//@DOUBT@
// [beat, shape, y, stroke, the y in the middle of its picture]
const LINE = [[24, 'wave', 1010, 22, 1010], [28, 'open', 1010, 24, 985], [30, 'shut', 1010, 24, 985], [32, 'field', 930, 9, 1080], [36, 'under', 1105, 13, 1110], [40, 'flat', 1118, 12, 1060], [42, 'doubt', 1118, 15, 1060], [46, 'smile', 1118, 17, 1060], [48, 'swap', 1000, 20, 1060], [52, 'doc', 890, 20, 1095], [56, 'phone', 1010, 20, 1010], [58, 'gear', 1010, 24, 1020], [60, 'star', 960, 24, 1110], [62, 'clock', 1000, 24, 1000], [64, 'logo', 760, 37.7, 760]]
S.field = S.field.map(([x, y]) => [-DIR * x, y])
function theLine(b, t) {
  let i = LINE.findLastIndex(l => b >= l[0]); if (i < 0) return
  const pts = k => k == 'wave' ? wave(t, 190) : S[k], [a0, k, y, w1, m1] = LINE[i], [, k0, y0, w0, m0] = i ? LINE[i - 1] : [0, 'logo', OY, 37.7, 0]
  const A = pts(k0), B = pts(k), x = (b - a0) / 2, kick = exp(-(b % 1) * 5) * (b < 64 ? 1 : 0), ax = wide && i ? VX : 0, ay = wide && i ? y0 + 960 - m0 : y0, bx = wide ? VX : 0, by = wide ? y + 960 - m1 : y
  c.save(); c.translate(CX, 0); c.lineCap = 'round'; let p0
  for (let j = 0; j < N; j++) { const u = j / (N - 1), m = spring(x - u * .07, 1.15, 8.5), X = mix(A[j][0] + ax, B[j][0] + bx, m), Y = mix(A[j][1] + ay, B[j][1] + by, m)
    stroke(p0, X, Y, k == 'logo' || k0 == 'logo' && x < .15 ? logoCol[j] : tint(j, b), mix(w0, w1, cl(m)) * (1 + .16 * kick)); p0 = [X, Y] }
  flush(); c.restore()
}

// ---------- words ----------
//@WRITE@
const sub = (s, a, z, b, y = 1430, side = 1105) => write([s], y, a, z, b, { size: 54, gap: .12, col: MUT, w0: 400, head: side })
const show = (a, z, b) => cl(spring((b - a) / 1.3, 1.4, 6), 0, 1.2) * (1 - inn((b - z + .25) / .25))

//@MIC@

function scenes(b, t) {
  const HY = 480, small = (l, y, a, z, x) => write(l, y, a, z, b, { ...x, head: false })
  write([tr('تو *حرف *بزن،', 'You *talk,')], 560, 24, 28, b, { size: 140, head: 935 }); write([tr('من *می‌نویسم.', 'I *write.')], 1530, 26, 28, b, { size: 140, head: 1125 })
  write([tr('*بدون *اینترنت', '*No *internet')], HY + 40, 28, 32, b, { size: 140, head: 980 }); sub(tr('همه‌چیز روی دستگاه خودت می‌مونه', 'Everything stays on your device'), 30, 32, b)
  write(tr(['توی *هر *برنامه‌ای', 'که می‌نویسی'], ['In *any *app', 'you write in']), HY - 60, 32, 36, b, { gap: .25 }); at(1080, () => {
//@VIEW@
  })
  write(tr(['*انگلیسی', 'وسط *فارسی'], ['*English', 'inside *Persian']), HY - 40, 36, 40, b, { gap: .3 }); at(1110, () => small(['فردا یه *meeting', 'مهم دارم'], 1055, 37.5, 40, { size: 104, gap: .28, lead: 1.75, col: [MUT, '#fff'], dir: 'rtl' }))
  write([tr('*ترجمه، آفلاین', '*Translation, offline')], HY, 40, 44, b, { size: tr(130, 96), head: 1005 }); at(1060, () => { small(['امروز هوا عالیه'], 800, 41, 44, { size: 84, gap: .2, w0: 400, dir: 'rtl' }); small(['The weather is', 'great today'], 1260, 42, 44, { size: 84, gap: .2, w0: 400, dir: 'ltr', col: '#fff' }) })
  write(tr(['*ویس و *ویدیو', 'به *متن'], ['*Voice and *video', 'to *text']), HY - 80, 44, 48, b, { gap: .25 }); at(1095, () => {
//@FILES@
  })
  write(tr(['*صدای خود گوشی', 'هم *می‌شه *متن'], ['*Whatever is playing', 'becomes *text, too']), HY - 50, 48, 50, b, { gap: .14, size: tr(118, 96) }); at(1010, () => {
//@SOUND@
  })
  write([tr('یه منو *دور *دکمه', 'A menu *around it')], HY, 50, 52, b, { gap: .14, size: tr(118, 92) }); at(1020, () => {
//@MENU@
  })
  write(tr(['جمله‌های *همیشگیت', 'با *دو *ضربه'], ['Your *usual phrases,', '*two *taps']), HY - 50, 52, 54, b, { gap: .14, size: 100 }); at(1110, () => { chip(tr('سلام، چطوری؟ خوبی؟', 'Hi, how are you?'), 540, 1270, 52.6, 54, b); chip(tr('الان می‌رسم', 'Almost there'), 540, 1390, 53, 54, b, { on: true }) })
  write([tr('*سابقهٔ گفته‌هات', '*All you said')], HY, 54, 56, b, { gap: .14, head: 980 }); sub(tr('فقط پیش خودت', 'Kept only by you'), 54.7, 56, b, 1330)
}

// ---------- the end: the logo goes to its place in the page ----------
const TARGET = sample('M872 0C852.1 0 836 -16.1 836 -36C836 -55.9 852.1 -72 872 -72C891.9 -72 908 -55.9 908 -36C908 -16.1 891.9 0 872 0C850 0 828 0 806 0C770 0 806 -70 770 -70C734.1 -70 767.9 0 732 0C684 0 742 -92 694 -92C646.2 -92 701.8 0 654 0C633.3 0 612.7 0 592 0C569.9 0 552 -17.9 552 -40C552 -62.1 569.9 -80 592 -80C614.1 -80 632 -62.1 632 -40C632 11.6 611.4 64 566 64C519.9 64 479 33.9 486 -6C492.1 -40.8 486.4 -78 458 -78C417.5 -78 464.5 0 424 0C394.2 0 420.8 -58 391 -58C361.2 -58 387.8 0 358 0C320.7 0 362.3 -72 325 -72C287.7 -72 329.3 0 292 0C262.2 0 288.8 -58 259 -58C229.2 -58 253.8 0 224 0C208 0 192 0 176 0C155 0 138 -17 138 -38C138 -59 155 -76 176 -76C197 -76 214 -59 214 -38C214 -16.6 195.7 0 174 0C146 0 122 20.7 122 48C122 76.7 122 105.3 122 134', NW)
const TDOTS = [[694, -136], [452, 62], [414, 62], [789, 56], [751, 56]], endY = () => wide ? 960 : 760
function ending(b) {
  if (b < 57.2) return
  const e = b < 61.6 ? cl(spring((b - 59.5) / 1.3, 1, 5), 0, 1.12) : 1 - sm((b - 61.7) / .6); let jaw = 0
  for (const s of [60.5, 61]) if (b > s - .3 && b < s + .35) jaw = b < s ? 24 * sm((b - s + .3) / .25) : 24 * (1 - out((b - s) / .12)) - 5 * sin(min(1, (b - s) / .35) * PI)
  if (b < LAND || !goal()) { c.save(); c.translate(CX + VX, endY()); c.scale(1.3, 1.3); c.translate(-251, -252)
    creature({ jaw: jaw * PI / 180, eyes: b < 59.5 ? 0 : max(0, e), look: [b < 61.2 ? 0 : .4, .2], lid: 1 - .95 * exp(-(((b - 61.35) / .07) ** 2)), beat: b - 57.2 + 2.5 }); c.restore() }
  write([tr('*رایگان، آفلاین، *فارسی', '*Free, offline, *Persian')], 1290, 58, LAND + .2, b, { size: 84, gap: .5, head: 960 })
  write([tr('اندروید، ویندوز و مرورگر', 'Android, Windows and the browser')], 1410, 60, LAND + .2, b, { size: 48, gap: .2, w0: 400, col: MUT, head: 1070 })
}
/** where the headline's logo stands now, in the units of the canvas */
function goal() { const r = o.target?.getBoundingClientRect(); if (!r?.width) return; const s = min(r.width / 870, r.height / 330); return { s: s / k, x: (r.left + r.width / 2 - 515 * s - w / 2) / k + 540, y: (r.top + r.height / 2 + 5 * s - h / 2) / k + 960 } }
function landing(b) {
  const g = goal(); if (b < LAND || !g) return
  const x = (b - LAND) / 1.7, X0 = CX + VX - 251 * 1.3, Y0 = endY() - 252 * 1.3, ease = q => { q = cl(q); return q < .5 ? 8 * q ** 4 : 1 - 8 * (1 - q) ** 4 }; c.lineCap = 'round'
  // on a light page the white part needs an edge
  for (const under of light ? [1, 0] : [0]) { let p0; for (let i = 0; i < NW; i++) { const p = word[i], q = TARGET[i], m = ease(x * 1.15 - .15 * i / NW), X = mix(X0 + p.x * 1.3, g.x + q[0] * g.s, m), Y = mix(Y0 + p.y * 1.3, g.y + q[1] * g.s, m); stroke(p0, X, Y, under ? BG : p.col, mix(37.7, 25 * g.s, m) + under * 2.4 / k); p0 = [X, Y] } flush()
  ;[...DOTS, [304, 145, G], [256, 145, G]].forEach(([px, py, col], i) => { const m = ease(x * 1.1 - .05), q = TDOTS[i]; c.fillStyle = under ? BG : rgb(col, col, 0); c.beginPath(); c.arc(mix(X0 + px * 1.3, g.x + q[0] * g.s, m), mix(Y0 + py * 1.3, g.y + q[1] * g.s, m), mix(24.7, 15.5 * g.s, m) + under * 1.2 / k, 0, 7); c.fill() }) }
}

function draw(t) {
  const b = t * BPM / 60 - LEAD, q = b < 48 ? b : b - DOUBT, veil = q < LAND ? 1 : 1 - sm((q - LAND - .2) / 1)
  c.setTransform(1, 0, 0, 1, 0, 0); c.clearRect(0, 0, cv.width, cv.height); c.globalAlpha = veil; c.fillStyle = BG; c.fillRect(0, 0, cv.width, cv.height); c.globalAlpha = 1
  c.setTransform(k * dpr, 0, 0, k * dpr, cv.width / 2 - 540 * k * dpr, cv.height / 2 - 960 * k * dpr)
  for (const s of [24, 32, 40, 48, 56, 64]) { const x = (b - s) / 1.6; if (x > 0 && x < 1) { c.strokeStyle = `rgba(243,247,244,${.22 * (1 - x)})`; c.lineWidth = 60 * (1 - x) + 1; c.beginPath(); c.arc(CX + VX, s < 64 ? 960 : endY(), 1500 * out(x), 0, 7); c.stroke() } }
  if (b < 24) opening(b); else { if (b < 65.2) theLine(b, t); if (b < 40 || b >= 48) scenes(q, t); else { write(tr(['*کلمهٔ *مشکوک؟', 'بزن روش، *درست *می‌شه'], ['A *doubtful *word?', 'Tap it, *fixed']), 440, 40, 48, b, { gap: .3, size: tr(104, 118) }); at(1060, () => doubtful(b)) } if (b >= 48) { ending(q); landing(q) } }
}

  // ---------- the player ----------
  const button = (html, f) => { const x = document.createElement('button'); x.type = 'button'; x.innerHTML = html; x.style.cssText = `all:unset;box-sizing:border-box;display:flex;align-items:center;gap:8px;height:48px;padding:0 20px;border-radius:24px;background:${PILL};color:${FG};font:500 16px ${F},sans-serif;cursor:pointer;-webkit-tap-highlight-color:transparent`; x.onfocus = () => { if (x.matches(':focus-visible')) x.style.outline = '2px solid #4CCB85' }; x.onblur = () => { x.style.outline = '' }; x.onclick = f; return x }
  const pic = on => `<svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.500v5h3.500L12 18.500v-13L7.5 9.500zM${on ? '15.5 9a4 4 0 0 1 0 6M18 6.500a8 8 0 0 1 0 11' : '16 9.500l5 5M21 9.500l-5 5'}"/></svg><span>${on ? tr('بی‌صدا', 'Mute') : tr('با صدا', 'Sound on')}</span>`
  const bar = document.createElement('div'); bar.style.cssText = 'position:absolute;inset-inline:16px;bottom:max(16px,env(safe-area-inset-bottom));display:flex;justify-content:space-between;transition:opacity .25s'
  const wait = ms => new Promise(f => setTimeout(f, ms))
  let begun = false, ctx = null, tune = null, src = null, on = false, start = 0, now = 0, raf = 0, over = false, left = false, slow = 0, seen = 0
  // sound only after a tap, as browsers want it; it joins in at the place the picture has reached
  const hush = () => { try { src?.stop() } catch {} src = null }
  function music() { ctx ||= new AudioContext(); ctx.resume(); return tune ||= fetch(o.sound).then(r => { if (!r.ok) throw r.status; return r.arrayBuffer() }).then(a => ctx.decodeAudioData(a)) }
  async function sing() {
    hush(); if (!on || over) return
    try { const buffer = await music()
      if (!on || over || document.hidden || src) return
      src = ctx.createBufferSource(); src.buffer = buffer; vol = ctx.createGain(); src.connect(vol).connect(ctx.destination); vol.gain.setValueAtTime(0, ctx.currentTime); vol.gain.linearRampToValueAtTime(1, ctx.currentTime + .05); src.start(0, Math.max(0, (performance.now() - start) / 1000))
    } catch { tune = null; on = false; loud() }
  }
  let vol = null
  const speaker = button(pic(false), () => { on = !on; loud(); on ? sing() : hush() })
  /** While it is silent, the button for the sound is the brightest thing of the bar. */
  function loud() { speaker.innerHTML = pic(on); speaker.style.background = on ? PILL : FG; speaker.style.color = on ? FG : BG; speaker.style.fontWeight = on ? 500 : 700 }
  loud()
  const next = button(tr('رد شدن', 'Skip'), () => skip())
  bar.append(next, speaker); bar.style.opacity = 0; bar.style.pointerEvents = 'none'; bar.inert = true

  // ---------- before it starts: it waits for the visitor, who plays it silent, with sound, or not at all ----------
  const gate = document.createElement('div'), part = (css, ...all) => { const d = document.createElement('div'); d.style.cssText = css; d.append(...all); return d }
  gate.style.cssText = `position:absolute;inset:0;opacity:0;transition:opacity .3s;color:${FG};font:300 clamp(20px,5.600vw,30px)/1.6 ${F},sans-serif;text-align:center`
  const eyes = [0, 1].map(() => part('width:18px;height:18px;border-radius:50%;background:#1FA35B')), low = innerHeight < 480
  const play1 = button('<svg width="40" height="40" viewBox="0 0 24 24" fill="currentColor" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" aria-hidden="true"><path d="M8.500 5.500L18.500 12L8.500 18.500z"/></svg>', () => begin(false))
  play1.setAttribute('aria-label', tr('پخش بی‌صدا', 'Play without sound')); play1.style.cssText += ';width:104px;height:104px;padding:0;justify-content:center;border-radius:50%'
  const quiet = part(`font-size:15px;font-weight:400;color:${MUT};margin-top:8px`, tr('پخش بی‌صدا', 'Play without sound')); quiet.setAttribute('aria-hidden', 'true')
  const voice = button('', () => begin(true)), say2 = s => { voice.innerHTML = `<svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.500v5h3.500L12 18.500v-13L7.500 9.500zM15.500 9a4 4 0 0 1 0 6M18 6.500a8 8 0 0 1 0 11"/></svg><span>${s}</span>` }
  say2(tr('با صدا پخش کن', 'Play with sound')); voice.style.cssText += `;height:68px;padding:0 34px;gap:12px;border-radius:34px;background:${FG};color:${BG};font-size:20px;font-weight:700;position:relative`
  const pass = button(tr('رد شدن', 'Skip'), () => skip()); pass.style.cssText += `;background:none;color:${MUT}`
  gate.append(
    part('position:absolute;inset-inline:24px;bottom:calc(50% + 72px)', ...low ? [] : [part('display:flex;gap:14px;justify-content:center;margin-bottom:18px', ...eyes)], part('max-width:16em;margin:auto;text-wrap:balance', tr('۴۰ ثانیه وقت داری؟ بزن تا خودم رو نشونت بدم.', 'Got 40 seconds? Tap and I’ll show you what I do.'))),
    part('position:absolute;inset-inline:0;top:calc(50% - 52px);display:flex;flex-direction:column;align-items:center', play1, ...low ? [] : [quiet]),
    part(`position:absolute;inset-inline:0;bottom:max(${low ? 8 : 20}px,env(safe-area-inset-bottom));display:flex;flex-direction:${low ? 'row' : 'column'};gap:6px;align-items:center;justify-content:center`, voice, pass))
  if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
    for (const x of eyes) x.animate([{ scale: '1 1' }, { scale: '1 1', offset: .95 }, { scale: '1 .1', offset: .975 }, { scale: '1 1' }], { duration: 3400, iterations: Infinity })
    // two soft rings leave the button for the sound, like a voice
    for (const d of [0, 420]) { const ring = part(`position:absolute;inset:0;border-radius:34px;border:2px solid ${FG};opacity:0;pointer-events:none`); voice.append(ring); ring.animate([{ opacity: .7, scale: '1 1' }, { opacity: 0, scale: '1.16 1.5', offset: .5 }, { opacity: 0, scale: '1.16 1.5' }], { duration: 2400, delay: 700 + d, iterations: Infinity, easing: 'ease-out' }) }
  }
  /** Starts the show. With sound it waits a little for the music, so that both begin together. */
  async function begin(sound) {
    if (begun) return; begun = true
    if (sound) { on = true; loud(); say2(tr('یه لحظه…', 'One moment…')); await Promise.race([music().catch(() => {}), wait(5000)]) }
    if (over) return
    gate.style.opacity = 0; gate.inert = true; setTimeout(() => gate.remove(), 300); bar.style.opacity = 1; bar.style.pointerEvents = ''; bar.inert = false
    start = performance.now(); if (sound) sing(); if (!document.hidden) raf = requestAnimationFrame(tick)
  }
  el.append(cv, bar); if (!o.still) el.append(gate)
  const keys = e => { if (e.key == 'Escape') { e.preventDefault(); skip() } }, hide = () => { if (document.hidden) { cancelAnimationFrame(raf); raf = 0; hush() } else if (!over && start) { start = performance.now() - now * 1000; sing(); raf = requestAnimationFrame(tick) } }
  function leave() { if (!left) { left = true; bar.style.opacity = 0; bar.style.pointerEvents = 'none'; o.leave?.() } }
  function end(skipped) {
    if (over) return; over = true; cancelAnimationFrame(raf); leave(); removeEventListener('resize', fit); removeEventListener('keydown', keys, true); document.removeEventListener('visibilitychange', hide)
    // to the end: its last second rings out; skipped: gone at once, softly
    if (src) { if (skipped) vol.gain.setTargetAtTime(0, ctx.currentTime, .08); setTimeout(() => ctx.close(), skipped ? 500 : 2500) } else ctx?.close()
    for (const x of still) x.inert = false
    o.done?.(!!skipped); el.style.pointerEvents = 'none'
    el.animate([{ opacity: 1 }, { opacity: 0 }], { duration: skipped ? 320 : 180, easing: 'ease-out', fill: 'forwards' }).onfinish = () => el.remove()
  }
  const skip = () => end(true)
  function tick(ms) {
    let t = (ms - start) / 1000
    t = Math.max(0, t)
    // a weak device gets fewer pixels
    if (t - now > .024 && t - now < .2) slow++; if (++seen == 60) { if (slow > 30 && most > 1) { most = Math.max(1, dpr - .5); fit() } seen = slow = 0 }
    now = t; draw(t)
    const b = t * BPM / 60 - LEAD - DOUBT; if (b > LAND) leave(); if (b > GONE) return end(false)
    raf = requestAnimationFrame(tick)
  }
  // nothing behind it can be reached meanwhile
  const still = [...document.body.children].filter(x => !x.inert); for (const x of still) x.inert = true
  document.body.append(el); fit(); c.fillStyle = BG; c.fillRect(0, 0, cv.width, cv.height)
  addEventListener('resize', fit); addEventListener('keydown', keys, true); document.addEventListener('visibilitychange', hide)
  // letters and pictures first, but never more than 2.5 s of waiting
  const ready = Promise.race([wait(2500), Promise.all([...[300, 400, 500, 600, 700, 800].map(x => document.fonts.load(`${x} 50px ${F}`, 'سلام Aa')), ...Object.values(img).map(i => i.decode())]).catch(() => {})])
  if (!o.still) ready.then(() => { gate.style.opacity = 1 })
  return { el, skip, ready, at: t => { now = t; draw(t); if (t * BPM / 60 - LEAD - DOUBT > LAND) leave() } }
}

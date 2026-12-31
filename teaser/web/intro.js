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

const { sin, cos, PI, abs, min, max, exp, hypot, floor } = Math
const cl = (x, a = 0, b = 1) => min(b, max(a, x)), mix = (a, b, t) => a + (b - a) * t
const sm = x => { x = cl(x); return x * x * (3 - 2 * x) }, out = x => 1 - (1 - cl(x)) ** 4, inn = x => cl(x) ** 3
const spring = (x, f = 1.6, d = 5) => x <= 0 ? 0 : 1 - exp(-d * x) * cos(2 * PI * f * x)
const rgb = (a, b, t) => `rgb(${a.map((v, i) => mix(v, b[i], t) | 0)})`
const rnd = i => { const x = sin(i * 127.1 + 311.7) * 43758.5453; return x - floor(x) }

// ---------- the logo as one path ----------
const LOGO = ['M452 92C428.8 92 410 73.2 410 50C410 26.8 428.8 8 452 8C475.2 8 494 26.8 494 50C494 73.2 475.2 92 452 92C338.7 92 225.3 92 112 92',
  'M112 92C82.4 92 58 115.5 58 145C58 174.5 82.4 198 112 198', 'M112 198C236.7 198 361.3 198 486 198',
  'M486 198C532.8 198 568 239.7 568 288C568 344.1 554.3 404 506 404C484.4 404 491.6 312 470 312C449.6 312 456.4 404 436 404C418 404 400 404 382 404C358.8 404 340 385.2 340 362C340 338.8 358.8 320 382 320C405.2 320 424 338.8 424 362C424 417.2 399.1 472 350 472',
  'M350 472C311.1 472 282.6 436.3 284 396',
  'M284 396C285.4 357.2 289.5 312 256 312C235.6 312 242.4 404 222 404C201.6 404 208.4 334 188 334C167.6 334 174.4 404 154 404C133.6 404 140.4 320 120 320C99.6 320 106.4 404 86 404C65.6 404 72.4 334 52 334C31.6 334 38.4 404 18 404C6.7 404 -4.7 404 -16 404C-38.1 404 -56 386.1 -56 364C-56 341.9 -38.1 324 -16 324C6.1 324 24 341.9 24 364C24 386.1 6.1 404 -16 404C-42.6 404 -66 422.5 -66 448C-66 464.1 -64.8 480.2 -62 496']
const shape = d => { const p = document.createElementNS('http://www.w3.org/2000/svg', 'path'); p.setAttribute('d', d); return p }
// getPointAtLength begins at the start of the path each time, and a slow phone needs many seconds for all of them: each piece of the path is measured by itself
const pieces = d => {
  let x = 0, y = 0, X = 0, Y = 0; const all = []
  const line = (a, b) => { const n = hypot(a - x, b - y), p = x, q = y; if (n) all.push({ n, at: s => [p + (a - p) * s / n, q + (b - q) * s / n] }); x = a; y = b }
  for (const [, k, t] of d.matchAll(/([a-zA-Z])([^a-zA-Z]*)/g)) {
    const v = (t.match(/-?(?:\d+\.?\d*|\.\d+)(?:e-?\d+)?/g) || []).map(Number)
    if (k == 'M') { [x, y] = [X, Y] = v; for (let i = 2; i < v.length; i += 2) line(v[i], v[i + 1]) }
    else if (k == 'L') for (let i = 0; i < v.length; i += 2) line(v[i], v[i + 1])
    else if (k == 'H') v.forEach(a => line(a, y)); else if (k == 'V') v.forEach(b => line(x, b)); else if (k == 'Z') line(X, Y)
    else if (k == 'C' || k == 'A') for (let i = 0, m = k == 'C' ? 6 : 7; i < v.length; i += m) { const p = shape(`M${x} ${y}${k}${v.slice(i, i + m).join(' ')}`), n = p.getTotalLength(); all.push({ n, at: s => { const q = p.getPointAtLength(s); return [q.x, q.y] } }); [x, y] = v.slice(i + m - 2, i + m) }
    else throw new Error('path: ' + k)
  }
  return all
}
const sample = (d, n) => { const all = pieces(d), L = all.reduce((a, p) => a + p.n, 0); let i = 0, from = 0; return Array.from({ length: n }, (_, j) => { const s = L * j / (n - 1); while (i < all.length - 1 && s > from + all[i].n) from += all[i++].n; return all[i].at(min(s - from, all[i].n)) }) }
const word = []
LOGO.forEach((d, k) => { const L = shape(d).getTotalLength(), n = Math.round(L / 3); sample(d, n).forEach(([x, y], i) => {
  if (k && !i) return
  const col = k < 2 ? rgb(G, G, 0) : k == 2 ? rgb(G, WH, cl((x - 325) / 90)) : k == 3 ? rgb(WH, WH, 0) : k == 4 ? rgb(WH, R, cl(((x - 330) * -42 + (y - 470) * -58) / (42 * 42 + 58 * 58))) : rgb(R, R, 0)
  let jaw = k == 0 ? 1 : 0; if (k == 1) { let a = Math.atan2(112 - x, 145 - y); if (a < 0) a += 2 * PI; jaw = 1 - cl(a / PI) }
  word.push({ x, y, col, jaw, k }) }) })
const NW = word.length, HINGE = [112, 145], sMouth = word.findIndex(p => p.k == 1)
const turn = (x, y, a) => { const u = x - HINGE[0], v = y - HINGE[1]; return [HINGE[0] + u * cos(a) + v * sin(a), HINGE[1] - u * sin(a) + v * cos(a)] } // up is positive
const DOTS = [[470, 254, WH, 2.55], [250, 466, R, 3.25], [202, 466, R, 3.5]], EYES = [[304, 145, 3], [256, 145, 3.0]]

// neighbours of one colour and width are drawn in one go
let run = null
const flush = () => { if (run) c.stroke(); run = null }
const stroke = (a, x, y, col, w) => { if (!a) return; w = Math.round(w * 4) / 4; if (run?.[0] != col || run[1] != w) { flush(); run = [col, w]; c.strokeStyle = col; c.lineWidth = w; c.lineJoin = 'round'; c.beginPath(); c.moveTo(...a) } c.lineTo(x, y) }

/** the logo creature. o: written 0..1, jaw (rad), eyes 0..1 (up), look [x,y], lid 0..1, bulges [[pos 0..1, size]], beat for the dots */
function creature(o) {
  const bul = o.bulges || [], n = floor(NW * cl(o.written ?? 1)); c.lineCap = 'round'
  let pr = null
  for (let i = 0; i < n; i++) {
    const p = word[i], [x, y] = p.jaw ? turn(p.x, p.y, o.jaw * p.jaw) : [p.x, p.y]; let w = 29
    for (const [b, s] of bul) { const at = mix(sMouth + 20, NW, b); w += s * exp(-(((i - at) / 13) ** 2)) }
    stroke(pr, x, y, p.col, w); pr = [x, y]
  }
  flush()
  if (o.pen && pr) { c.fillStyle = '#fff'; c.beginPath(); c.arc(...pr, 21 * o.pen, 0, 7); c.fill() }
  const dot = (x, y, r, col) => { if (r > 0) { c.fillStyle = col; c.beginPath(); c.arc(x, y, r, 0, 7); c.fill() } }
  for (const [x, y, col, at] of DOTS) dot(x, y, 19 * spring((o.beat - at) / 1.2, 1.6, 5), rgb(col, col, 0))
  EYES.forEach(([x, y, at], i) => {
    const e = o.eyes, s = spring((o.beat - at - i * .25) / 1.2); if (s <= 0) return
    const [ux, uy] = turn(i ? 192 : 260, 46, o.jaw), hop = sin(PI * cl(e)) * 34, l = o.look || [0, 0], up = cl(e)
    const px = mix(x, ux, e) + l[0] * 9 * up, py = mix(y, uy, e) - hop + l[1] * 6 * up + (o.jig || 0) * (i ? 1 : -1), r = mix(19, 28 * mix(1, o.pupil ?? 1, .35), up) * s
    const st = 1 + .22 * sin(PI * cl(e)); const lid = mix(1, max(.35, o.lid ?? 1), up); c.save(); c.translate(px, py + r * (1 - lid) * .85); c.scale(1 / st, st * lid); dot(0, 0, r, rgb(G, G, 0)); c.restore()
  })
}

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
// ---------- rivals ----------
const RIVALS = o.rivals ? [['superwhisper', 'Superwhisper', 10, 2, '#8a8f8c'], ['willow', 'Willow', 12, 1.5, '#6a66cc'], ['aqua', 'Aqua Voice', 13, 1, '#3f9dff'], ['typeless', 'Typeless', 14, 1, '#e8e8e8'], ['voiceink', 'VoiceInk', 15, 1, '#6fd0ff']] : tr([['net', 'اینترنت'], ['card', 'اشتراک ماهانه'], ['user', 'ثبت‌نام'], ['ad', 'تبلیغ'], ['limit', 'محدودیت زمانی']], [['net', 'Internet'], ['card', 'Subscription'], ['user', 'Sign up'], ['ad', 'Ads'], ['limit', 'Time limits']]).map((x, i) => [...x, [10, 12, 13, 14, 15][i], [2, 1.5, 1, 1, 1][i], ['#8fa99b', '#c9a227', '#6d8fd6', '#d67a4a', '#a88bd8'][i]])
const BOSS = [18, 18.5, 19], img = {}
if (o.rivals) for (const k of [...RIVALS.map(r => r[0]), 'wispr']) { img[k] = new Image(); img[k].src = o.logos + k + '.jpg' }
const CH = [...RIVALS.map(r => r[2]), ...BOSS]
function rr(x, y, w, h, r) { c.beginPath(); c.roundRect(x, y, w, h, r) }
function icon(k, x, y, s, rot = 0, sx = 1, bites = 0) {
  c.save(); c.translate(x, y); c.rotate(rot); c.scale(sx, 1 / sx); const h = s / 2
  if (bites) { const p = new Path2D(); p.rect(-h * 1.3, -h * 1.3, s * 1.3, s * 1.3); c.beginPath(); const X = -h + bites * s * .34
    c.moveTo(h * 1.2, -h * 1.2); c.lineTo(X, -h * 1.2); for (let i = 0; i < 4; i++) { const y0 = -h * 1.0 + i * s * .25; c.lineTo(X, y0); c.arc(X, y0 + s * .125, s * .125, -PI / 2, PI / 2) } c.lineTo(X, h * 1.2); c.lineTo(h * 1.2, h * 1.2); c.closePath(); c.clip() }
  rr(-h, -h, s, s, s * .225); c.save(); c.clip(); img[k] ? c.drawImage(img[k], -h, -h, s, s) : drawn(k, s); c.restore()
  rr(-h, -h, s, s, s * .225); c.strokeStyle = 'rgba(255,255,255,.5)'; c.lineWidth = 2.5; c.stroke(); c.restore()
}
// jaw opening in degrees at beat b
function jawAt(b) {
  let a = 0
  for (const s of [7, 7.5]) if (b > s - .35 && b < s + .4) a = b < s ? 24 * sm((b - s + .35) / .28) : 24 * (1 - out((b - s) / .12)) - 6 * sin(min(1, (b - s) / .4) * PI)
  for (const [i, s] of CH.entries()) { const boss = i >= RIVALS.length, o = boss ? (s == 18 ? 1.8 : .32) : min(1, .8), top = boss ? 52 : 40
    if (b > s - o && b <= s) a = max(a, top * (boss && s == 18 ? sm((b - s + o) / 1.3) : sm((b - s + o) / (o * .8))))
    if (b > s && b < s + 1) { const x = b - s; a = min(a || 9e9, mix(top, -10, out(x / .14))); if (x > .14) a = -10 * exp(-(x - .14) * 5) * cos((x - .14) * 14) } }
  if (b > 19.3 && b < 21) a += 4 * abs(sin((b - 19.3) * 2 * PI)) * (1 - sm((b - 20.4) / .5))
  if (b > 21.75 && b < 22.7) a = 20 * sm((b - 21.75) / .2) * (1 - sm((b - 22.3) / .35)) + sin(b * 90) * 1.5 * sm((b - 21.9) * 9) * (1 - sm((b - 22.2) / .1))
  return a * PI / 180
}
function camera(b) { // zoom, centre in logo units
  const z = sm((b - 5) / 2) * (1 - sm((b - 22.6) / 1.2)); let s = mix(1.3, 1.46, z), x = mix(251, 262, z), y = mix(252, 178, z), sh = 0
  for (const s0 of CH) if (b >= s0) sh += exp(-(b - s0) * 7) * (s0 >= 18 ? 15 : 9)
  sh += b > 21.9 && b < 22.4 ? 4 : 0; if (b > 15.4 && b < 18) sh += 2.5 * sm((b - 15.4) / 2)
  s *= 1 + sh * .0022; return [s, x, y, sh]
}

function opening(b) {
  const [s, cx, cy, sh] = camera(b), jaw = jawAt(b), e = b < 13 ? cl(spring((b - 5) / 1.5, 1, 4.5), 0, 1.15) : 1 - sm((b - 22.7) / .75)
  c.save(); c.translate(CX + sin(b * 61) * sh, OY + cos(b * 53) * sh); c.scale(s, s)
  // the bite throws the body: a small squash about the foot
  let q = 0; for (const s0 of CH) if (b >= s0) q += exp(-(b - s0) * 6) * cos((b - s0) * 16) * .045
  c.scale(1 + q, 1 - q); c.translate(-cx, -cy)
  // rivals behind the jaws
  let look = [0, 0], front = null
  const hungry = b > 6.4 && b < 7; if (b > 6.3 && b < 8) look = [b < 6.7 ? -1 : b < 7.2 ? 1 : 0, 0]
  for (const [k, name, at, len, col] of RIVALS) { if (b < at - len - .1 || b > at) continue
    const x = (b - at + len) / len, inx = out(cl(x / .5)), go = inn(cl((x - .62) / .38)), bob = sin(b * 5 + at) * 8
    const px = mix(mix(wide ? 1060 : 790, 560, inx), 262, go), py = mix(mix(-60, 92, inx) + bob, 138, go), sz = mix(142, 96, go)
    icon(k, px, py, sz, .1 * sin(b * 4 + at) + (1 - inx) * .7 - go * .5, 1 - .12 * go + (go > 0 && go < .1 ? .1 : 0))
    if (go < .3) { c.globalAlpha = inx * (1 - go * 3.3); c.fillStyle = MUT; c.font = `500 24px ${F}`; c.textAlign = 'center'; c.direction = 'ltr'; c.fillText(name, px, py - 90); c.globalAlpha = 1 }
    const d = hypot(px - 220, py - 30); look = [(px - 220) / d, (py - 30) / d] }
  const pupil = b > 15.5 && b < 18 ? mix(1, .55, sm((b - 15.5) / .5)) * (b > 17 ? mix(1, 2.1, sm((b - 17) / .4)) : 1) : 1
  if (b > 15.1 && b < 19) { const i = BOSS.filter(s0 => b >= s0).length, inx = sm((b - 15.2) / 1.7)
    const px = mix(wide ? 1100 : 800, 478, inx) - 88 * i - (i ? 0 : 0) + 88 * (i ? 1 - out((b - BOSS[i - 1]) / .3) : 0), scared = b > 17 ? sin(b * 75) * 4 : 0
    icon('wispr', px + scared, 42 + 5 * sin(b * 3), 285, .05 * sin(b * 2.2) , 1, i)
    if (b < 18) { c.globalAlpha = inx * (1 - sm((b - 17.6) / .3)); c.fillStyle = MUT; c.font = `500 27px ${F}`; c.textAlign = 'center'; c.direction = 'ltr'; c.fillText(o.rivals ? 'Wispr Flow' : tr('تایپ با انگشت', 'Typing by hand'), px, -124); c.globalAlpha = 1 }
    look = [.95, mix(-.1, 0, inx)] }
  // what was swallowed runs along the line
  const bulges = []
  for (const [i, s0] of CH.entries()) { if (i == 5 || i == 6) continue; const big = i == 7, x = (b - s0 - .1) / (big ? 2.2 : 1.9); if (x > 0 && x < 1) bulges.push([x, (big ? 46 : 25) * min(1, x * 9) * min(1, (1 - x) * 12)]) }
  let lid = 1; for (const s0 of [6.3, 8.6, 11.1, 16.6, 20.6]) lid *= 1 - .95 * exp(-(((b - s0) / .07) ** 2))
  for (const s0 of CH) if (b >= s0 && b < s0 + .35) lid = min(lid, mix(.25, 1, sm((b - s0) / .35)))
  if (b > 21.2 && b < 22.8) { lid = min(lid, .4); look = [0, .3] } if (b > 19.4 && b < 21.2) look = [cos(b * 3) * .6, .8]
  const jig = b > 4 && b < 5 ? sin(b * 2 * PI * 4) * 9 * sin((b - 4) * PI) : 0
  creature({ written: sm((b + 3.8) / 6.8) * .45 + cl((b + 3.8) / 6.8) * .55, pen: b < 3.3 ? 1 - sm((b - 3) / .3) : 0, jaw, eyes: e, look, lid, pupil, bulges, beat: b, jig })
  // crumbs and strokes of the bite; dots out of the tail
  for (const [i, s0] of CH.entries()) { const x = b - s0, col = i < 5 ? RIVALS[i][4] : '#ffffeb'
    if (x > 0 && x < 1.3) for (let j = 0; j < 14; j++) { const a = -PI * (.55 * rnd(j + i * 20) - .15), v = 260 + 420 * rnd(j * 3 + i), tt = x * .5
      c.fillStyle = col; c.globalAlpha = 1 - sm((x - .7) / .6); const z = 5 + 9 * rnd(j * 7 + i); c.save(); c.translate(400 + cos(a) * v * tt, 140 + sin(a) * v * tt + 900 * tt * tt); c.rotate(j + x * 9); rr(-z, -z, 2 * z, 2 * z, z * .45); c.fill(); c.restore() }
    c.globalAlpha = 1
    if (x > 0 && x < .4) { c.strokeStyle = FG; c.lineWidth = 7 * (1 - x / .4); for (let j = 0; j < 5; j++) { const a = -1.05 + j * .42, r0 = 110 + 130 * out(x / .4), r1 = r0 + 55 * (1 - x / .4); c.beginPath(); c.moveTo(430 + cos(a) * r0, 130 + sin(a) * r0); c.lineTo(430 + cos(a) * r1, 130 + sin(a) * r1); c.stroke() } }
    const y = i == 5 || i == 6 ? -1 : (b - s0 - .1 - (i == 7 ? 2.2 : 1.9)); if (y > 0 && y < 1) { c.fillStyle = col; c.globalAlpha = 1 - y; c.beginPath(); c.arc(-62 + 26 * y * (i % 2 ? 1 : -1), 520 + 150 * y * y + 20 * y, 12 * (1 - y * .5), 0, 7); c.fill(); c.globalAlpha = 1 } }
  if (b > 21.9 && b < 23) for (let j = 0; j < 4; j++) { const x = cl((b - 21.9 - j * .1) / .8); if (x > 0 && x < 1) { c.strokeStyle = `rgba(243,247,244,${.8 * (1 - x)})`; c.lineWidth = 6 * (1 - x); c.beginPath(); c.arc(530 + 130 * x, 120 - 90 * x - j * 14, 14 + 40 * x + j * 5, 0, 7); c.stroke() } }
  c.restore()
  say(tr('گشنمه…', 'Hungry…'), 6.5, 8.2, b); say(tr('به‌به!', 'Oh, yum!'), 16.4, 18, b); say(tr('آخیش…', 'Ahh…'), 22, 23.2, b)
}
function say(s, a, z, b) { if (b < a || b > z) return; const p = spring((b - a) / 1.2, 1.5, 6), o = 1 - sm((b - z + .25) / .25); c.save(); c.translate(wide ? CX - 690 : CX, wide ? 960 : 1450); c.scale(.85 + .15 * p, .85 + .15 * p); c.globalAlpha = o * cl(p * 2); c.fillStyle = FG; c.font = `300 92px ${F}`; c.textAlign = 'center'; c.direction = tr('rtl', 'ltr'); c.fillText(s, 0, 0); c.restore() }

const N = 360, box = (w, h, r) => `M0 ${-h / 2}H${-w / 2 + r}A${r} ${r} 0 0 0 ${-w / 2} ${-h / 2 + r}V${h / 2 - r}A${r} ${r} 0 0 0 ${-w / 2 + r} ${h / 2}H${w / 2 - r}A${r} ${r} 0 0 0 ${w / 2} ${h / 2 - r}V${-h / 2 + r}A${r} ${r} 0 0 0 ${w / 2 - r} ${-h / 2}H0`
const lock = l => `M85 ${-30 - l}V${-105 - l}A85 85 0 0 0 -85 ${-105 - l}V-30H-105A35 35 0 0 0 -140 5V135A35 35 0 0 0 -105 170H105A35 35 0 0 0 140 135V5A35 35 0 0 0 105 -30H-85`
const ring = (n, f) => 'M' + Array.from({ length: n + 1 }, (_, i) => f(i / n * 2 * PI - PI / 2).map(v => v.toFixed(2)).join(' ')).join('L')
const wpts = Array.from({ length: N }, (_, i) => { const p = word[Math.round(i / (N - 1) * (NW - 1))]; return [(p.x - 251) * 1.3, (p.y - 252) * 1.3] })
const S = {
  logo: wpts, open: sample(lock(62), N), shut: sample(lock(0), N), field: sample(box(880, 190, 54), N),
  under: Array.from({ length: N }, (_, i) => { const u = i / (N - 1); return [mix(185, -185, u) - 148, 9 * sin(u * 2 * PI * 5)] }),
  swap: sample('M130 -125L190 -70L130 -15M190 -70'.replace(/M190.*/, '') + 'L190 -70H-140C-230 -70 -230 0 -140 0H140C230 0 230 70 140 70H-190L-130 15L-190 70L-130 125', N),
  doc: sample('M-75 105H60A22 22 0 0 0 60 60H-60A22 22 0 0 1 -60 15H60A22 22 0 0 0 60 -30H-75H60A22 22 0 0 0 60 -30H140V-105L65 -180H-105A35 35 0 0 0 -140 -145V145A35 35 0 0 0 -105 180H105A35 35 0 0 0 140 145V-30', N),
  phone: sample(box(230, 440, 44), N), gear: sample(ring(400, a => { const r = 118 + 24 * cl(sin(a * 8) * 2.4, -1, 1); return [cos(a) * r, sin(a) * r] }), N),
  star: sample(ring(400, a => { const k = ((a + PI / 2) / (2 * PI) * 5 + 1e-9) % 1, d = abs(k - .5) * 2, A = 170, B = 78, th = PI / 5, t = 1 - d, p = [A, 0], q = [B * cos(th), B * sin(th)], x = mix(p[0], q[0], t), y = mix(p[1], q[1], t), r = hypot(x, y), g = Math.atan2(y, x), sg = k < .5 ? 1 : -1, base = Math.round((a + PI / 2) / (2 * PI) * 5 + (k == .5 ? .01 : 0)) * 2 * PI / 5 - PI / 2; return [cos(base + sg * g) * r, sin(base + sg * g) * r] }), N),
  clock: sample('M60 60L0 0V-95V0M0 0'.replace(/M0 0$/, '') + 'V-150A150 150 0 1 0 1 -150', N),
}
const wave = (t, h, w = 440, waves = 4) => Array.from({ length: N }, (_, i) => { const u = i / (N - 1), lv = .45 + .55 * abs(sin(t * 5.3 - u * 3) * sin(t * 2.9 - u * 1.7 + 1)); return [mix(w, -w, u), -(sin(PI * u) ** .8) * lv * h * sin(2 * PI * waves * u - 7.5 * t)] })
const lineCol = Array.from({ length: N }, (_, i) => { const u = i / (N - 1), a = u < .5 ? cl((u - .12) / .2) : 1 - cl((u - .66) / .22); return rgb(u < .5 ? G : R, WH, a) })
const logoCol = Array.from({ length: N }, (_, i) => word[Math.round(i / (N - 1) * (NW - 1))].col)
// ---------- a doubtful word (beats 40 to 48): the line goes under it, a tap shows the other reading, the line smiles ----------
S.flat = Array.from({ length: N }, (_, i) => [mix(330, -330, i / (N - 1)), 0]); S.doubt = Array.from({ length: N }, (_, i) => [mix(165, -165, i / (N - 1)), 0])
S.smile = Array.from({ length: N }, (_, i) => { const u = i / (N - 1); return [mix(175, -175, u), 40 * sin(PI * u) - 6] })
const AMBER = [245,179,46], plain = Array.from({ length: N }, (_, i) => { const u = i / (N - 1), a = u < .5 ? cl((u - .12) / .2) : 1 - cl((u - .66) / .22), q = u < .5 ? G : R; return q.map((v, k) => mix(v, WH[k], a)) })
/** the colours of the line; under the doubtful word it is yellow, and green once the word is right */
function tint(j, b) { if (b < 42 || b > 49) return lineCol[j]; const g = sm((b - 45.9) / .4); return rgb(plain[j], AMBER.map((v, k) => mix(v, [76,203,133][k], g)), sm((b - 42) / .4) * (1 - sm((b - 48) / .6))) }
function doubtful(b) {
  if (b < 40 || b >= 48) return
  const gone = inn((b - 47.72) / .28), x = CX, fix = cl((b - 45.7) / .5), nudge = b > 42.3 && b < 43.3 ? sin((b - 42.3) * 2 * PI * 3) * 7 * (1 - (b - 42.3)) : 0
  write(['آخر هفته بریم'], 850, 40.8, 48, b, { size: 84, gap: .3, w0: 400, col: MUT, head: false, dir: 'rtl' })
  // the word, first as it was heard, then as it was said
  c.font = `800 170px ${F}`; c.textAlign = 'center'; c.direction = 'rtl'; c.textBaseline = 'alphabetic'
  const word1 = (s, o, y, z) => { if (o <= 0) return; c.save(); c.globalAlpha = o * (1 - gone); c.translate(x + nudge, 1040 + y); c.scale(z, z); c.fillStyle = FG; c.fillText(s, 0, 0); c.restore() }
  const came = out((b - 41.6) / .6), press = 1 - .07 * exp(-(((b - 43.5) / .1) ** 2))
  word1('شمار', came * (1 - sm(fix * 2)), 40 * (1 - came) - 70 * inn(fix), press); if (fix > 0) word1('شمال', sm(fix * 2 - .4), 0, .6 + .4 * spring(fix * 1.1, 1.4, 6))
  // what else it could be
  const p = show(43.65, 46.15, b); if (b > 43.65 && p > 0) { const A = 'شمال', B = tr('✓ همین درسته', '⁦✓ It is right⁩'), f1 = `700 58px ${F}`, f2 = `400 46px ${F}`; c.font = f1; const a = c.measureText(A).width + 100; c.font = f2; const w = a + c.measureText(B).width + 90, on = sm((b - 45.5) / .12)
    c.save(); c.translate(x, 1310); c.scale(p, p); rr(-w / 2, -66, w, 132, 40); c.fillStyle = PILL; c.fill(); c.save(); c.clip(); c.globalAlpha = on; c.fillStyle = '#158347'; c.fillRect(w / 2 - a, -66, a, 132); c.restore()
    c.strokeStyle = 'rgba(255,255,255,.22)'; c.lineWidth = 2; c.stroke(); c.beginPath(); c.moveTo(w / 2 - a, -30); c.lineTo(w / 2 - a, 30); c.stroke()
    c.fillStyle = '#fff'; c.font = f1; c.fillText(A, w / 2 - a / 2, 18); c.font = f2; c.fillStyle = MUT; c.fillText(B, -a / 2, 15); c.restore()
    c.font = f1; tap(b, 45.5, x + w / 2 - a / 2, 1318) }
  tap(b, 43.5, x, 1000)
}
/** a finger: a soft dot that comes, presses, and leaves a ring */
function tap(b, s, x, y) { const d = b - s; if (d < -.5 || d > .7) return; const o = d < 0 ? sm((d + .5) / .3) : 1 - sm(d / .35); c.globalAlpha = .38 * o; c.fillStyle = '#fff'; c.beginPath(); c.arc(x, y, 52 - 14 * exp(-((d / .12) ** 2)), 0, 7); c.fill()
  if (d > 0) { c.globalAlpha = .7 * (1 - d / .7); c.strokeStyle = '#fff'; c.lineWidth = 6; c.beginPath(); c.arc(x, y, 45 + 80 * out(d / .7), 0, 7); c.stroke() } c.globalAlpha = 1 }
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
/** words come one by one on eighths, written from the right to the left; *word is bold */
function write(lines, y, a, z, b, { size = 118, gap = .5, col = FG, lead = 1.38, dir = tr('rtl', 'ltr'), head = true, w0 = 300, w1 = 800 } = {}) {
  if (b < a || b > z) return; let k = 0; const side = wide && head; if (side) y = head === true ? 960 + size * .35 - (lines.length - 1) * size * lead / 2 : head; const leave = inn((b - z + .28) / .28)
  c.textAlign = dir == 'rtl' ? 'right' : 'left'; c.direction = dir; c.textBaseline = 'alphabetic'
  lines.forEach((ln, li) => { const ws = ln.split(' ').map(s => [s.replace(/^\*/, ''), s[0] == '*']), f = q => `${q ? w1 : w0} ${size}px ${F}`, sp = size * .26
    const m = ws.map(([s, q]) => { c.font = f(q); return c.measureText(s).width }), total = m.reduce((p, q) => p + q, 0) + sp * (ws.length - 1); let x = side ? CX - DIR * 880 : CX + (dir == 'rtl' ? 1 : -1) * total / 2; const Y = y + li * size * lead
    ws.forEach(([s, q], i) => { const p = out((b - a - k * gap) / .7); k++; if (p > 0) { c.save(); c.beginPath(); const x0 = dir == 'rtl' ? x - m[i] - 14 : x - 14, w = m[i] + 28
      if (dir == 'rtl') c.rect(x0 + w * (1 - p), Y - size * 1.25, w * p - w * leave, size * 2); else c.rect(x0 + w * leave, Y - size * 1.25, w * p - w * leave, size * 2)
      c.clip(); c.font = f(q); c.fillStyle = Array.isArray(col) ? (q ? col[1] : col[0]) : col; c.fillText(s, x, Y + (1 - p) * size * .25); c.restore() } x += (dir == 'rtl' ? -1 : 1) * (m[i] + sp) }) })
}
const sub = (s, a, z, b, y = 1430, side = 1105) => write([s], y, a, z, b, { size: 54, gap: .12, col: MUT, w0: 400, head: side })
const show = (a, z, b) => cl(spring((b - a) / 1.3, 1.4, 6), 0, 1.2) * (1 - inn((b - z + .25) / .25))

function mic(x, y, s, p) { // mascot.js draw(), on a canvas
  const L = -mix(9.6, 13.2, p.leftArm) + p.leftX, l = mix(-3, -10.5, p.leftArm) + p.handsY * p.leftArm, Rr = mix(9.6, 13.2, p.rightArm) + p.rightX, r = mix(-3, -10.5, p.rightArm) + p.handsY * p.rightArm
  c.save(); c.translate(x, y); c.scale(s, s); c.translate(0, 12.6 - p.rise); c.rotate(p.lean * PI / 180); c.scale(2 - p.tall, p.tall); c.translate(0, -12.6)
  c.strokeStyle = rgb(R, R, 0); c.lineWidth = 2.6; c.lineCap = c.lineJoin = 'round'
  c.stroke(new Path2D(`M${L} ${l}Q${-mix(9.6, 11.2, p.leftArm)} ${mix(-2.6, -3, p.leftArm)} -9.6 -2A9.6 9.6 0 0 0 9.6 -2Q${mix(9.6, 11.2, p.rightArm)} ${mix(-2.6, -3, p.rightArm)} ${Rr} ${r}M0 7.6V12.4M-4.6 12.6H4.6`))
  c.fillStyle = '#fff'; rr(-6.6, -14, 13.2, 18.6, 6.6); c.fill(); c.fillStyle = rgb(R, R, 0)
  for (const [u, X, Y] of [[p.leftArm, L, l], [p.rightArm, Rr, r]]) if (u > .3) { c.beginPath(); c.arc(X, Y, mix(1.3, 2.3, sm(u * 2 - .6)), 0, 7); c.fill() }
  for (const [d, o] of [[-1, p.left], [1, p.right]]) { const X = d * 2.7 + p.lookX, Y = -5.8 + p.lookY
    if (p.glad < 1) { c.globalAlpha = 1 - p.glad; c.fillStyle = rgb(G, G, 0); c.beginPath(); c.ellipse(X, Y, 1.6, 1.6 * max(.28, o), 0, 0, 7); c.fill() }
    if (p.glad > 0) { c.globalAlpha = p.glad; c.strokeStyle = rgb(G, G, 0); c.lineWidth = 1.3; c.beginPath(); c.ellipse(X, Y + .6, 1.7, 1.8, 0, PI + .35, 2 * PI - .35); c.stroke() } c.globalAlpha = 1 }
  c.restore()
}
function chip(s, x, y, a, z, b, { on = false, size = 46, dir = tr('rtl', 'ltr') } = {}) { const p = show(a, z, b); if (p <= 0 || b < a) return; c.save(); c.translate(x, y); c.scale(p, p); c.font = `600 ${size}px ${F}`; c.direction = dir; c.textAlign = 'center'; const w = c.measureText(s).width + size * 1.7, h = size * 2.05
  c.fillStyle = on ? '#158347' : PILL; rr(-w / 2, -h / 2, w, h, h / 2); c.fill(); c.fillStyle = '#fff'; c.fillText(s, 0, size * .34); c.restore() }

function scenes(b, t) {
  const HY = 480, small = (l, y, a, z, x) => write(l, y, a, z, b, { ...x, head: false })
  write([tr('تو *حرف *بزن،', 'You *talk,')], 560, 24, 28, b, { size: 140, head: 935 }); write([tr('من *می‌نویسم.', 'I *write.')], 1530, 26, 28, b, { size: 140, head: 1125 })
  write([tr('*بدون *اینترنت', '*No *internet')], HY + 40, 28, 32, b, { size: 140, head: 980 }); sub(tr('همه‌چیز روی دستگاه خودت می‌مونه', 'Everything stays on your device'), 30, 32, b)
  write(tr(['توی *هر *برنامه‌ای', 'که می‌نویسی'], ['In *any *app', 'you write in']), HY - 60, 32, 36, b, { gap: .25 }); at(1080, () => {
  if (b >= 32 && b < 36) { const o = sm((b - 32.3) * 4) * (1 - inn((b - 35.75) / .25)), ap = tr(['تلگرام', 'واتساپ', 'ایمیل', 'ورد'], ['Telegram', 'WhatsApp', 'Email', 'Word'])[min(3, floor(b - 32))]
    c.globalAlpha = o; c.font = `600 44px ${F}`; c.direction = tr('rtl', 'ltr'); c.textAlign = tr('right', 'left'); c.fillStyle = MUT; c.fillText(ap, CX - DIR * 420, 800 - 10 * exp(-(b % 1) * 9)); c.font = `400 52px ${F}`
    const ws = tr('سلام، پنج دقیقه دیگه می‌رسم', 'Hi, there in five minutes').split(' '), n = cl(floor((b - 33.5) / .35) + 1, 0, ws.length), s = ws.slice(0, n).join(' '); c.fillStyle = FG; c.fillText(s, CX - DIR * 385, 948)
    if (b % 1 < .55 || n && n < 5) { c.fillStyle = '#4CCB85'; c.fillRect(CX - DIR * (385 - c.measureText(s).width - (n ? 14 : 0)) - 2, 895, 5, 70) } c.globalAlpha = 1
    const m = sm((b - 33.25) / .3), sc = show(32.2, 36, b), press = 1 - .1 * exp(-(((b - 33.2) / .09) ** 2)); c.save(); c.translate(CX, 1250); c.scale(sc * press, sc * press); const w = mix(270, 640, m), h = mix(270, 190, m)
    c.fillStyle = PILL; rr(-w / 2, -h / 2, w, h, h / 2); c.fill()
    if (m < .6) { c.globalAlpha = 1 - m / .6; mic(0, 0, 6.1, pose('wave', cl((b - 32.2) / 1.6))); c.globalAlpha = 1 }
    if (m > .4) { const q = wave(t, 62, 250, 4); c.globalAlpha = (m - .4) / .6; c.lineWidth = 11; c.lineCap = 'round'; for (let i = 3; i < N; i += 3) { c.strokeStyle = lineCol[i]; c.beginPath(); c.moveTo(...q[i - 3]); c.lineTo(...q[i]); c.stroke() } c.globalAlpha = 1 } c.restore() }
  })
  write(tr(['*انگلیسی', 'وسط *فارسی'], ['*English', 'inside *Persian']), HY - 40, 36, 40, b, { gap: .3 }); at(1110, () => small(['فردا یه *meeting', 'مهم دارم'], 1055, 37.5, 40, { size: 104, gap: .28, lead: 1.75, col: [MUT, '#fff'], dir: 'rtl' }))
  write([tr('*ترجمه، آفلاین', '*Translation, offline')], HY, 40, 44, b, { size: tr(130, 96), head: 1005 }); at(1060, () => { small(['امروز هوا عالیه'], 800, 41, 44, { size: 84, gap: .2, w0: 400, dir: 'rtl' }); small(['The weather is', 'great today'], 1260, 42, 44, { size: 84, gap: .2, w0: 400, dir: 'ltr', col: '#fff' }) })
  write(tr(['*ویس و *ویدیو', 'به *متن'], ['*Voice and *video', 'to *text']), HY - 80, 44, 48, b, { gap: .25 }); at(1095, () => {
  if (b >= 44.4 && b < 48) tr(['ویس تلگرام', 'پادکست', 'ویدیو'], ['Voice message', 'Podcast', 'Video']).forEach((s, i) => { const a = 44.5 + i * .25, p = show(a, 48, b); if (b < a) return; const y = 1195 + i * 118, f = sm((b - a - .3) / (1.1 + i * .25)); c.save(); c.translate(CX, y); c.scale(p, p); rr(-330, -48, 660, 96, 48); c.save(); c.clip(); c.fillStyle = PILL; c.fillRect(-330, -48, 660, 96); c.fillStyle = '#158347'; c.fillRect(DIR < 0 ? 330 - 660 * f : -330, -48, 660 * f, 96); c.restore()
    c.font = `600 42px ${F}`; c.fillStyle = '#fff'; c.direction = tr('rtl', 'ltr'); c.textAlign = tr('right', 'left'); c.fillText(s, -DIR * 285, 15); c.textAlign = 'left'; c.direction = 'ltr'; c.translate(tr(0, 510), 0); if (f < 1) c.fillText(tr((floor(f * 100) + '٪').replace(/\d/g, d => '۰۱۲۳۴۵۶۷۸۹'[d]), floor(f * 100) + '%'), -285, 15); else { c.strokeStyle = '#fff'; c.lineWidth = 8; c.lineCap = c.lineJoin = 'round'; c.beginPath(); c.moveTo(-285, 2); c.lineTo(-268, 18); c.lineTo(-236, -16); c.stroke() } c.restore() })
  chip('Word', 540 - 290, 890, 46.5, 48, b, { dir: 'ltr' }); chip('PDF', 540 + 290, 890, 47, 48, b, { dir: 'ltr' })
  })
  write(tr(['*صدای خود گوشی', 'هم *می‌شه *متن'], ['*Whatever is playing', 'becomes *text, too']), HY - 50, 48, 50, b, { gap: .14, size: tr(118, 96) }); at(1010, () => {
  if (b >= 48 && b < 50) { for (let j = 0; j < 3; j++) { const x = ((b * 1 + j / 3) % 1); c.strokeStyle = `rgba(243,247,244,${.55 * (1 - x) * sm((b - 48.2) * 4) * (1 - sm((b - 49.7) / .3))})`; c.lineWidth = 9; for (const d of [0, PI]) { c.beginPath(); c.arc(CX, 1010, 175 + 190 * x, d - .55, d + .55); c.stroke() } } }
  if (b >= 48.3 && b < 50) [150, 110, 140, 70].forEach((w, i) => { const p = out((b - 48.4 - i * .3) / .3) * (1 - sm((b - 49.75) / .2)); c.strokeStyle = FG; c.lineWidth = 12; c.lineCap = 'round'; if (p > .02) { c.beginPath(); c.moveTo(CX + 75, 900 + i * 58); c.lineTo(CX + 75 - w * p, 900 + i * 58); c.stroke() } })
  })
  write([tr('یه منو *دور *دکمه', 'A menu *around it')], HY, 50, 52, b, { gap: .14, size: tr(118, 92) }); at(1020, () => {
  if (b >= 50 && b < 52) { const e = sm((b - 50.1) * 5) * (1 - sm((b - 51.8) * 6)); c.fillStyle = rgb(G, G, 0); for (const d of [-1, 1]) { c.beginPath(); c.arc(CX + d * 26, 1005, 16 * e, 0, 7); c.fill() }
    [['copy', tr('کپی', 'Copy')], ['star', tr('عبارت‌ها', 'Phrases')], ['EN', tr('زبان', 'Language')], ['A', tr('ترجمه', 'Translate')], ['share', tr('فرستادن', 'Share')]].forEach(([k, s], i) => { const a = -PI / 2 + i * 2 * PI / 5, p = show(50.25 + i * .15, 52, b); if (b < 50.25 + i * .15) return; c.save(); c.translate(CX + cos(a) * 315 * p, 1010 + sin(a) * 285 * p); c.scale(p, p); c.fillStyle = PILL; c.beginPath(); c.arc(0, 0, 78, 0, 7); c.fill(); c.strokeStyle = c.fillStyle = '#fff'; c.lineWidth = 6; c.lineJoin = c.lineCap = 'round'; c.textAlign = 'center'; c.direction = 'ltr'
      if (k == 'copy') { rr(-12, -12, 38, 38, 9); c.stroke(); c.beginPath(); c.moveTo(-26, 12); c.lineTo(-26, -18); c.quadraticCurveTo(-26, -26, -18, -26); c.lineTo(12, -26); c.stroke() } else if (k == 'star') { c.beginPath(); for (let j = 0; j < 10; j++) { const r = j % 2 ? 14 : 32, q = -PI / 2 + j * PI / 5; c.lineTo(cos(q) * r, sin(q) * r) } c.closePath(); c.stroke() } else if (k == 'share') { c.beginPath(); c.moveTo(20, -20); c.lineTo(-20, 0); c.lineTo(20, 20); c.stroke(); for (const [x, y] of [[20, -20], [-20, 0], [20, 20]]) { c.beginPath(); c.arc(x, y, 9, 0, 7); c.fill() } } else { c.font = `700 48px ${F}`; c.fillText(k == 'EN' ? 'EN' : 'آA', 0, 17) }
      c.font = `500 36px ${F}`; c.direction = 'rtl'; c.fillStyle = MUT; c.fillText(s, 0, i ? 122 : -98); c.restore() }) }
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

  // ---------- before it starts: it waits for the visitor, who plays it with sound (the large button in the middle), silent, or not at all ----------
  const gate = document.createElement('div'), part = (css, ...all) => { const d = document.createElement('div'); d.style.cssText = css; d.append(...all); return d }
  gate.style.cssText = `position:absolute;inset:0;opacity:0;transition:opacity .3s;color:${FG};font:300 clamp(20px,5.600vw,30px)/1.6 ${F},sans-serif;text-align:center`
  const eyes = [0, 1].map(() => part('width:18px;height:18px;border-radius:50%;background:#1FA35B')), low = innerHeight < 480
  const quiet = button(`<svg width="22" height="22" viewBox="0 0 24 24" fill="currentColor" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" aria-hidden="true"><path d="M8.500 5.500L18.500 12L8.500 18.500z"/></svg><span>${tr('پخش بی‌صدا', 'Play without sound')}</span>`, () => begin(false)); quiet.style.cssText += ';height:52px;padding:0 26px;border-radius:26px'
  const voice = button('', () => begin(true)), say2 = s => { voice.innerHTML = `<svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.500v5h3.500L12 18.500v-13L7.500 9.500zM15.500 9a4 4 0 0 1 0 6M18 6.500a8 8 0 0 1 0 11"/></svg><span>${s}</span>` }
  say2(tr('با صدا پخش کن', 'Play with sound')); voice.style.cssText += `;height:76px;padding:0 38px;gap:12px;border-radius:38px;background:${FG};color:${BG};font-size:22px;font-weight:700;position:relative`
  const pass = button(tr('رد شدن', 'Skip'), () => skip()); pass.style.cssText += `;background:none;color:${MUT}`
  gate.append(
    part('position:absolute;inset-inline:24px;bottom:calc(50% + 70px)', ...low ? [] : [part('display:flex;gap:14px;justify-content:center;margin-bottom:18px', ...eyes)], part('max-width:16em;margin:auto;text-wrap:balance', tr('۴۰ ثانیه وقت داری؟ بزن تا خودم رو نشونت بدم.', 'Got 40 seconds? Tap and I’ll show you what I do.'))),
    part('position:absolute;inset-inline:0;top:calc(50% - 38px);display:flex;justify-content:center', voice),
    part(`position:absolute;inset-inline:0;bottom:max(${low ? 8 : 20}px,env(safe-area-inset-bottom));display:flex;flex-direction:${low ? 'row' : 'column'};gap:6px;align-items:center;justify-content:center`, quiet, pass))
  if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
    for (const x of eyes) x.animate([{ scale: '1 1' }, { scale: '1 1', offset: .95 }, { scale: '1 .1', offset: .975 }, { scale: '1 1' }], { duration: 3400, iterations: Infinity })
    // two soft rings leave the button for the sound, like a voice
    for (const d of [0, 420]) { const ring = part(`position:absolute;inset:0;border-radius:38px;border:2px solid ${FG};opacity:0;pointer-events:none`); voice.append(ring); ring.animate([{ opacity: .7, scale: '1 1' }, { opacity: 0, scale: '1.16 1.5', offset: .5 }, { opacity: 0, scale: '1.16 1.5' }], { duration: 2400, delay: 700 + d, iterations: Infinity, easing: 'ease-out' }) }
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

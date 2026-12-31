// The one line of the design: at rest in the middle, the voice while listening, the way done while working.
import { calm } from './common.js'

const N = 120, mix = (a, b, t) => a + (b - a) * t, cl = t => Math.max(0, Math.min(1, t))
const GREEN = [31, 163, 91], WHITE = [255, 255, 255], RED = [224, 57, 62]
const TINT = Array.from({ length: N }, (_, i) => {
  const u = i / (N - 1), a = u < .5 ? cl((u - .12) / .2) : 1 - cl((u - .66) / .22), c = u < .5 ? GREEN : RED
  return `rgb(${c.map((v, k) => Math.round(mix(v, WHITE[k], a)))})`
})
const now = () => performance.now() / 1000

/** How loud the voice was in the last seconds, as in the apps: the loudest of them fills the height. */
export class Voice {
  start() { this.l = []; this.smooth = 0; this.peak = -34; this.stopped = 0 }
  stop() { this.stopped ||= now() }
  hear(x, rate) {
    if (this.stopped) return
    const part = Math.round(rate / 40), t0 = now()
    for (let i = 0; i < x.length; i += part) {
      const y = x.subarray(i, i + part)
      let s = 0
      for (const v of y) s += v * v
      const db = 10 * Math.log10(s / y.length + 1e-9), k = y.length / part
      this.peak = Math.max(db, this.peak - .05 * k, -42)
      const v = cl((db - this.peak + 26) / 26)
      this.smooth += (v - this.smooth) * (v > this.smooth ? .39 : .19) * k
      this.l.push([t0 + i / rate, this.smooth])
    }
    if (this.l.length > 90) this.l.splice(0, 30)
  }
  at(t) {
    if (this.stopped && t > this.stopped) return 0
    const l = this.l || []
    for (let i = l.length - 1; i >= 0; i--) if (l[i][0] <= t) {
      const a = l[i], b = l[i + 1]
      return b ? mix(a[1], b[1], (t - a[0]) / (b[0] - a[0] || 1)) : a[1]
    }
    return 0
  }
}

/** Draws into the talk button. mode: rest, live, busy (the last words are coming), way (0..1 of the work is done; -1: not known). */
export class Line {
  constructor(button, voice) {
    this.b = button
    this.voice = voice
    this.c = button.querySelector('canvas')
    this.seat = button.querySelector('i') // where the resting line stands, beside the words
    this.mode = 'rest'
    this.m = this.p = this.way = this.mv = this.pv = 0
    this.tick = this.tick.bind(this)
    new ResizeObserver(() => this.wake()).observe(button)
    document.fonts?.ready.then(() => this.wake())
  }
  set(mode, way = 0) {
    if (mode == 'way' && this.mode != 'way') { this.p = this.pv = 0 }
    this.mode = mode
    this.way = way
    this.b.classList.toggle('on', mode != 'rest')
    this.wake()
  }
  /** The line is drawn from right to left, as one writes, after `wait` seconds. */
  arrive(wait) { if (!calm.matches) { this.born = now() + wait; this.wake() } }
  /** One wave runs along the resting line. */
  ripple() { if (!calm.matches && this.mode == 'rest' && !(now() - this.rip < 1.4)) { this.rip = now(); this.wake() } }
  wake() { this.raf ||= requestAnimationFrame(this.tick) }
  spring(k, to, dt, f, d) {
    const v = k + 'v'
    if (calm.matches) { this[k] = to; this[v] = 0; return }
    for (let i = 0; i < 4; i++) { this[v] += (f * (to - this[k]) - d * this[v]) * dt / 4; this[k] += this[v] * dt / 4 }
    if (Math.abs(to - this[k]) < .002 && Math.abs(this[v]) < .02) { this[k] = to; this[v] = 0 }
  }
  tick(ms) {
    const dt = Math.min(.032, (ms - (this.last || 0)) / 1000), to = this.mode == 'rest' ? 0 : 1
    this.last = ms
    this.raf = 0
    this.spring('m', to, dt, 220, 28)
    this.spring('p', Math.max(0, this.way), dt, 70, 17)
    this.draw()
    if (now() < this.born + .9 || now() - this.rip < 1.4 || this.mode == 'live' || this.mode == 'busy' || this.mode == 'way' && this.way < 0 || this.m != to || this.mode == 'way' && this.p != Math.max(0, this.way)) this.wake()
  }
  draw() {
    const { b, c: cv, m, mode, voice } = this, w = b.clientWidth, h = b.clientHeight, r = Math.min(3, devicePixelRatio || 1)
    if (!w) return
    if (cv.width != Math.round(w * r) || cv.height != Math.round(h * r)) { cv.width = Math.round(w * r); cv.height = Math.round(h * r) }
    const c = cv.getContext('2d')
    c.setTransform(r, 0, 0, r, 0, 0)
    c.clearRect(0, 0, w, h)
    const g = 78, s = this.seat, right = s ? s.offsetLeft + g : (w + g) / 2 // at rest in the middle, or beside the words of the button
    const x0 = mix(right - g, 26, m), x1 = mix(right, w - 62, m), waves = mix(3.5, 7, m), H = h * .34, t = now(), pt = [], born = this.born ? cl((t - this.born) / .9) : 1, seen = Math.round(N * (1 - (1 - born) ** 3)), rip = (t - this.rip) * 1.1 - .2
    const live = mode == 'live' || mode == 'busy' || mode == 'way' && this.way < 0
    for (let i = 0; i < N; i++) {
      const u = i / (N - 1), env = Math.sin(Math.PI * u) ** .8
      let a = mode == 'way' ? mix(.55, .3, m) : .55 * (1 - m)
      if (rip < 1.4) a += .4 * (1 - m) * Math.exp(-45 * (u - rip) ** 2)
      if (mode == 'live') a += voice.at(t - .45 * u) * m
      else if (live) { const k = u - ((t - (voice.stopped || 0)) * 1.9 % 1.3 - .15); a = mix(a, .3 * Math.exp(-90 * k * k), m) }
      pt.push([mix(x1, x0, u), h / 2 - env * a * H * Math.sin(2 * Math.PI * waves * u - (live && !calm.matches ? 7.5 * t : 1.2))])
    }
    c.lineWidth = 3.5
    c.lineCap = 'round'
    const run = (from, to, paint) => { for (let i = Math.max(1, from); i < to; i++) { c.strokeStyle = paint(i); c.beginPath(); c.moveTo(...pt[i - 1]); c.lineTo(...pt[i]); c.stroke() } }
    if (mode == 'way' && this.way >= 0) {
      const done = Math.round(this.p * N)
      c.globalAlpha = m
      run(done, N, () => '#4F5F56')
      c.globalAlpha = 1
      run(1, done, i => TINT[i])
    } else run(1, seen, i => TINT[i])
    const a = mode == 'busy' ? 0 : cl(m * 2 - 1)
    if (a > 0) { const k = 18 * (.6 + .4 * a); c.globalAlpha = a; c.fillStyle = '#fff'; c.beginPath(); c.roundRect(w - 36 - k / 2, h / 2 - k / 2, k, k, k * .24); c.fill(); c.globalAlpha = 1 }
  }
}

// The little microphone beside the headline: it stands there, and now and then does something. How it behaves: ../design/MASCOT.md
import { calm } from './common.js'
import { S } from './store.js'
import { STILL, ACTS, pose, draw } from './mascot.js' // copied from ../design by build.mjs

export class Mic {
  /** free: whether it may do something by itself now. */
  constructor(el, free) {
    this.el = el
    this.free = free
    this.bag = []
    this.now = STILL
    el.innerHTML = '<svg viewBox="-22 -22 44 44"></svg>'
    this.svg = el.firstChild
    this.paint(STILL)
    el.onclick = () => this.play(this.next())
    this.tick = this.tick.bind(this)
  }
  /** Greets after so many milliseconds, then goes on by itself. */
  greet(ms) { this.wait(ms, 'wave') }
  wait(ms, name) {
    clearTimeout(this.timer)
    this.timer = setTimeout(() => {
      const r = this.el.getBoundingClientRect()
      if (!document.hidden && r.height && r.bottom > 0 && r.top < innerHeight && this.free()) this.play(name || this.next()); else this.wait(this.pause(), name)
    }, ms)
  }
  pause() { return 10000 + Math.random() * 10000 }
  /** All of them once in random order before one comes again, never the same twice in a row. */
  next() {
    if (!this.bag.length) {
      this.bag = Object.keys(ACTS)
      for (let i = this.bag.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [this.bag[i], this.bag[j]] = [this.bag[j], this.bag[i]] }
      if (this.bag.at(-1) == this.last) this.bag.unshift(this.bag.pop())
    }
    return this.bag.pop()
  }
  play(name) {
    this.wait(this.pause())
    if (!S.playful || calm.matches) return
    this.last = name
    this.act = name
    this.from = this.now
    this.since = performance.now()
    this.raf ||= requestAnimationFrame(this.tick)
  }
  tick(ms) {
    this.raf = 0
    const t = Math.max(0, ms - this.since), long = ACTS[this.act][0]
    if (t >= long || !this.el.offsetParent || !S.playful) { this.wait(this.pause()); return this.paint(STILL) }
    this.raf = requestAnimationFrame(this.tick)
    if (ms - this.drawn < 30) return
    this.drawn = ms
    const p = pose(this.act, t / long)
    // from the middle of another act it goes over softly
    const k = Math.min(1, t / 160)
    if (k < 1) for (const x in p) p[x] = this.from[x] + (p[x] - this.from[x]) * k
    this.paint(p)
  }
  paint(p) {
    this.now = p
    const h = draw(p)
    if (h != this.was) this.svg.innerHTML = this.was = h
  }
}

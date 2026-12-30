// The microphone: its shape and its eight acts, the same numbers as in the apps (android/.../Act.kt and Line.kt).
// Units: 28 high, the origin is the middle of its disc (radius 22), y goes down. See MASCOT.md.

export const COLORS = { disc: '#0E1512', body: '#FFFFFF', arms: '#E0393E', eyes: '#1FA35B' } // the smile has the colour of the eyes

const smooth = t => { t = Math.min(1, Math.max(0, t)); return t * t * (3 - 2 * t) }
const mix = (a, b, t) => a + (b - a) * t
const during = (t, a, b, ramp) => smooth((t - a) / ramp) * smooth((b - t) / ramp)
const wave = (t, a, b, times) => t <= a || t >= b ? 0 : Math.sin((t - a) / (b - a) * times * 2 * Math.PI)
const blink = (t, at) => 1 - .88 * (1 - Math.min(1, Math.abs(t - at) / .045))
const { abs, max } = Math

export const STILL = { lookX: 0, lookY: 0, left: 1, right: 1, glad: 0, smile: 1, grin: 0, mouth: 0, smirk: 0, leftArm: 0, rightArm: 0, leftX: 0, rightX: 0, handsY: 0, rise: 0, lean: 0, tall: 1 }

/** name: [milliseconds, t (0..1) => what differs from STILL] */
export const ACTS = {
  look: [2200, t => {
    const x = -1.9 * during(t, .06, .4, .07) + 1.9 * during(t, .4, .76, .07), o = blink(t, .07) * blink(t, .4) * blink(t, .85)
    return { lookX: x, lookY: -.5 * abs(x) / 1.9, left: o, right: o, smile: 1 - .35 * abs(x) / 1.9 }
  }],
  wave: [2000, t => {
    const up = during(t, 0, 1, .18), s = up * wave(t, .16, .84, 3) * smooth((t - .12) / .1), look = up * (1 - smooth((t - .45) / .12)), o = blink(t, .66)
    return { lookX: 1.5 * look, lookY: -1.3 * look, left: o, right: o, smile: 1 + .25 * up, grin: .75 * during(t, .1, .9, .12), rightArm: up, rightX: 2.6 * s, handsY: .5 * abs(s), lean: 3 * up }
  }],
  waveBoth: [2000, t => {
    const up = during(t, 0, 1, .15), s = up * wave(t, .14, .86, 4) * smooth((t - .1) / .1)
    return { glad: during(t, .1, .9, .08), smile: 1 + .4 * up, grin: during(t, .08, .92, .1), leftArm: up, rightArm: up, leftX: -2.4 * s, rightX: 2.4 * s, handsY: .5 * abs(s), rise: 1.2 * up * abs(s) }
  }],
  yawn: [2800, t => {
    const s = during(t, .08, .8, .24), o = (1 - .88 * during(t, .12, .74, .14)) * blink(t, .86)
    return { left: o, right: o, mouth: during(t, .16, .7, .16), leftArm: s, rightArm: s, leftX: 2.6 * s, rightX: -2.6 * s, handsY: -4.2 * s, tall: 1 + .1 * s, lean: 4 * s * wave(t, .3, .7, 1) }
  }],
  hop: [1500, t => {
    const hop = a => { const x = (t - a) / .26; return x >= 0 && x <= 1 ? 4 * x * (1 - x) : 0 }
    const h = max(hop(.16), hop(.52)), low = max(during(t, .02, .18, .08), during(t, .4, .54, .06), during(t, .77, .95, .08))
    return { lookY: -h, left: 1 + .2 * h, right: 1 + .2 * h, smile: 1 + .2 * h, grin: h, leftArm: .75 * h, rightArm: .75 * h, rise: 4 * h, tall: 1 + .05 * h - .13 * low }
  }],
  dance: [2600, t => {
    const s = during(t, 0, 1, .12) * wave(t, .04, .96, 3)
    return { lookX: s, glad: during(t, .08, .92, .06), smile: 1 + .3 * during(t, .08, .92, .1), grin: .7 * abs(s), leftArm: smooth(-s), rightArm: smooth(s), lean: 10 * s, rise: .9 * abs(s) }
  }],
  wink: [1500, t => {
    const on = during(t, .04, .94, .18)
    return { lookX: .7 * on, right: 1 - .88 * during(t, .36, .66, .07), left: 1 + .12 * on, smile: 1 + .15 * on, smirk: on, rightArm: .55 * on, lean: 9 * on }
  }],
  doze: [3200, t => {
    const sleepy = smooth(t / .4) * (1 - smooth((t - .66) / .03)), awake = during(t, .67, .94, .06), o = (1 - .88 * sleepy + .3 * awake) * blink(t, .9)
    return { lookX: 1.9 * during(t, .76, .88, .03), lookY: 1.6 * sleepy, left: o, right: o, smile: 1 - .75 * sleepy, mouth: .6 * during(t, .67, .84, .04), leftArm: .35 * awake, rightArm: .35 * awake, lean: -11 * sleepy, tall: 1 - .05 * sleepy, rise: 2 * during(t, .66, .76, .05) }
  }],
}

export const pose = (name, t) => ({ ...STILL, ...ACTS[name][1](t) })

/** The inside of an <svg viewBox="-22 -22 44 44">, without the disc. */
export function draw(p = STILL) {
  const n = x => +x.toFixed(2)
  const lx = -mix(9.6, 13.2, p.leftArm) + p.leftX, ly = mix(-3, -10.5, p.leftArm) + p.handsY * p.leftArm
  const rx = mix(9.6, 13.2, p.rightArm) + p.rightX, ry = mix(-3, -10.5, p.rightArm) + p.handsY * p.rightArm
  const arms = `M${n(lx)} ${n(ly)}Q${n(-mix(9.6, 11.2, p.leftArm))} ${n(mix(-2.6, -3, p.leftArm))} -9.6 -2A9.6 9.6 0 0 0 9.6 -2Q${n(mix(9.6, 11.2, p.rightArm))} ${n(mix(-2.6, -3, p.rightArm))} ${n(rx)} ${n(ry)}M0 7.6V12.4M-4.6 12.6H4.6`
  const hand = (up, x, y) => up > .3 ? `<circle cx="${n(x)}" cy="${n(y)}" r="${n(mix(1.3, 2.3, smooth(up * 2 - .6)))}" fill="${COLORS.arms}"/>` : ''
  const eye = (side, open) => {
    const x = side * 2.75 + p.lookX * .8, y = -6.4 + p.lookY, e = 2, f = .65
    return (p.glad < 1 ? `<ellipse cx="${n(x)}" cy="${n(y)}" rx="1.95" ry="${n(1.95 * max(.24, open))}" fill="${COLORS.eyes}" opacity="${n(1 - p.glad)}"/>` : '')
      + (p.glad > 0 ? `<path d="M${n(x - e)} ${n(y + .6 - f)}A2.15 2.1 0 0 1 ${n(x + e)} ${n(y + .6 - f)}" fill="none" stroke="${COLORS.eyes}" stroke-width="1.4" stroke-linecap="round" opacity="${n(p.glad)}"/>` : '')
  }
  return `<g transform="translate(0 ${n(12.6 - p.rise)}) rotate(${n(p.lean)}) scale(${n(2 - p.tall)} ${n(p.tall)}) translate(0 -12.6)">`
    + `<path d="${arms}" fill="none" stroke="${COLORS.arms}" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/>`
    + `<rect x="-6.6" y="-14" width="13.2" height="18.6" rx="6.6" fill="${COLORS.body}"/>`
    + hand(p.leftArm, lx, ly) + hand(p.rightArm, rx, ry) + eye(-1, p.left) + eye(1, p.right)
    + `<path d="${mouth(p, n)}" fill="${COLORS.eyes}" stroke="${COLORS.eyes}" stroke-width="1.3" stroke-linecap="round" stroke-linejoin="round"/></g>`
}

/** One shape for all of it: two corners with a lip above and one below. A smile has both in the same place, a grin opens them, a yawn makes them round. */
function mouth(p, n) {
  const m = p.mouth, x = p.lookX * .4, y = mix(-2, -.7, m) + p.lookY * .3
  const w = mix(2.5 * (.72 + .28 * p.smile) + .3 * p.grin, 1.35, m), k = mix(.55, 1, m), s = 1.75 * p.smile
  const up = mix(mix(s, .5, p.grin), -2.1, m), low = mix(mix(s, 3.9, p.grin), 2.1, m), l = y + .3 * p.smirk, r = y - 1.1 * p.smirk
  return `M${n(x - w)} ${n(l)}C${n(x - w * k)} ${n(l + up)} ${n(x + w * k)} ${n(r + up)} ${n(x + w)} ${n(r)}C${n(x + w * k)} ${n(r + low)} ${n(x - w * k)} ${n(l + low)} ${n(x - w)} ${n(l)}Z`
}

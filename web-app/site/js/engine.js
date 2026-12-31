// The worker that turns sound into text. Everything heavy is here, so the page stays quick.
// Sound comes in from the page, or is read from a file; it goes nowhere else: this worker only ever downloads.
import MODEL from './model.js'
import { SIMD, RELAXED, memory, have, download, open } from './parts.js'

const need = [RELAXED ? 'relaxed' : 'plain', 'vad', 'asr'].map(k => MODEL[k])
const total = need.reduce((a, f) => a + f.size, 0)
const say = (t, m, move) => postMessage({ t, ...m }, move || [])
const breath = () => new Promise(r => { const c = new MessageChannel(); c.port1.onmessage = () => { c.port1.close(); r() }; c.port2.postMessage(0) })
const peek = async () => say('peek', { have: await have(need), total, able: SIMD && typeof DecompressionStream != 'undefined' })
let quit = null
const bring = () => download(need, (quit = new AbortController()).signal, n => say('get', { have: n, total }))

// ------------------------------------------------ the engine
let ex, models = 0, loading = null
const bytes = (p, n) => new Uint8Array(ex.memory.buffer, p, n)

async function load() {
  const [code, vad, asr] = need
  const w = new Uint8Array(code.raw)
  let n = 0
  for (const r = await open(code); ;) { const { done, value } = await r.read(); if (done) break; w.set(value, n); n += value.length }
  ex = (await WebAssembly.instantiate(w, { env: { now: () => performance.now() / 1000 } })).instance.exports
  const put = async f => {
    const p = ex.mv_alloc(f.raw)
    let n = 0
    for (const r = await open(f); ;) { const { done, value } = await r.read(); if (done) break; bytes(p + n, value.length).set(value); n += value.length }
    if (n != f.raw) throw new Error('wrong size')
    return p
  }
  const pa = await put(asr), pv = await put(vad)
  models = ex.mv_load(pa, asr.raw, pv, vad.raw)
  ex.mv_free(pa, asr.raw)
  ex.mv_free(pv, vad.raw)
  if (!models) throw new Error(new TextDecoder().decode(bytes(ex.mv_error(), ex.mv_error_len())))
  const kept = !memory.size
  memory.clear()
  return kept
}

/** Downloads what is missing, then starts the engine; both only once. */
const ready = () => loading ||= bring().then(load).then(kept => say('ready', { kept }), e => { loading = null; throw e })

/** One recording inside the engine. */
class Take {
  constructor(set) {
    const s = new TextEncoder().encode([set.lang, set.style, set.words].join('\u0001')), p = ex.mv_alloc(s.length)
    bytes(p, s.length).set(s)
    this.d = ex.mv_begin(models, p, s.length)
    ex.mv_free(p, s.length)
    if (!this.d) throw new Error(new TextDecoder().decode(bytes(ex.mv_error(), ex.mv_error_len())))
    this.work = this.heard = 0
  }
  push(x, last = false) {
    const t = performance.now(), p = ex.mv_alloc(x.length * 4)
    new Float32Array(ex.memory.buffer, p, x.length).set(x)
    ex.mv_push(this.d, p, x.length, last ? 1 : 0)
    ex.mv_free(p, x.length * 4)
    this.work += performance.now() - t
    this.heard += x.length / 16
    // «الآن» is right, but people type «الان»; both are as long, so no place in the text moves
    return JSON.parse(new TextDecoder().decode(bytes(ex.mv_text(this.d), ex.mv_text_len(this.d))).replaceAll('الآن', 'الان'))
  }
  end() { ex.mv_end(this.d) }
}

/** Any sample rate to 16 kHz, without the high tones that would fold back as noise. */
class Down {
  constructor(rate) {
    let a = Math.round(rate), b = 16000
    while (b) [a, b] = [b, a % b]
    this.up = 16000 / a
    this.by = Math.round(rate) / a
    this.same = this.up == this.by
    const cut = Math.min(1, 16000 / rate) * .94, H = this.H = Math.ceil(14 / cut)
    this.taps = []
    if (!this.same) for (let ph = 0; ph < this.up; ph++) {
      const h = new Float32Array(2 * H)
      let sum = 0
      for (let k = 0; k < 2 * H; k++) {
        const x = k - H + 1 - ph / this.up, y = x / H, v = x * cut * Math.PI
        sum += h[k] = Math.abs(y) >= 1 ? 0 : (v ? Math.sin(v) / v : 1) * (.42 + .5 * Math.cos(Math.PI * y) + .08 * Math.cos(2 * Math.PI * y))
      }
      this.taps.push(h.map(v => v / sum))
    }
    this.buf = new Float32Array(H) // silence before the beginning
    this.at = -H // the sample number of buf[0]
    this.n = 0 // samples given out
  }
  push(x) {
    if (this.same) return x
    const b = new Float32Array(this.buf.length + x.length), { H, up, by } = this
    b.set(this.buf)
    b.set(x, this.buf.length)
    const out = new Float32Array(Math.ceil(b.length * up / by) + 2)
    let m = 0, i
    for (; (i = Math.floor(this.n * by / up)) + H - this.at < b.length; this.n++) {
      const h = this.taps[this.n * by % up], o = i - H + 1 - this.at
      let s = 0
      for (let k = 0; k < h.length; k++) s += h[k] * b[o + k]
      out[m++] = s
    }
    const from = Math.min(b.length, Math.max(0, i - H + 1 - this.at))
    this.buf = b.slice(from)
    this.at += from
    return out.subarray(0, m)
  }
  rest() { return this.same ? new Float32Array(0) : this.push(new Float32Array(this.H + 1)) }
}

const join = l => { if (l.length == 1) return l[0]; const o = new Float32Array(l.reduce((a, x) => a + x.length, 0)); let n = 0; for (const x of l) { o.set(x, n); n += x.length } return o }

// ------------------------------------------------ live: microphone or a tab
let live = null
async function listen({ id, set, rate }) {
  const s = live = { id, q: [], last: false, wake: null }
  let take
  try {
    await ready()
    take = new Take(set)
    const down = new Down(rate)
    for (let end = false; !end;) {
      if (!s.q.length && !s.last) await new Promise(r => s.wake = r)
      // all that has come in the meantime at once: after a slow moment it catches up
      end = s.last
      const x = s.q.length ? down.push(join(s.q.splice(0))) : new Float32Array(0)
      say('text', { id, ...take.push(end ? join([x, down.rest()]) : x, end) })
      await breath()
    }
    say('done', { id, load: take.heard > 4000 ? take.work / take.heard : 0 })
  } catch (e) { say('done', { id, error: String(e?.message || e) }) }
  finally { take?.end(); if (live == s) live = null }
}

// ------------------------------------------------ files
let reading = null
async function read({ id, set, file, pcm }) {
  const s = reading = { id, stop: false }
  let take, input
  try {
    try { await ready() } catch (e) { throw Object.assign(e, { engine: true }) }
    take = new Take(set)
    const give = (x, at, last) => { const u = take.push(x, last); say('text', { id, ...u, at }) }
    let tail = new Float32Array(0)
    if (pcm) for (let i = 0; i < pcm.length && !s.stop; i += 16000) { give(pcm.subarray(i, i + 16000), i / pcm.length); await breath() }
    else {
      const M = await import('../lib/mediabunny.js')
      input = new M.Input({ source: new M.BlobSource(file), formats: M.ALL_FORMATS })
      const track = await input.getPrimaryAudioTrack().catch(e => { throw Object.assign(new Error(String(e?.message || e)), { other: true }) })
      if (!track) throw new Error('no sound')
      if (!await track.canDecode()) throw Object.assign(new Error('cannot decode'), { other: true })
      const all = await track.computeDuration()
      let down, rate = 0, mono = new Float32Array(0), hold = [], held = 0
      for await (const a of new M.AudioSampleSink(track).samples()) {
        const n = a.numberOfFrames, x = new Float32Array(n), t = a.timestamp + a.duration
        for (let c = 0; c < a.numberOfChannels; c++) {
          if (mono.length != n) mono = new Float32Array(n)
          a.copyTo(mono, { planeIndex: c, format: 'f32-planar' })
          for (let i = 0; i < n; i++) x[i] += mono[i] / a.numberOfChannels
        }
        if (rate != a.sampleRate) down = new Down(rate = a.sampleRate)
        a.close()
        const y = down.push(x)
        hold.push(y === x ? x : y.slice())
        held += y.length
        if (held >= 16000) { give(join(hold), all ? Math.min(1, t / all) : -1); hold = []; held = 0; await breath() }
        if (s.stop) break
      }
      tail = join([...hold, down ? down.rest() : tail])
    }
    if (!take.heard && !tail.length) throw new Error('no sound')
    give(tail, 1, true)
    say('done', { id })
  } catch (e) {
    // the page can still try the browser's own reader, if nothing is written yet
    say('done', { id, error: String(e?.message || e), engine: !!e?.engine, other: !e?.engine && !!(e?.other || !take?.heard && !pcm && file && e?.message != 'no sound') })
  } finally { take?.end(); input?.dispose?.(); if (reading == s) reading = null }
}

onmessage = ({ data: m }) => {
  switch (m.t) {
    case 'peek': peek(); break
    case 'load': ready().catch(e => say('failed', { quit: quit?.signal.aborted, error: String(e?.message || e) })); break
    case 'quit': quit?.abort(); break
    case 'listen': listen(m); break
    case 'pcm': if (live?.id == m.id) { live.q.push(m.x); live.wake?.() } break
    case 'read': read(m); break
    case 'stop': if (live?.id == m.id) { live.last = true; live.wake?.() } if (reading?.id == m.id) reading.stop = true; break
  }
}

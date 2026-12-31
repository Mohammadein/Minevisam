// A worker that translates between Persian and English, one paragraph after the other. It only ever downloads.
import MODEL from './model.js'
import { memory, download, open } from './parts.js'

const say = (t, m) => postMessage({ t, ...m })
let ex, at = 0, now = '', quit = null
const bytes = (p, n) => new Uint8Array(ex.memory.buffer, p, n)
const text = () => new TextDecoder().decode(bytes(ex.mt_text(), ex.mt_text_len()))

/** pair: faen, enfa. */
async function ready(pair) {
  if (now == pair) return
  const need = [MODEL.translate, MODEL[pair]]
  await download(need, (quit = new AbortController()).signal, n => say('get', { pair, have: n }))
  if (!ex) {
    const w = new Uint8Array(MODEL.translate.raw)
    let n = 0
    for (const r = await open(MODEL.translate); ;) { const { done, value } = await r.read(); if (done) break; w.set(value, n); n += value.length }
    ex = (await WebAssembly.instantiate(w)).instance.exports
  }
  if (at) ex.mt_end(at)
  at = 0
  now = ''
  // the three files of a pair are packed as one, each at a multiple of 16
  const f = MODEL[pair], p = ex.mv_alloc(f.raw)
  let n = 0
  for (const r = await open(f); ;) { const { done, value } = await r.read(); if (done) break; bytes(p + n, value.length).set(value); n += value.length }
  if (n != f.raw) throw new Error('wrong size')
  at = ex.mt_load(...f.files.flatMap(([from, size]) => [p + from, size]), pair == 'enfa' ? 1 : 0)
  ex.mv_free(p, f.raw)
  if (!at) throw new Error(text())
  now = pair
  say('ready', { pair, kept: !memory.size })
}

let line = Promise.resolve()
onmessage = ({ data: m }) => {
  if (m.t == 'quit') return quit?.abort()
  line = line.then(async () => {
    try {
      await ready(m.pair)
      if (m.text === undefined) return
      const s = new TextEncoder().encode(m.text), p = ex.mv_alloc(s.length)
      bytes(p, s.length).set(s)
      ex.mt_translate(at, p, s.length)
      ex.mv_free(p, s.length)
      say('text', { id: m.id, text: text().replaceAll('الآن', 'الان') })
    } catch (e) { say('failed', { id: m.id, pair: m.pair, quit: !!quit?.signal.aborted, error: String(e?.message || e) }) }
  })
}

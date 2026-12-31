// The page's side of the engine: is it here, bring it, and who gets its answers.
import { English } from './english.js'
import MODEL from './model.js'
import { S } from './store.js'
import { num, tr } from './common.js'

export const size = [MODEL.relaxed, MODEL.vad, MODEL.asr].reduce((a, f) => a + f.size, 0)
const one = { maximumFractionDigits: 0 }, mb = n => num(n / 1048576, one)
export const megabytes = () => mb(size)

/** kept: the model is in the browser's store, so more engines can take it from there. state: no (has to be downloaded), get (on its way), off (stored in this browser), on (running). way: 0..1 of the download. */
export const E = { state: 'no', able: true, kept: false, way: 0, have: 0, why: '' }
const watchers = [], takers = new Map()
/** f is called whenever E changes. */
export const watch = f => watchers.push(f)
const changed = () => { for (const f of watchers) f() }
export const loading = () => tr(`${mb(E.have)} از ${mb(size)} مگابایت. فقط همین یه بار دانلود می‌شه.`, `${mb(E.have)} of ${mb(size)} MB. It is downloaded only this once.`)
export const old = () => tr('این مرورگر برای این کار قدیمیه. Chrome، Edge، Firefox یا Safari رو به‌روز کن.', 'This browser is too old for this. Update Chrome, Edge, Firefox or Safari.')

const make = () => new Worker(new URL('engine.js', import.meta.url), { type: 'module' })
const worker = make()
export const tell = (t, m, move, w = worker) => w.postMessage({ t, ...m }, move || [])

let waiting = null
/** Brings the engine, the first time. False: it was stopped or did not work; then E.why may say why. */
export function fetched() {
  if (E.state == 'off' || E.state == 'on') return Promise.resolve(true)
  if (!waiting) {
    waiting = {}
    waiting.p = new Promise(r => waiting.r = r)
    Object.assign(E, { state: 'get', way: 0, have: 0, why: '' })
    tell('load')
    changed()
  }
  return waiting.p
}
export const quit = () => tell('quit')
const arrive = ok => { const w = waiting; waiting = null; changed(); w?.r(ok) }

let last = 0
/** Begins a recording or a file; f gets its messages: { t: 'text', b, c, p, at } and at the end { t: 'done', error, load, other }. */
export function take(t, m, f, move, w = worker, id = ++last) { takers.set(id, { f, w }); tell(t, { ...m, id }, move, w); return id }
const lost = w => { for (const [k, o] of [...takers]) if (o.w == w) { takers.delete(k); o.f({ t: 'done', error: 'worker', engine: w != worker }) } }
const answer = m => { const o = takers.get(m.id); if (m.t == 'done') takers.delete(m.id); o?.f(m) }

/** One more engine beside the first, so that files are written at the same time. */
export function another() {
  const w = make()
  w.onerror = e => { e.preventDefault?.(); console.error(e.message); lost(w) }
  w.onmessage = ({ data: m }) => { if (m.t == 'text' || m.t == 'done') answer(m) }
  return w
}
/** How many files at once: each takes one core and about 100 MB. */
export function most() {
  if (E.state != 'on' || !E.kept) return 1
  const cores = navigator.hardwareConcurrency || 2, gb = navigator.deviceMemory || 4
  return Math.max(1, Math.min(Math.floor(cores / 2), gb < 4 ? 2 : gb < 8 ? 3 : 6, S.saving ?? S.slow ? 2 : 6, /Android|iPhone|iPad|Mobile/.test(navigator.userAgent) ? 2 : 6))
}

worker.onerror = e => { e.preventDefault?.(); console.error(e.message); E.able = false; E.state = 'no'; lost(worker); arrive(false) }
worker.onmessage = ({ data: m }) => {
  if (m.t == 'peek') {
    E.able = m.able
    if (E.state == 'no' && m.have >= m.total) { E.state = 'off'; if (E.able) tell('load') }
    changed()
  } else if (m.t == 'get') { if (E.state == 'get') { E.way = m.have / m.total; E.have = m.have; changed() } }
  else if (m.t == 'ready') { E.state = 'on'; E.kept = m.kept; navigator.storage?.persist?.().catch(() => {}); arrive(true) }
  else if (m.t == 'failed') {
    E.state = 'no'
    E.why = m.quit ? '' : navigator.onLine === false ? tr('اینترنت وصل نیست. وصل که شد دوباره بزن؛ از همون‌جا ادامه می‌دم.', 'You are offline. Once connected, tap again: the download goes on from there.')
      : tr('دانلود نصفه موند. دوباره بزن، از همون‌جا ادامه می‌دم.', 'The download did not finish. Tap again and it goes on from there.')
    arrive(false)
  } else answer(m)
}
tell('peek')

/** How the engine should write. file: speech of others, who give no commands. */
export const how = file => ({
  lang: S.lang,
  style: [!S.punctuation && 'nopunct', S.lines && !file && 'lines', S.marks && !file && 'marks', (S.digits == 'latin' || S.lang == 'fa') && S.digits, S.english && 'english', (S.saving ?? S.slow) && 'low'].filter(Boolean).join(' '),
  words: S.lang == 'fa' ? [...S.words.map(([fa, w]) => `${w} = ${fa}`), ...English.lines()].join('\n') : '',
})

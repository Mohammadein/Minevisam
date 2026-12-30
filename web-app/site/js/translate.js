// Translation on the page: which texts wait for one, the workers that make them, and how a translation is shown.
import MODEL from './model.js'
import { E, old } from './brain.js'
import { $, tr, num, copy, told, isPersian, paragraphs, COPY, CLOSE } from './common.js'

const mb = n => num(Math.round(n / 1048576))
const size = pair => MODEL.translate.size + MODEL[pair].size
export const megabytes = () => mb(size('faen'))

// ------------------------------------------------ the workers
/** Of each direction: here (loaded once already), way (bytes on their way, -1: it does not load), kept (more workers can take it from the browser's store). */
const pairs = { faen: { here: false, way: -1 }, enfa: { here: false, way: -1 } }
let kept = true, idle = 0, last = 0
/** { w, pair, task } */
const workers = []
/** Translations under way. */
const jobs = []
const most = () => !kept ? 1 : /Android|iPhone|iPad|Mobile/.test(navigator.userAgent) ? 2 : Math.max(1, Math.min(3, (navigator.hardwareConcurrency || 2) >> 1))

function make() {
  const o = { w: new Worker(new URL('translator.js', import.meta.url), { type: 'module' }), pair: '', task: null }
  o.w.onmessage = ({ data: m }) => hear(o, m)
  o.w.onerror = e => { e.preventDefault?.(); console.error(e.message); hear(o, { t: 'failed', pair: o.pair, error: 'worker' }) }
  workers.push(o)
  return o
}
const drop = o => { o.w.terminate(); workers.splice(workers.indexOf(o), 1) }

function hear(o, m) {
  const p = pairs[m.pair || o.pair]
  if (m.t == 'get') { if (!p.here) { p.way = m.have; for (const j of jobs) if (j.pair == m.pair) j.paint() } return }
  if (m.t == 'ready') { p.here = true; p.way = -1; kept = m.kept; if (o.task == 'load') o.task = null; return pump() }
  const task = o.task
  o.task = null
  if (m.t == 'text') { const j = task.job; if (jobs.includes(j)) j.got(task.i, m.text) }
  else {
    p.way = -1
    const why = !E.able ? old() : navigator.onLine === false && !p.here ? tr('اینترنت وصل نیست. وصل که شد دوباره بزن.', 'You are offline. Try again once connected.')
      : !p.here ? tr('دانلود نصفه موند. دوباره بزن، از همون‌جا ادامه می‌دم.', 'The download did not finish. Try again and it goes on from there.')
        : tr('نتونستم ترجمه‌ش کنم. دوباره امتحان کن.', 'I could not translate it. Try again.')
    if (!m.quit) console.error(m.error)
    // after a stop, whoever came in the meantime begins the download anew
    if (!m.quit) for (const j of jobs.filter(j => task?.job ? j == task.job : j.pair == o.pair)) j.end('bad', why)
    if (m.error == 'worker') drop(o)
  }
  pump()
}

/** Gives work to whoever has none: the texts take turns, so all of them go on at the same time. */
function pump() {
  clearTimeout(idle)
  // what is only in the workers' memory would be downloaded again
  if (!jobs.length) { if (kept) idle = setTimeout(() => { for (const o of [...workers]) drop(o) }, 60000); return }
  for (const pair in pairs) {
    const p = pairs[pair]
    if (p.here || p.way >= 0 || !jobs.some(j => j.pair == pair)) continue
    const o = workers.find(o => !o.task) || (workers.length < most() ? make() : null)
    if (!o) continue
    p.way = 0
    o.pair = pair
    o.task = 'load'
    o.w.postMessage({ t: 'load', pair })
  }
  for (;;) {
    const j = jobs.filter(j => pairs[j.pair].here && j.next < j.from.length).sort((a, b) => a.next - a.to.length - b.next + b.to.length)[0]
    if (!j) break
    const o = workers.find(o => !o.task && o.pair == j.pair) || (workers.length < most() ? make() : workers.find(o => !o.task))
    if (!o) break
    o.pair = j.pair
    o.task = { job: j, i: j.next }
    o.w.postMessage({ t: 'text', id: ++last, pair: j.pair, text: j.from[j.next++] })
  }
  for (const j of jobs) j.paint()
}

// ------------------------------------------------ one text and its translation
/** state: '' (not begun), run, done, bad. Its element shows it all by itself; `ended` is called when it is done, failed or stopped. */
export class Translation {
  constructor(text, before = '', ended = () => {}) {
    this.text = text
    this.from = paragraphs(text)
    this.pair = isPersian(text) ? 'faen' : 'enfa'
    this.to = before ? before.split('\n') : []
    this.early = new Map()
    this.next = this.to.length
    this.state = before ? 'done' : ''
    this.why = ''
    this.ended = ended
    this.both = false
    this.el = Object.assign(document.createElement('div'), { className: before ? 'other still' : 'other' })
    this.el.innerHTML = `<div class="tr"></div><div class="how"><p role="status"></p><button class="ic" data-o="copy">${COPY}</button><button class="ic" data-o="stop">${CLOSE}</button><button class="again" data-o="again"></button></div>`
    this.el.onclick = e => {
      const b = e.target.closest('[data-o]'), k = b?.dataset.o
      if (!b) return
      e.stopPropagation()
      if (k == 'copy') copy(this.translation).then(() => told(b, tr('ترجمه کپی شد', 'Translation copied')))
      if (k == 'stop') this.stop()
      if (k == 'again') this.start()
    }
    this.paint()
  }
  get translation() { return this.to.join('\n') }
  get done() { return this.state == 'done' }

  start() {
    if (this.state == 'run' || this.done) return this
    this.next = this.to.length
    this.early.clear()
    this.state = 'run'
    if (!this.from.length || !E.able) { this.end('bad', E.able ? '' : old()); return this }
    jobs.push(this)
    pump()
    return this
  }
  /** Nobody wants it any more. */
  stop() {
    if (this.state != 'run') return
    this.end('')
    if (!jobs.some(j => j.pair == this.pair) && !pairs[this.pair].here) workers.find(o => o.task == 'load' && o.pair == this.pair)?.w.postMessage({ t: 'quit' })
  }
  end(state, why = '') {
    const i = jobs.indexOf(this)
    if (i >= 0) jobs.splice(i, 1)
    this.state = state
    this.why = why
    this.paint()
    this.ended(this)
  }
  got(i, t) {
    this.early.set(i, t)
    while (this.early.has(this.to.length)) this.to.push(this.early.get(this.to.length))
    if (this.to.length == this.from.length) this.end('done'); else this.paint()
  }

  /** both: every paragraph of the original above its translation. */
  paint(both = this.both) {
    const box = this.el.firstChild, p = $('.how p', this.el), run = this.state == 'run', way = pairs[this.pair].way
    if (both != this.both) { this.both = both; box.replaceChildren(); this.el.classList.add('still') }
    const add = (c, t, dir = 'auto') => { const x = document.createElement('p'); x.className = c; x.dir = dir; x.textContent = t; box.insertBefore(x, wait) }
    // the place of what comes next; it stays as it is meanwhile
    let wait = $('.wait', box)
    if (wait && !run) { wait.remove(); wait = null }
    for (let i = box.querySelectorAll('.to:not(.wait)').length; i < this.to.length; i++) { if (both) add('from', this.from[i] || ''); add('to', this.to[i]) }
    if (run && !wait) add('to wait', '', this.pair == 'enfa' ? 'rtl' : 'ltr')
    this.el.classList.toggle('busy', run)
    const t = this.why || (run ? way >= 0 ? tr(`اول باید ترجمه رو دانلود کنم: ${mb(way)} از ${mb(size(this.pair))} مگابایت. فقط همین یه بار.`, `Downloading the translation first: ${mb(way)} of ${mb(size(this.pair))} MB. Only this once.`) : tr('دارم ترجمه می‌کنم…', 'Translating…')
      : this.done ? tr('ترجمه‌ست؛ ممکنه اشتباه داشته باشه.', 'A translation; it may contain mistakes.') : '')
    p.setAttribute('aria-live', way >= 0 ? 'off' : 'polite')
    if (p.textContent != t) p.textContent = t
    for (const b of this.el.querySelectorAll('[data-o]')) {
      const k = b.dataset.o
      b.hidden = k == 'copy' ? !this.done : k == 'stop' ? !run : this.state != 'bad' || !E.able
      if (k == 'again') b.textContent = tr('دوباره', 'Again')
      else b.setAttribute('aria-label', k == 'copy' ? tr('کپی ترجمه', 'Copy the translation') : tr('ترجمه نکن', 'Stop translating'))
    }
  }
}
/** For Word and PDF: the text, and its translation if there is one. */
export const parts = (name, text, t) => [{ name, text }, ...t?.done ? [{ name: name ? tr(`ترجمه‌ی ${name}`, `Translation of ${name}`) : tr('ترجمه', 'Translation'), text: t.translation }] : []]

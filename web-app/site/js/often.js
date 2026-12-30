// Phrases the user needs often: up to five, set in the settings or from the history; on the first page a tap copies one.
import { S, save } from './store.js'
import { $, tr, num, esc, copy, told, offer, COPY, EDIT } from './common.js'

const MOST = 5
const places = () => Array.from({ length: MOST }, (_, i) => S.phrases[i] || '')
const all = () => places().filter(Boolean)
const put = list => { S.phrases = list; save(); paint() }
export const count = () => all().length
export const has = t => places().includes(t.trim())

/** On the first page; nothing until there is one. */
export function paint() {
  const el = $('#often'), list = all()
  el.hidden = !list.length
  el.innerHTML = list.length ? `<p id="oh">${tr('عبارت‌های پرکاربرد؛ بزنی کپی می‌شه.', 'Phrases you use a lot; tap to copy.')}</p><div class="how"><ul aria-labelledby="oh">${list.map((t, i) => `<li><button data-often="${i}" title="${esc(t)}">${COPY}<bdi>${esc(t.replace(/\s+/g, ' '))}</bdi></button></li>`).join('')}</ul><a class="ic" href="#phrases" aria-label="${tr('ویرایش عبارت‌ها', 'Edit the phrases')}">${EDIT}</a></div>` : ''
}
document.addEventListener('click', async e => {
  const b = e.target.closest('[data-often]')
  if (b) { await copy(all()[b.dataset.often]); told(b, tr('کپی شد', 'Copied')) }
})

/** Their page: five fields; what is typed is kept at once. */
export const page = () => {
  const say = tr(['سلام، چطوری؟ خوبی؟', 'چند دقیقه دیگه بهت زنگ می‌زنم.'], ['Hi, how are you?', 'I’ll call you back in a minute.'])
  return `<p>${tr('چیزهایی رو که زیاد می‌نویسی اینجا بذار، تا ۵ تا. توی صفحه‌ی اول میان و با یه ضربه کپی می‌شن.', 'Put what you write often here, up to 5. They appear on the first page, and a tap copies one.')}</p>
    <ol class="fields">${places().map((t, i) => `<li><span aria-hidden="true">${num(i + 1)}</span><textarea rows="1" dir="auto" data-place="${i}" aria-label="${tr('عبارت', 'Phrase')} ${num(i + 1)}" placeholder="${say[i] || ' '}">${esc(t)}</textarea></li>`).join('')}</ol>
    <p>${tr('از «سابقه‌ی گفته‌ها» هم می‌تونی با زدن ستاره، یه گفته رو بیاری اینجا.', 'In “What I said”, the star brings something you said here, too.')}</p>`
}
document.addEventListener('input', e => {
  const i = e.target.dataset?.place
  if (i) put(places().map((t, k) => k == i ? e.target.value.trim() : t))
})

/** The star of the history: makes t one of them, or takes it back. then: draws the history anew. */
export async function star(t, then) {
  t = t.trim()
  const was = places(), undo = tr('برش گردون', 'Undo'), back = () => { put(was); then() }
  const set = (i, x, told) => { put(was.map((p, k) => k == i ? x : p)); then(); offer(told, undo, back) }
  const at = was.indexOf(t), free = was.indexOf(''), added = tr('شد عبارت پرکاربرد', 'Added to your phrases')
  if (at >= 0) set(at, '', tr('از عبارت‌های پرکاربرد برداشته شد', 'Removed from your phrases'))
  else if (free >= 0) set(free, t, added)
  else { const i = await ask(was); if (i >= 0) set(i, t, added) }
}
/** All places are taken: which one is to go? -1: none. */
const ask = list => new Promise(yes => {
  const d = Object.assign(document.createElement('dialog'), { className: 'ask' })
  d.setAttribute('aria-labelledby', 'askh')
  d.innerHTML = `<h2 id="askh">${tr('هر ۵ تا جا پره. جای کدوم بذارمش؟', 'All 5 places are taken. Which one should it replace?')}</h2>${list.map((t, i) => `<button class="row" value="${i}"><b><bdi>${esc(t.replace(/\s+/g, ' '))}</bdi></b></button>`).join('')}<button class="quiet" value="-1">${tr('بی‌خیال', 'Never mind')}</button>`
  let i = -1
  d.onclick = e => { const b = e.target.closest('button'); if (b) i = +b.value; if (b || e.target == d) d.close() }
  d.onclose = () => { yes(i); setTimeout(() => d.remove(), 250) }
  document.body.append(d)
  d.showModal()
})

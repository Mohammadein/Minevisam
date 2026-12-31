// The help: one topic for each ability of the Android app, the Windows app and the site. Texts: ../../../design/help.json; addresses: design/HELP.md
import { $, $$, tr, esc, pic, DOWN } from './common.js'
import topics from './topics.js' // written by build.mjs

const PLAY = '<svg width="64" height="64" viewBox="0 0 64 64" aria-hidden="true"><circle cx="32" cy="32" r="32"/><path d="M26 21.500v21l17-10.500z"/></svg>'
// the topics whose icon has another name
const OF = { start: 'download', denied: 'lock', language: 'speech', look: 'size', offline: 'lock' }
const at = () => location.hash.slice(1).split('/')
const here = () => topics[at()[1]] ? at()[1] : 'web'

// the videos, by topic: a list on the site that videos.mjs writes, so that a new video needs no new version of anything
let films = {}
const mark = () => `<em>${tr('ویدیو', 'Video')}</em>`
const film = (v, t) => `<button class="play" data-play="${esc(v.src)}" style="--w:${+v.w};--h:${+v.h}" aria-label="${tr('پخش ویدیوی', 'Play the video of')} ${esc(t)}"><img src="${esc(v.poster)}" alt="" loading="lazy" width="${+v.w}" height="${+v.h}">${PLAY}</button>`
async function look() {
  try {
    const r = await fetch('video/list.json', { cache: 'no-cache' })
    if (r.ok) films = await r.json()
  } catch { return } // without the internet the texts are enough
  for (const el of $$('[data-topic]')) {
    const v = films[`${here()}/${el.dataset.topic}`]
    if (!v || $('.play', el)) continue
    $('summary b', el).insertAdjacentHTML('afterend', mark())
    $('.in', el).insertAdjacentHTML('afterbegin', film(v, $('summary b', el).textContent))
  }
  // who comes from «ویدیوش رو ببین» in an app, which does not know which topics have one
  const el = here() != 'web' && at()[2] && $(`[data-topic="${CSS.escape(at()[2])}"]`)
  if (el && !$('.play, .none', el)) $('.in', el).insertAdjacentHTML('afterbegin', `<p class="none">${tr('ویدیوی این بخش هنوز آماده نیست؛ فعلاً متنش رو بخون.', 'The video of this part is not ready yet; here is the text for now.')}</p>`)
}

export const show = () => {
  look()
  const app = here(), names = { web: tr('سایت', 'Website'), android: tr('اندروید', 'Android'), windows: tr('ویندوز', 'Windows') }
  return `<p>${tr('روی هر کدوم بزن تا بگم چطوری کار می‌کنه.', 'Tap one to see how it works.')}</p>
    <nav class="tabs" aria-label="${tr('راهنمای', 'Help for')}">${Object.entries(names).map(([k, n]) => `<a href="#help/${k}"${k == app ? ' aria-current="true"' : ''}>${pic(k == 'web' ? 'language' : k, 20)}${n}</a>`).join('')}</nav>`
    + topics[app].map(o => {
      const [t, ...all] = tr(o.fa, o.en), v = films[`${app}/${o.id}`]
      return `<details class="topic" data-topic="${o.id}"${o.id == at()[2] ? ' open' : ''}><summary class="row">${pic(app == 'web' && o.id == 'start' ? 'speak' : OF[o.id] || o.id)}<b>${esc(t)}</b>${v ? mark() : ''}${DOWN}</summary><div class="in">`
        + (v ? film(v, t) : '')
        + all.map(p => `<p>${esc(p)}</p>`).join('') + '</div></details>'
    }).join('')
}
/** Brings the topic of the address into sight. */
export function reach() {
  const id = at()[2], el = id && $(`[data-topic="${CSS.escape(id)}"]`)
  if (el) el.scrollIntoView({ block: 'start', behavior: 'instant' })
}
// the address is always that of the topic opened last, to send it to somebody
document.addEventListener('toggle', e => {
  const id = e.target.dataset?.topic
  if (!id || at()[0] != 'help') return
  if (e.target.open) history.replaceState(null, '', `#help/${here()}/${id}`)
  else { $('video', e.target)?.pause(); if (at()[2] == id) history.replaceState(null, '', `#help/${here()}`) }
}, true)
// a video is fetched only when it is played
document.addEventListener('click', e => {
  const b = e.target.closest('[data-play]')
  if (!b) return
  const v = Object.assign(document.createElement('video'), { src: b.dataset.play, controls: true, autoplay: true, playsInline: true, className: 'play' })
  v.style.cssText = b.style.cssText
  v.onerror = () => { const p = Object.assign(document.createElement('p'), { textContent: tr('ویدیو باز نشد. اینترنتت رو ببین و دوباره بزن.', 'The video did not open. Check your internet and try again.') }); p.setAttribute('role', 'status'); b.parentElement.querySelector('[role=status]')?.remove(); v.replaceWith(b, p) }
  b.replaceWith(v)
  v.focus({ preventScroll: true })
})

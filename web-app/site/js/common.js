// Small things every part of the page uses.
import { S } from './store.js'
import ICONS from './icons.js' // written by build.mjs

export const $ = (q, r = document) => r.querySelector(q), $$ = (q, r = document) => [...r.querySelectorAll(q)]
export const tr = (fa, en) => S.ui == 'en' ? en : fa
export const num = (n, o) => new Intl.NumberFormat(S.ui == 'en' ? 'en' : 'fa', o).format(n)
export const percent = p => tr(`${num(Math.floor(p * 100))}٪`, `${Math.floor(p * 100)}%`)
export const esc = s => s.replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`)

const icon = (d, s = 22, c = '') => `<svg class="i ${c}" width="${s}" height="${s}" viewBox="0 0 24 24" aria-hidden="true">${d}</svg>`
/** An icon of the set all three apps share: ../../../design/icons. */
export const pic = (k, s = 22, c = 'of') => icon(`<path d="${ICONS[k]}"/>`, s, c)
export const GO = icon('<path d="M14.5 5.5L8 12l6.500 6.500"/>', 20, 'go-on'), DOWN = icon('<path d="M6 9.500l6 6 6-6"/>', 18, 'down-on'), BACK = icon('<path d="M9.500 5.500L16 12l-6.500 6.500"/>', 24)
export const COPY = pic('copy', 22, ''), CLOSE = pic('close', 20, ''), EDIT = pic('writing', 22, ''), PAGE = pic('page', 22, ''), STAR = pic('phrases', 22, 'star'), TURN = pic('translate', 22, ''), LOCK = pic('lock', 20, '')
export const DONE = icon('<path pathLength="1" d="M5 12.500l4.800 4.800L19.500 7"/>', 22, 'done')

/** New lines are words of their own in what the engine says. */
export const plain = t => t.replace(/ *(\n+) */g, '$1').replace(/ {2,}/g, ' ')

export async function copy(t) {
  try { await navigator.clipboard.writeText(t) } catch {
    const a = Object.assign(document.createElement('textarea'), { value: t, style: 'position:fixed;opacity:0' })
    document.body.append(a); a.select(); document.execCommand('copy'); a.remove()
  }
}

/** Says on the button itself that it has happened: a tick is drawn in place of its picture. */
export function told(b, t) {
  const s = $('span', b), high = b.parentElement.offsetHeight
  b.was ??= [s?.textContent, $('svg', b).outerHTML]
  $('svg', b).outerHTML = DONE
  if (s) {
    s.textContent = t
    // no room for the longer word: the tick is enough
    if (b.parentElement.offsetHeight > high) s.textContent = b.was[0]
  } else offer(t)
  clearTimeout(b.told)
  b.told = setTimeout(() => { if (s) s.textContent = b.was[0]; $('svg', b).outerHTML = b.was[1]; b.was = null }, 1600)
}

// ------------------------------------------------ motion
export const calm = matchMedia('(prefers-reduced-motion: reduce)')
/** What `change` moves up or down goes there instead of jumping. all: gives [key, element] pairs, before and after. */
export function glide(all, change) {
  if (calm.matches) return change()
  const was = new Map()
  for (const [k, el] of all()) if (el?.offsetParent) was.set(k, el.getBoundingClientRect().top)
  change()
  for (const [k, el] of all()) {
    if (!was.has(k) || !el?.offsetParent) continue
    for (const a of el.getAnimations()) if (a.id == 'glide') a.cancel()
    const d = was.get(k) - el.getBoundingClientRect().top
    if (Math.abs(d) > 1) el.animate([{ transform: `translateY(${d}px)` }, { transform: 'none' }], { id: 'glide', duration: 320, easing: 'cubic-bezier(.32, .72, 0, 1)' })
  }
}
/** The whole page turns into another look or language. */
export const melt = change => calm.matches || !document.startViewTransition ? change() : void document.startViewTransition(change)

// ------------------------------------------------ texts
/** Long speech has no paragraphs of its own: a new one begins after a sentence, once there is enough. */
export function paragraphs(t) {
  const all = []
  for (const part of t.split('\n')) {
    let p = ''
    for (const w of part.split(/\s+/)) if (w) {
      p += (p && ' ') + w
      if (p.length >= 350 && /[.!?؟…]$/.test(w) || p.length >= 900) { all.push(p); p = '' }
    }
    if (p) all.push(p)
  }
  return all
}
export const isPersian = t => (t.match(/[\u0600-\u06ff]/g) || []).length * 2 >= (t.match(/\p{L}/gu) || []).length

/** A short word at the bottom, perhaps with one thing to do about it. */
export function offer(t, name, f) {
  const u = $('#undo'), b = $('button', u)
  $('span', u).textContent = t
  b.hidden = !name
  b.textContent = name || ''
  b.onclick = () => { u.classList.remove('open'); f() }
  u.classList.add('open')
  clearTimeout(offer.t)
  offer.t = setTimeout(() => u.classList.remove('open'), name ? 6000 : 2200)
}

/** docs: [{ name, text }]; kind: word, pdf. */
export async function paper(kind, docs, b, as) {
  if (b.getAttribute('aria-busy')) return
  b.setAttribute('aria-busy', true)
  try {
    const P = await import('./papers.js'), d = new Date(), two = n => String(n).padStart(2, '0'), a = document.createElement('a')
    a.href = URL.createObjectURL(await P[kind](docs))
    a.download = `${as ? as.replace(/\.[^.]{1,5}$/, '').replace(/[\\/:*?"<>|\u0000-\u001f\u200b-\u200f\u202a-\u202e\u2066-\u2069]/g, ' ').trim() || 'minevisam' : `minevisam-${d.getFullYear()}-${two(d.getMonth() + 1)}-${two(d.getDate())}-${two(d.getHours())}${two(d.getMinutes())}`}.${kind == 'word' ? 'docx' : 'pdf'}`
    a.click()
    setTimeout(() => URL.revokeObjectURL(a.href), 60000)
  } catch (e) { console.error(e); offer(tr('فایل ساخته نشد. یه بار دیگه بزن.', 'The file could not be made. Try again.')) }
  b.removeAttribute('aria-busy')
}

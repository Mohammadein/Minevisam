// The words that come with the program: said inside Persian, written in English. Each can be turned back to Persian.
import { S, save } from './store.js'
import { $, tr, num, esc, pic } from './common.js'
import LIST from './list.js' // written by build.mjs from the engine's own list: [English, spellings]

const FEW = 10
let q = '', whole = false
/** As the engine compares: half spaces, vowel marks and letters with two forms make no difference. */
const key = t => t.toLowerCase().replace(/[\u200c\u064b-\u0652]/g, '').replace(/[آأإ]/g, 'ا').replace(/[ئي]/g, 'ی').replace(/ك/g, 'ک').replace(/\s+/g, ' ').trim()
const KEYS = LIST.map(([en, fa]) => key([en, ...fa].join('\n')))

const line = ([en, [fa]]) => `<li><button class="row" role="switch" data-en="${esc(en)}" aria-checked="${!S.persian.includes(en)}"><b><bdi lang="en">${esc(en)}</bdi><small><bdi lang="fa">${esc(fa)}</bdi></small></b><span class="sw"></span></button></li>`
function found() {
  const k = key(q)
  // what starts with it comes first
  if (k) return LIST.map((w, i) => [w, KEYS[i].split('\n').some(x => x.startsWith(k)) ? 0 : KEYS[i].includes(k) ? 1 : 2]).filter(([, n]) => n < 2).sort((a, b) => a[1] - b[1]).map(([w]) => w)
  // what was turned back stands at the top, where it can be found again
  const off = LIST.filter(([en]) => S.persian.includes(en)), on = LIST.filter(([en]) => !S.persian.includes(en))
  return [...off, ...whole ? on : on.slice(0, FEW)]
}
function paint() {
  const all = found(), rest = LIST.length - all.length
  $('#el').innerHTML = all.map(line).join('')
  $('#en').textContent = !q.trim() ? '' : all.length ? tr(`${num(all.length)} کلمه پیدا شد.`, all.length == 1 ? '1 word found.' : `${all.length} words found.`)
    : tr('این کلمه توی لیست نیست. می‌تونی همین بالا خودت اضافه‌ش کنی.', 'This word is not in the list. You can add it yourself above.')
  $('#ea').hidden = !!q.trim() || !rest
  $('#ea').textContent = tr(`${num(rest)} تای دیگه رو هم نشون بده`, `Show the other ${rest}`)
}
export const English = {
  show() {
    q = ''; whole = false
    setTimeout(() => $('#el') && paint())
    return `<section class="known"><h3>${tr('کلمه‌های پیش‌فرض', 'Default words')}</h3><p>${S.english ? tr('اینا رو وسط فارسی، انگلیسی می‌نویسم. هر کدوم رو خاموش کنی، فارسی می‌نویسمش.', 'Inside Persian I write these in English. Turn one off and I write it in Persian letters.')
      : tr('الان هیچ‌کدوم انگلیسی نوشته نمی‌شن، چون «کلمه‌های انگلیسی وسط فارسی» توی <a href="#settings">تنظیمات</a> خاموشه.', 'None of them is written in English now, as “English words inside Persian” is off in the <a href="#settings">settings</a>.')}</p>
      <label class="find">${pic('search')}<input id="eq" type="search" autocomplete="off" autocapitalize="off" spellcheck="false" enterkeyhint="search" placeholder="${tr('جستجو، فارسی یا انگلیسی', 'Search, in Persian or English')}" aria-label="${tr('جستجو توی کلمه‌های پیش‌فرض', 'Search the default words')}"></label>
      <p id="en" role="status"></p><ul id="el"></ul><button class="quiet" id="ea" hidden></button></section>`
  },
  /** One line for each word that was turned back, as the engine reads them. */
  lines: () => S.persian.map(w => `-${w}`),
}
document.addEventListener('input', e => { if (e.target.id == 'eq') { q = e.target.value; paint() } })
document.addEventListener('click', e => {
  if (e.target.closest('#ea')) { const n = $('#el').children.length; whole = true; paint(); return $('#el').children[n]?.firstChild.focus({ preventScroll: true }) }
  const b = e.target.closest('[data-en]')
  if (!b) return
  const w = b.dataset.en, on = b.getAttribute('aria-checked') != 'true'
  S.persian = S.persian.filter(x => x != w)
  if (!on) S.persian.push(w)
  save()
  b.setAttribute('aria-checked', on)
})

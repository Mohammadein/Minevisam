// The page with the apps and the source code. Addresses, versions and sizes: ../../links.json, copied by build.mjs.
import { $, $$, tr, num, esc, pic } from './common.js'
import links from './links.js'

const ALL = [
  ['windows', () => tr('ویندوز', 'Windows'),
    () => tr('توی هر برنامه‌ی کامپیوترت حرف بزن و بنویس. بدون اینترنت.', 'Speak to write in any app on your computer. Without internet.'), () => tr('برای ویندوز ۱۰ و ۱۱', 'For Windows 10 and 11')],
  ['android', () => tr('اندروید', 'Android'),
    () => tr('یه دکمه‌ی کوچیک کنار کیبوردت؛ توی هر برنامه‌ای کار می‌کنه. بدون اینترنت.', 'A small button beside your keyboard; it works in any app. Without internet.'), () => tr('برای اندروید ۸ به بالا', 'For Android 8 and newer')],
  ['github', () => tr('گیت‌هاب', 'GitHub'),
    () => tr('کد اپ‌ها و همین سایت، باز برای همه؛ با مجوز GPL-3.0.', 'The code of the apps and of this site, open to everyone under GPL-3.0.'), () => ''],
]
export const show = () => `<div class="ways"><svg class="path" aria-hidden="true"><defs><linearGradient id="way" gradientUnits="userSpaceOnUse" x1="0" x2="0" y1="0"><stop offset=".12" stop-color="#1FA35B"/><stop offset=".42" stop-color="var(--fg)"/><stop offset=".62" stop-color="var(--fg)"/><stop offset=".92" stop-color="#E0393E"/></linearGradient></defs><path pathLength="1" fill="none" stroke="url(#way)"/></svg>${ALL.map(([k, name, what, needs]) => {
  const { url, version, mb } = links[k], go = k == 'github' ? tr('دیدن کد', 'See the code') : tr('دانلود', 'Download')
  const more = [needs(), version && tr(`نسخه‌ی ${version.replace(/\d/g, d => num(+d)).replaceAll('.', '٫')}`, `version ${version}`), mb && tr(`${num(mb)} مگابایت`, `${mb} MB`)].filter(Boolean)
  return `<section class="way"><span class="pic">${pic(k, 24)}</span><h3>${name()}</h3><p>${what()}</p>${more.length ? `<p class="fine">${more.join(tr('، ', ', '))}</p>` : ''}`
    + (url ? `<a class="go" href="${esc(url)}"${k == 'github' ? ' target="_blank" rel="noopener"' : ''} aria-label="${go}: ${name()}">${pic(k == 'github' ? k : 'download')}${go}</a>` : `<p class="soon">${tr('به‌زودی', 'Coming soon')}</p>`) + '</section>'
}).join('')}</div>`

/** The logo's line comes down the side and makes a loop around each picture. */
export function line() {
  const box = $('.ways')
  if (!box) return
  const draw = () => {
    const top = box.getBoundingClientRect().top, ys = $$('.pic', box).map(e => { const r = e.getBoundingClientRect(); return Math.round(r.top + r.height / 2 - top) })
    $('.path path', box).setAttribute('d', `M54 ${ys[0]}` + ys.map((y, i) => `${i ? `L54 ${y}` : ''}A26 26 0 0 1 2 ${y}A26 26 0 0 1 54 ${y}`).join(''))
    $('#way').setAttribute('y2', ys.at(-1) + 26)
  }
  new ResizeObserver(draw).observe(box)
  draw()
}

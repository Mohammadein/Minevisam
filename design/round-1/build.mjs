// Mockups only, nothing here is used by the app. `node build.mjs` writes the pages, shoot.sh turns them into pictures.
import fs from 'node:fs'
const logo = f => 'data:image/svg+xml;base64,' + fs.readFileSync(new URL('../../logo/' + f, import.meta.url)).toString('base64')
const APPICON = logo('icon-dark-rounded.svg')
const LOOP = 'M356.0 4.0C326.2 4.0 302.0 -20.2 302.0 -50.0C302.0 -79.8 326.2 -104.0 356.0 -104.0C385.8 -104.0 410.0 -79.8 410.0 -50.0C410.0 -20.2 385.8 4.0 356.0 4.0C324.7 4.0 293.3 4.0 262.0 4.0C224.3 4.0 188.0 23.8 188.0 58.0C188.0 78.0 202.5 94.8 222.0 100.0C244.0 105.9 258.0 127.0 258.0 150.0C258.0 195.0 212.6 224.0 164.0 224.0C106.8 224.0 63.1 174.8 58.0 116.0'
let uid = 0
const BTN = []
const loopMark = (s, mid = '#fff') => { const i = 'l' + uid++; return `<svg width="${s}" height="${s}" viewBox="-20 -160 510 540"><defs><linearGradient id="${i}" gradientUnits="userSpaceOnUse" x1="412" y1="0" x2="58" y2="0"><stop offset=".2" stop-color="#1FA35B"/><stop offset=".36" stop-color="${mid}"/><stop offset=".6" stop-color="${mid}"/><stop offset=".8" stop-color="#E0393E"/></linearGradient></defs><path d="${LOOP}" fill="none" stroke="url(#${i})" stroke-width="50" stroke-linecap="round"/><circle cx="208" cy="312" r="29" fill="#E0393E"/><circle cx="134" cy="312" r="29" fill="#E0393E"/></svg>` }

/** One continuous line that carries the voice: flat where silent, tall where loud. */
const voice = (w, h, { mid = '#fff', sw = 3, amp = 1, n = 9, seed = 1 } = {}) => {
  const i = 'v' + uid++, y0 = h / 2; let d = `M${sw} ${y0}`
  const step = (w - 2 * sw) / n
  for (let k = 0; k < n; k++) {
    const e = Math.sin(Math.PI * (k + .5) / n), a = (h / 2 - sw) * amp * e * (.45 + .55 * Math.abs(Math.sin(k * 2.3 + seed))) * (k % 2 ? 1 : -1)
    const x = sw + k * step
    d += ` C${x + step * .36} ${y0} ${x + step * .22} ${y0 + a * 1.3} ${x + step * .5} ${y0 + a * 1.3} S${x + step * .64} ${y0} ${x + step} ${y0}`
  }
  return `<svg width="${w}" height="${h}" viewBox="0 0 ${w} ${h}" style="overflow:visible"><defs><linearGradient id="${i}" gradientUnits="userSpaceOnUse" x1="${w}" y1="0" x2="0" y2="0"><stop offset=".12" stop-color="#1FA35B"/><stop offset=".34" stop-color="${mid}"/><stop offset=".66" stop-color="${mid}"/><stop offset=".88" stop-color="#E0393E"/></linearGradient></defs><path d="${d}" fill="none" stroke="url(#${i})" stroke-width="${sw}" stroke-linecap="round" stroke-linejoin="round"/></svg>`
}
const I = (d, s = 24, w = 2) => `<svg class="i" width="${s}" height="${s}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round">${d}</svg>`
const P = {
  mic: '<rect x="8.5" y="2.8" width="7" height="12" rx="3.5"/><path d="M5 11.5a7 7 0 0 0 14 0M12 18.5V21.5"/>',
  back: '<path d="M21 5.5H9.2L3 12l6.2 6.5H21zM12.2 9.4l5.2 5.2M17.4 9.4l-5.2 5.2"/>',
  enter: '<path d="M20 5v6.5a3 3 0 0 1-3 3H4.5M9 10l-4.5 4.5L9 19"/>',
  gear: '<path d="M4 7h9M17.5 7H20M4 17h2.5M11 17h9"/><circle cx="15.2" cy="7" r="2.3"/><circle cx="8.8" cy="17" r="2.3"/>',
  kbd: '<rect x="2.5" y="5.5" width="19" height="13" rx="2.5"/><path d="M6.5 9.8h.01M10.2 9.8h.01M13.8 9.8h.01M17.5 9.8h.01M8 14.5h8"/>',
  check: '<path d="M4.5 12.5l5 5L19.5 7"/>', left: '<path d="M14.5 5.5L8 12l6.5 6.5"/>', right: '<path d="M9.5 5.5L16 12l-6.5 6.5"/>', down: '<path d="M5.5 9.5L12 16l6.5-6.5"/>',
  lock: '<rect x="5" y="10.5" width="14" height="10" rx="2.5"/><path d="M8 10.5V7.8a4 4 0 0 1 8 0v2.7"/>',
  clip: '<path d="M19 11.5l-7.3 7.3a4.6 4.6 0 0 1-6.5-6.5l7.8-7.8a3 3 0 0 1 4.3 4.3l-7.7 7.7a1.5 1.5 0 0 1-2.1-2.1l6.9-6.9"/>',
  send: '<path d="M20.5 12L4 4.5l3 7.5-3 7.5z"/>', lang: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c5 5.6 5 12.4 0 18M12 3c-5 5.6-5 12.4 0 18"/>',
  words: '<path d="M4 6h16M4 12h10M4 18h6"/><path d="M18 14v7M14.5 17.5h7"/>', btn: '<circle cx="12" cy="12" r="8.8"/><circle cx="12" cy="12" r="3.2"/>',
  scrib: '<rect x="9.2" y="1.8" width="5.6" height="9.4" rx="2.8"/><path d="M6 8.8a6 6 0 0 0 12 0"/><path d="M20 19c-1.6 0-1.6 2.6-3.2 2.6S15.200 19 13.600 19s-1.6 2.6-3.200 2.600S8.800 19 7.200 19 5.600 21 4 21"/>',
  info: '<circle cx="12" cy="12" r="9"/><path d="M12 11v5.5M12 7.6v.01"/>', key: '<rect x="3" y="4" width="18" height="16" rx="3"/><path d="M8 15h8M8 9.500h.01M12 9.500h.01M16 9.500h.01"/>'
}
const ic = (n, s, w) => I(P[n], s, w)
const stop = (s, r = 3, c = 'currentColor') => `<svg width="${s}" height="${s}" viewBox="0 0 ${s} ${s}"><rect width="${s}" height="${s}" rx="${r}" fill="${c}"/></svg>`
/** Twelve-petal shape of Material 3 Expressive. */
const cookie = (s, fill, { n = 9, depth = .05, rot = 0 } = {}) => {
  let d = ''; const N = 240, R = s / 2 / (1 + depth)
  for (let k = 0; k <= N; k++) { const t = 2 * Math.PI * k / N, r = R * (1 + depth * Math.cos(n * t)); d += (k ? 'L' : 'M') + (s / 2 + r * Math.cos(t + rot)).toFixed(2) + ' ' + (s / 2 + r * Math.sin(t + rot)).toFixed(2) }
  return `<svg width="${s}" height="${s}" viewBox="0 0 ${s} ${s}" style="position:absolute;inset:0;overflow:visible"><path d="${d}Z" fill="${fill}"/></svg>`
}

// ---------------------------------------------------------------- what every direction shares: the phone and other people's apps
const bar = '<div class="stat"><b>۱۰:۳۰</b><span><svg width="42" height="12" viewBox="0 0 42 12" fill="currentColor"><path d="M0 9h2.500v3H0zM4 6h2.500v6H4zM8 3h2.500v9H8zM12 0h2.500v12H12z"/><rect x="22" y="1" width="17" height="10" rx="3" opacity=".35"/><rect x="22" y="1" width="12" height="10" rx="3"/><rect x="40" y="4" width="1.800" height="4" rx=".9"/></svg></span></div>'
const phone = (cls, body, cap) => `<figure><div class="phone ${cls}">${bar}<div class="screen">${body}</div><i class="nav"></i></div><figcaption>${cap}</figcaption></figure>`
const rows = ['ضصثقفغعهخحجچ', 'شسیبلاتنمکگ', 'ظطزرذدپو']
const sysKeys = `<div class="sys">${rows.map((r, i) => `<div>${i == 2 ? '<b class="w"></b>' : ''}${[...r].map(c => `<b>${c}</b>`).join('')}${i == 2 ? '<b class="w"></b>' : ''}</div>`).join('')}<div><b class="w">۱۲۳</b><b>،</b><b class="sp">فارسی</b><b>.</b><b class="w"></b></div></div>`
const chat = (typed, over, bottom = sysKeys) => `<div class="chat"><header>${ic('right', 22)}<i class="av">س</i><div><b>سارا</b><small>آنلاین</small></div></header><main><p class="in">سلام، جلسهٔ فردا ساعت چنده؟</p><p class="in">من هنوز فایل نهایی رو ندیدم</p></main><div class="field">${ic('clip', 22, 1.8)}<span>${typed || '<em>پیام</em>'}</span>${ic('send', 22, 1.8)}</div>${bottom}${over}</div>`
const SAID = 'سلام سارا، جلسه فردا ساعت ده است. فایل نهایی را هم'
const sw = on => `<i class="sw ${on ? 'on' : ''}"><u></u></i>`

const base = `
*{box-sizing:border-box;margin:0;padding:0}html{direction:rtl}
body{width:1720px;background:var(--board);color:var(--bt);font-family:Vazirmatn;font-size:16px;line-height:1.7;padding:56px 60px 60px;-webkit-font-smoothing:antialiased}
.head{display:flex;gap:40px;align-items:end;margin-bottom:36px}.head h1{font-size:46px;line-height:1.3;font-weight:800}.head p{font-size:21px;line-height:1.75;max-width:900px;padding-bottom:6px}
.row{display:flex;justify-content:space-between;margin-bottom:34px}.row:last-child{margin:0}
figure{display:flex;flex-direction:column;align-items:center;gap:12px}figcaption{font-size:19px;font-weight:500}
.phone{width:376px;height:780px;border-radius:44px;overflow:hidden;position:relative;display:flex;flex-direction:column;box-shadow:0 0 0 7px #1b1f1d,0 24px 50px -14px rgba(0,0,0,.45)}
.stat{height:40px;flex:none;display:flex;justify-content:space-between;align-items:center;padding:4px 26px 0;font-size:14px;direction:ltr;position:relative;z-index:2}.stat b{font-weight:600}
.screen{flex:1;min-height:0;position:relative;display:flex;flex-direction:column}.nav{position:absolute;bottom:8px;left:50%;width:120px;height:4px;margin-left:-60px;border-radius:4px;background:currentColor;opacity:.55}
.i{flex:none;display:block}
.chat{flex:1;display:flex;flex-direction:column;position:relative;font-family:Vazirmatn;--cb:#E7EAEE;--cf:#fff;--ct:#1b1d21;--cm:#646a73;--ck:#D3D7DD;--cy:#fff}
.dark .chat{--cb:#16181C;--cf:#25282E;--ct:#ECEEF2;--cm:#A0A6B0;--ck:#1F2227;--cy:#363A42}
.is-chat{background:#fff;color:#1b1d21}.is-chat.dark{background:#25282E;color:#ECEEF2}
.chat header{height:58px;display:flex;align-items:center;gap:10px;padding:0 14px;background:var(--cf);color:var(--ct);line-height:1.35}.chat header small{display:block;color:var(--cm);font-size:12px}.av{width:38px;height:38px;border-radius:50%;background:#8C95A3;color:#fff;font-style:normal;display:grid;place-items:center;font-weight:600}
.chat main{flex:1;background:var(--cb);padding:16px 14px;display:flex;flex-direction:column;gap:8px;align-items:flex-start;color:var(--ct)}.chat p{background:var(--cf);border-radius:16px;padding:8px 14px;max-width:270px;font-size:15px}
.field{background:var(--cf);min-height:54px;display:flex;align-items:center;gap:10px;padding:10px 14px;color:var(--cm)}.field span{flex:1;color:var(--ct);font-size:15.5px;line-height:1.65}.field em{font-style:normal;color:var(--cm)}.field u{text-decoration:none;border-left:2px solid var(--ct);margin-right:2px}
.sys{background:var(--ck);padding:8px 5px 30px;display:grid;gap:9px;direction:ltr;color:var(--ct)}.sys div{display:flex;gap:5px;justify-content:center;direction:rtl}.sys b{flex:1;height:44px;border-radius:7px;background:var(--cy);display:grid;place-items:center;font-weight:400;font-size:18px}.sys .w{flex:1.5;font-size:14px;opacity:.75}.sys .sp{flex:6;font-size:14px}
.fab{position:absolute;z-index:3;display:flex;align-items:center}
.win{width:560px;border-radius:12px;overflow:hidden;box-shadow:0 0 0 1px rgba(0,0,0,.16),0 24px 50px -14px rgba(0,0,0,.4)}.cap{height:38px;display:flex;align-items:center;justify-content:space-between;padding:0 14px 0 0;font-size:13px}.cap span{display:flex;gap:8px;align-items:center}.cap i{display:flex;direction:ltr}.cap svg{width:46px;height:12px}
.desk{width:560px;border-radius:12px;overflow:hidden;position:relative;height:196px;background:#fff;color:#1b1d21;box-shadow:0 0 0 1px rgba(0,0,0,.16),0 16px 34px -14px rgba(0,0,0,.35);padding:14px 20px;font-size:15px;font-family:Vazirmatn}.desk .tx{border:1px solid #c9ced6;border-radius:8px;padding:10px 14px;height:78px;font-size:16px}.desk .tx u{text-decoration:none;border-left:2px solid #1b1d21}.desk .fab{left:50%;transform:translateX(-50%);bottom:18px}
.wincol{display:flex;flex-direction:column;gap:24px}
.sw{flex:none;display:block;position:relative}.sw u{position:absolute;display:block}
`
const capbtn = '<i><svg viewBox="0 0 46 12"><path d="M18 6h10" stroke="currentColor" stroke-width="1.200"/></svg><svg viewBox="0 0 46 12"><path d="M18 1l10 10M28 1L18 11" stroke="currentColor" stroke-width="1.200"/></svg></i>'
const win = (cls, body) => `<div class="win ${cls}"><div class="cap"><span><img src="${APPICON}" width="18">می‌نویسم</span>${capbtn}</div>${body}</div>`
const desk = fab => `<div class="desk"><div class="tx">باید برنامه را update کنیم تا مشکل<u></u></div>${fab}</div>`
const page = (css, title, text, r1, r2) => `<!doctype html><html lang="fa" dir="rtl"><meta charset="utf-8"><title>${title}</title><link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Vazirmatn:wght@100..900&family=Playpen+Sans+Arabic:wght@100..800&family=Estedad:wght@100..900&family=Baloo+Bhaijaan+2:wght@400..800&family=Lalezar&display=block"><style>${base}${css}</style><div class="head"><h1>${title}</h1><p>${text}</p></div><div class="row">${r1.join('')}</div><div class="row">${r2.join('')}</div></html>`

// ================================================================ 1. یک خط
{
  const css = `:root{--board:#DDE4E0;--bt:#0E1512}
.a{--bg:#fff;--fg:#0E1512;--mut:#55635C;--soft:#EDF2EF;--rule:#DCE4DF;--grn:#137A42;--mid:#0E1512;background:var(--bg);color:var(--fg);font-family:Vazirmatn}
.a.dark{--bg:#0E1512;--fg:#F3F7F4;--mut:#A3B1A9;--soft:#1A2520;--rule:#26332C;--grn:#4CCB85;--mid:#fff}
.a .top{display:flex;align-items:center;gap:10px;padding:8px 24px 0;font-weight:700;font-size:17px}
.a h2{font-weight:300;font-size:34px;line-height:1.45;padding:30px 24px 0}
.a .path{position:relative;flex:1;margin-top:26px}.a .path>svg{position:absolute;right:14px;top:0}
.a .st{position:absolute;right:86px;left:24px}.a .st b{display:block;font-size:19px;font-weight:700;line-height:1.5}.a .st span{color:var(--mut);font-size:15px;display:block;line-height:1.75}.a .st.off b{color:var(--mut);font-weight:500}
.a .go{display:flex;align-items:center;justify-content:center;height:56px;border-radius:28px;background:var(--fg);color:var(--bg);font-weight:700;font-size:17px;margin-top:14px}.a .alt{height:48px;display:flex;align-items:center;font-size:15px;font-weight:600;color:var(--fg);text-decoration:underline;text-decoration-thickness:1px;text-underline-offset:7px;text-decoration-color:var(--mut)}
.a .priv{display:flex;gap:10px;align-items:center;padding:0 24px 40px;color:var(--mut);font-size:14px}
.a .try{padding:26px 24px 0}.a .try p{font-weight:300;font-size:27px;line-height:1.7;min-height:92px}.a .try p.ph{color:var(--mut)}
.a .talk{height:76px;border-radius:38px;background:#0E1512;color:#fff;display:flex;align-items:center;justify-content:center;gap:16px;margin-top:18px;font-weight:600;font-size:17px}.a.dark .talk{background:#1A2520}
.a .set{margin-top:22px;padding:0 24px}.a .set div{display:flex;align-items:center;gap:12px;min-height:56px;border-top:1px solid var(--rule);font-size:16px}.a .set span{flex:1;font-weight:500}.a .set small{color:var(--mut);font-size:15px}
.a .sw{width:46px;height:26px;border-radius:13px;background:#87958D}.a .sw u{width:20px;height:20px;top:3px;right:3px;border-radius:50%;background:#fff}.a .sw.on{background:#158347}.a .sw.on u{right:23px}
.af{height:44px;border-radius:22px;background:#0E1512;color:#fff;box-shadow:0 0 0 1px rgba(255,255,255,.2),0 4px 12px rgba(6,14,10,.38)}.af.idle{width:44px;justify-content:center}.af.rec{gap:12px;padding:0 15px 0 14px}
.a .kb{background:#0E1512;color:#fff;padding:14px 10px 34px;display:grid;gap:10px}.a .say{height:120px;border-radius:26px;background:#1A2520;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:10px;font-size:15px;color:#C9D5CE}.a .ks{display:flex;gap:7px}.a .ks b{flex:1;height:50px;border-radius:14px;background:#1A2520;display:grid;place-items:center;font-weight:500;font-size:17px}.a .ks .x{flex:2.400;font-size:15px}
.a.win .cap{background:var(--bg)}.a .wb{padding:14px 30px 26px}.a .wb .try{padding:0}.a .wb .try p{min-height:46px;font-size:25px}.a .wb .set{padding:0;margin-top:14px}.a .wb .set div{min-height:47px}.a .kbdk{direction:ltr;font-size:14px;border:1px solid var(--rule);border-radius:8px;padding:3px 12px}`
  const track = (mid, rest) => `<svg width="64" height="430" viewBox="0 0 64 430" fill="none" stroke-width="5" stroke-linecap="round"><path d="M42 40a13 13 0 1 0-13-13c0 8 6 13 13 13v66" stroke="#1FA35B"/><path d="M42 106v18a13 13 0 1 1-13 13c0-8 6-13 13-13" stroke="${mid}"/><path d="M42 150v176" stroke="${mid}"/><path d="M42 326v22a13 13 0 1 1-13 13c0-8 6-13 13-13" stroke="${rest}"/></svg>`
  const setup = c => phone('a ' + c, `<div class="top"><img src="${APPICON}" width="34">می‌نویسم</div><h2>حرف بزن،<br>همان‌جا نوشته می‌شود.</h2><div class="path">${track(c ? '#fff' : '#0E1512', c ? '#3A4941' : '#C2CEC7')}<div class="st" style="top:8px"><b>میکروفون</b><span style="color:var(--grn)">اجازه دادی</span></div><div class="st" style="top:118px"><b>دکمهٔ شناور</b><span>کنار کیبورد خودت، در هر برنامه‌ای که می‌نویسی.</span><div class="go">روشنش کن</div><div class="alt">به‌جایش کیبورد صوتی می‌خواهم</div></div><div class="st off" style="top:344px"><b>یک جمله امتحان کن</b></div></div><div class="priv">${ic('lock', 20)}اینترنت ندارد. صدایت از گوشی بیرون نمی‌رود.</div>`, c ? 'راه‌اندازی، تیره' : 'راه‌اندازی')
  const list = `<div><span>زبان</span><small>فارسی</small>${ic('left', 20)}</div><div><span>انگلیسی با حروف انگلیسی</span>${sw(1)}</div><div><span>کلمه‌های من</span><small>۱۲</small>${ic('left', 20)}</div>`
  const home = c => phone('a ' + c, `<div class="top"><img src="${APPICON}" width="34">می‌نویسم</div><div class="try"><p class="${c ? '' : 'ph'}">${c ? 'فردا ساعت ده جلسه داریم، deadline هم' : 'یک جمله بگو تا همین‌جا نوشته شود.'}</p><div class="talk">${c ? stop(18, 4, '#fff') + voice(226, 54, { n: 13, seed: 2, sw: 3.5 }) : voice(76, 30, { n: 5, sw: 3.5 }) + 'بزن و حرف بزن'}</div></div><div class="set">${list}<div><span>دکمهٔ شناور</span>${sw(1)}</div><div><span>کیبورد صوتی</span><small>خاموش</small>${ic('left', 20)}</div><div><span>مدل مخصوص فارسی</span>${sw(0)}</div>${c ? '' : `<div><span>درباره و مجوزها</span>${ic('left', 20)}</div>`}</div>`, c ? 'صفحهٔ اصلی، تیره، وقت حرف زدن' : 'صفحهٔ اصلی و تنظیمات')
  const idle = `<div class="fab af idle" style="right:8px;bottom:300px">${loopMark(30)}</div>`
  const rec = `<div class="fab af rec" style="right:8px;bottom:326px">${stop(12, 3, '#fff')}${voice(84, 30, { n: 7 })}</div>`
  BTN.push([idle, rec])
  const kb = `<div class="kb"><div class="say">${voice(300, 60, { n: 15, seed: 3, sw: 4 })}<span>گوش می‌دهم. برای پایان بزن.</span></div><div class="ks"><b>${ic('kbd')}</b><b>،</b><b class="x">فاصله</b><b>.</b><b>؟</b><b>${ic('back', 23)}</b><b>${ic('enter', 23)}</b></div></div>`
  const w = win('a', `<div class="wb"><div class="try"><p class="ph">یک جمله بگو تا همین‌جا نوشته شود.</p><div class="talk" style="height:60px;margin-top:10px">${voice(76, 28, { n: 5, sw: 3.5 })}بزن و حرف بزن</div></div><div class="set">${list}<div><span>میان‌بر</span><span class="kbdk" style="flex:none">Ctrl + Shift + Space</span></div><div><span>دکمه همیشه دیده شود</span>${sw(0)}</div><div><span>با روشن شدن ویندوز اجرا شود</span>${sw(1)}</div></div></div>`)
  fs.writeFileSync('1-line.html', page(css, '۱. یک خط', 'همان خط پیوستهٔ لوگو همه‌جاست: در دکمه، در موج صدا و در مسیر راه‌اندازی. بقیهٔ صفحه آرام و خلوت می‌ماند و رنگ فقط روی همین خط است.',
    [setup(''), home(''), phone('is-chat', chat('', idle), 'دکمهٔ شناور، آماده'), phone('is-chat dark', chat(SAID + '<u></u>', rec), 'دکمهٔ شناور، وقت حرف زدن')],
    [home('dark'), phone('is-chat dark a', chat(SAID + '<u></u>', '', kb), 'کیبورد صوتی'), `<figure><div class="wincol">${w}${desk(`<div class="fab af rec">${stop(12, 3, '#fff')}${voice(110, 30, { n: 9 })}</div>`)}</div><figcaption>ویندوز: تنظیمات و دکمه</figcaption></figure>`]))
}

// ================================================================ 2. دفتر مشق
{
  const css = `:root{--board:#C9D8EE;--bt:#14235C}
.b{--bg:#FCFDFF;--fg:#1A2140;--mut:#56608A;--rule:#D2E1F3;--mar:#EE8A8D;--ink:#1D3FBF;--on:#fff;--tint:#E6EDFF;--red:#CF3A3F;color:var(--fg);font-family:Vazirmatn;background:var(--bg)}
.b.dark{--bg:#121A33;--fg:#EDF1FF;--mut:#A9B4DA;--rule:#212D52;--mar:#8E444F;--ink:#9DB4FF;--on:#101A3D;--tint:#1F2B57;--red:#FF8A8A}
.b .pg{flex:1;position:relative;background:linear-gradient(var(--rule),var(--rule)) 0 31px/100% 1px repeat-y;background:repeating-linear-gradient(transparent 0 31px,var(--rule) 31px 32px);line-height:32px;font-size:16px}
.b .pg:before{z-index:1;content:"";position:absolute;top:0;bottom:0;right:62px;width:2px;background:var(--mar)}
.b .ln{padding:0 78px 0 22px;position:relative;min-height:32px}.b .ln>.m{position:absolute;right:0;width:62px;height:32px;display:grid;place-items:center;top:0;color:var(--ink)}
.b h2,.b .hand{font-family:"Playpen Sans Arabic";font-weight:600}.b h2{font-size:31px;line-height:64px;color:var(--ink);white-space:nowrap}.b h3{font-size:18px;font-weight:700;line-height:32px}.b .mu{color:var(--mut);font-size:15px}
.b .go{display:inline-flex;align-items:center;gap:10px;height:54px;padding:0 26px;margin:5px 0;border-radius:16px;background:var(--ink);color:var(--on);font-weight:700;font-size:17px}.b .alt{color:var(--ink);font-weight:600;font-size:15.500px}
.b .o{width:24px;height:24px;border-radius:50%;border:2px solid var(--mut)}.b .ok{color:var(--ink)}
.b .hand{color:var(--ink);font-size:21px;font-weight:500}.b .hand u{text-decoration:none;border-left:2px solid var(--ink);margin-right:3px}
.b .r{background:linear-gradient(var(--bg),var(--bg)) 0 0/100% 63px no-repeat;display:flex;align-items:center;gap:10px;height:64px;padding:0 78px 0 20px;position:relative}.b .r>.m{position:absolute;right:0;width:62px;height:64px;display:grid;place-items:center;color:var(--ink)}.b .r span{flex:1;font-weight:600;line-height:25px}.b .r small{color:var(--mut);font-size:14.500px;font-weight:400}.b .r span small{display:block;font-size:13.500px;line-height:21px}
.b .sw{width:46px;height:26px;border-radius:13px;border:2px solid var(--mut);background:var(--bg)}.b .sw u{width:14px;height:14px;top:4px;right:4px;border-radius:50%;background:var(--mut)}.b .sw.on{background:var(--ink);border-color:var(--ink)}.b .sw.on u{background:var(--on);right:22px;width:18px;height:18px;top:2px}
.bf{height:46px;border-radius:23px;background:#1D3FBF;color:#fff;box-shadow:0 0 0 2px #fff,0 5px 13px rgba(16,30,90,.4)}.bf.idle{width:46px;justify-content:center}
.bf.rec{width:266px;padding:0 5px 0 18px;border-radius:23px 23px 23px 23px;gap:10px;background:#FCFDFF;color:#1D3FBF;box-shadow:0 0 0 1px rgba(20,35,92,.18),0 6px 16px rgba(10,20,60,.4)}.bf.rec span{flex:1;white-space:nowrap;overflow:hidden;font-family:"Playpen Sans Arabic";font-weight:500;font-size:16px;line-height:30px;border-bottom:1px solid #C3D6EE}.bf .s{width:36px;height:36px;border-radius:50%;background:#CF3A3F;color:#fff;display:grid;place-items:center;flex:none}
.b .kb{background:var(--tint);padding:0 0 34px;color:var(--fg)}.b .kb .pg{height:128px;flex:none;padding-top:0}.b .ks{display:flex;gap:7px;padding:10px 10px 0}.b .ks b{flex:1;height:50px;border-radius:12px;background:var(--bg);display:grid;place-items:center;font-weight:500;font-size:17px;color:var(--fg)}.b .ks .x{flex:2.400;font-size:15px}.b .ks .big{flex:4.300;height:64px;background:var(--red);color:#fff;font-weight:700;font-size:17px;display:flex;align-items:center;justify-content:center;gap:12px;border-radius:18px}.b.dark .ks .big{color:#3A0A10}.b .ks .side{height:64px;border-radius:18px;flex:1.200}
.b.win{background:var(--bg)}.b .kbdk{direction:ltr;font-size:14px;color:var(--mut)}.b .top{display:flex;gap:10px;align-items:center;height:32px;font-weight:700}`
  const mk = n => `<i class="m">${n}</i>`
  const setup = phone('b', `<div class="pg"><div class="ln"><i class="m"><img src="${APPICON}" width="34"></i><b>می‌نویسم</b></div><div class="ln" style="height:32px"></div><div class="ln"><h2>تو بگو، من می‌نویسم</h2></div><div class="ln mu">سه کار کوچک، فقط همین یک بار.</div><div class="ln" style="height:32px"></div><div class="ln">${mk(ic('check', 28, 3))}<h3>میکروفون</h3><div class="mu">اجازه دادی.</div></div><div class="ln" style="height:32px"></div><div class="ln">${mk('<i class="o" style="border-color:var(--ink);border-width:3px"></i>')}<h3>دکمهٔ شناور</h3><div class="mu">کنار کیبورد خودت می‌آید، در هر برنامه‌ای که می‌نویسی.</div><div class="go">روشنش کن</div><div class="alt" style="margin-top:0">به‌جایش کیبورد صوتی می‌خواهم</div></div><div class="ln" style="height:32px"></div><div class="ln">${mk('<i class="o"></i>')}<h3 style="color:var(--mut)">یک جمله امتحان کن</h3></div><div class="ln" style="height:32px"></div><div class="ln mu">${mk(ic('lock', 22))}اینترنت ندارد. صدایت از گوشی بیرون نمی‌رود.</div></div>`, 'راه‌اندازی')
  const list = `<div class="r">${mk(ic('lang'))}<span>زبان</span><small>فارسی</small>${ic('left', 20)}</div><div class="r">${mk('<b style="font:700 19px Vazirmatn">En</b>')}<span>انگلیسی با حروف انگلیسی<small>مثل meeting و deadline</small></span>${sw(1)}</div><div class="r">${mk(ic('words'))}<span>کلمه‌های من</span><small>۱۲ کلمه</small>${ic('left', 20)}</div>`
  const home = c => phone('b ' + c, `<div class="pg"><div class="ln"><i class="m"><img src="${APPICON}" width="34"></i><b>می‌نویسم</b></div><div class="ln" style="height:32px"></div><div class="ln hand" style="height:96px">${c ? 'فردا ساعت ده جلسه داریم، deadline هم آخر هفته است<u></u>' : '<span style="color:var(--mut)">یک جمله بگو تا روی همین خط‌ها نوشته شود.</span>'}</div><div class="ln" style="height:64px"><div class="go" style="${c ? 'background:var(--red);color:#3A0A10' : ''}">${c ? stop(14, 3) + 'تمام' : ic('mic', 24, 2.200) + 'بزن و حرف بزن'}</div></div><div class="ln" style="height:32px"></div>${list}<div class="r">${mk(ic('btn'))}<span>دکمهٔ شناور</span>${sw(1)}</div><div class="r">${mk(ic('kbd'))}<span>کیبورد صوتی</span><small>خاموش</small>${ic('left', 20)}</div>${`<div class="r">${mk(ic('gear'))}<span>مدل مخصوص فارسی</span>${sw(0)}</div><div class="r">${mk(ic('info'))}<span>درباره و مجوزها</span>${ic('left', 20)}</div>`}</div>`, c ? 'صفحهٔ اصلی، تیره، وقت حرف زدن' : 'صفحهٔ اصلی و تنظیمات')
  const idle = `<div class="fab bf idle" style="right:9px;bottom:300px">${ic('scrib', 28, 2)}</div>`
  const rec = (st) => `<div class="fab bf rec" style="${st}"><i class="s">${stop(12, 3, '#fff')}</i><span>…فایل نهایی را هم</span></div>`
  BTN.push([idle, rec(''), ])
  const kb = `<div class="kb"><div class="pg"><div class="ln" style="height:32px"></div><div class="ln hand">سلام سارا، جلسه فردا ساعت ده است. فایل نهایی را هم<u></u></div></div><div class="ks"><b class="side">${ic('kbd')}</b><b class="big">${stop(16, 4)}تمام</b><b class="side">${ic('back', 23)}</b></div><div class="ks"><b>،</b><b>.</b><b class="x">فاصله</b><b>؟</b><b>${ic('enter', 23)}</b></div></div>`
  const w = win('b', `<div class="pg" style="padding-bottom:0;height:609px"><div class="ln" style="height:32px"></div><div class="ln hand" style="height:64px"><span style="color:var(--mut)">یک جمله بگو تا روی همین خط‌ها نوشته شود.</span></div><div class="ln" style="height:64px"><div class="go">${ic('mic', 24, 2.200)}بزن و حرف بزن</div></div><div class="ln" style="height:32px"></div>${list}<div class="r">${mk(ic('key'))}<span>میان‌بر</span><b class="kbdk">Ctrl + Shift + Space</b></div><div class="r">${mk(ic('btn'))}<span>دکمه همیشه دیده شود</span>${sw(0)}</div><div class="r">${mk(ic('check'))}<span>با روشن شدن ویندوز اجرا شود</span>${sw(1)}</div></div>`)
  fs.writeFileSync('2-notebook.html', page(css, '۲. دفتر مشق', 'صفحه‌ها مثل دفتر مدرسه خط دارند و هر چه می‌گویی با خودکار آبی روی خط‌ها نوشته می‌شود. دکمهٔ شناور موقع حرف زدن، آخرین کلمه‌ها را هم نشان می‌دهد.',
    [setup, home(''), phone('is-chat', chat('', idle), 'دکمهٔ شناور، آماده'), phone('is-chat dark', chat(SAID + '<u></u>', rec('right:9px;bottom:326px')), 'دکمهٔ شناور، وقت حرف زدن')],
    [home('dark'), phone('is-chat b', chat(SAID + '<u></u>', '', kb), 'کیبورد صوتی'), `<figure><div class="wincol">${w}${desk(rec(''))}</div><figcaption>ویندوز: تنظیمات و دکمه</figcaption></figure>`]))
}

// ================================================================ 3. پررنگ
{
  const css = `:root{--board:#BFE6C8;--bt:#05331A}
.c{--bg:#EFF8EE;--fg:#121E15;--mut:#445248;--card:#fff;--pri:#0F6A37;--on:#fff;--pc:#A9F0BB;--opc:#00391A;--sc:#D2EAD5;--red:#C4302E;--rc:#FFDAD6;--orc:#5C0A0D;background:var(--bg);color:var(--fg);font-family:Estedad,Vazirmatn}
.c.dark{--bg:#0D1510;--fg:#E3EDE3;--mut:#B2C2B5;--card:#1B261E;--pri:#86DB9D;--on:#00391A;--pc:#0B5A2E;--opc:#B9F7C8;--sc:#28382C;--red:#FFB3AD;--rc:#8C1A1C;--orc:#FFDAD6}
.c h2{font-weight:900;font-size:39px;line-height:1.35;padding:18px 22px 0}.c .sub{padding:6px 22px 0;font-size:16px;color:var(--mut)}
.c .steps{padding:20px 14px 0;display:grid;gap:4px}.c .steps>div{background:var(--card);border-radius:8px;padding:16px 18px;display:flex;align-items:center;gap:14px;font-size:17px;font-weight:700}.c .steps>div:first-child{border-radius:28px 28px 8px 8px}.c .steps>div:last-child{border-radius:8px 8px 28px 28px}
.c .steps .now{display:block;background:var(--pc);color:var(--opc);border-radius:28px!important;padding:22px 20px 14px;margin:4px 0}.c .now h3{font-size:25px;font-weight:900;line-height:1.5}.c .now p{font-size:16px;font-weight:500;line-height:1.7;margin-bottom:14px}
.c .go{height:64px;border-radius:32px;background:var(--pri);color:var(--on);display:flex;align-items:center;justify-content:center;gap:10px;font-weight:800;font-size:19px}.c .alt{height:52px;display:grid;place-items:center;font-weight:700;font-size:15.500px}
.c .bdg{position:relative;width:40px;height:40px;display:grid;place-items:center;flex:none}.c .bdg>*{position:relative}.c .bdg>svg:first-child{position:absolute}
.c .priv{display:flex;gap:10px;align-items:center;padding:18px 26px 0;color:var(--mut);font-size:14.500px}
.c .hero{position:relative;height:290px;display:grid;place-items:center}.c .ck{position:relative;display:grid;place-items:center}.c .ck>*{position:relative}.c .ck>svg:first-child{position:absolute!important}.c .ck .lb{display:grid;justify-items:center;gap:4px;font-weight:900;font-size:21px}
.c .said{padding:4px 26px 14px;font-size:24px;font-weight:700;line-height:1.7;min-height:100px}.c .said u{text-decoration:none;border-left:3px solid var(--pri);margin-right:4px}.c .grp{display:flex;gap:4px;padding:0 14px}.c .grp b{flex:1;height:52px;display:grid;place-items:center;background:var(--sc);border-radius:10px;font-size:16.500px;font-weight:700}.c .grp b:first-child{border-radius:26px 10px 10px 26px;border-radius:10px 26px 26px 10px}.c .grp b:last-child{border-radius:26px 10px 10px 26px}.c .grp .on{background:var(--pri);color:var(--on);border-radius:26px!important}
.c .l{padding:12px 14px 0;display:grid;gap:3px}.c .l div{min-height:62px;background:var(--card);border-radius:6px;display:flex;align-items:center;gap:14px;padding:8px 18px;font-size:16.500px}.c .l div:first-child{border-radius:24px 24px 6px 6px}.c .l div:last-child{border-radius:6px 6px 24px 24px}.c .l span{flex:1;font-weight:700;line-height:1.500}.c .l small{color:var(--mut);font-size:14.500px;font-weight:500}.c .l .i{color:var(--pri)}
.c .sw{width:54px;height:32px;border-radius:16px;border:2px solid var(--mut)}.c .sw u{width:16px;height:16px;right:6px;top:6px;border-radius:50%;background:var(--mut)}.c .sw.on{background:var(--pri);border-color:var(--pri)}.c .sw.on u{width:24px;height:24px;top:2px;right:24px;background:var(--on)}
.cf{width:50px;height:50px;justify-content:center;color:#fff;filter:drop-shadow(0 4px 6px rgba(0,40,18,.4))}.cf>*{position:relative}.cf>svg:first-child{position:absolute!important}
.c .kb{background:var(--bg);padding:8px 10px 34px;color:var(--fg)}.c .mid{display:flex;align-items:center;justify-content:space-between;height:172px;padding:0 4px}.c .mid>b{width:78px;height:64px;border-radius:32px;background:var(--sc);display:grid;place-items:center}.c .ks{display:flex;gap:6px}.c .ks b{flex:1;height:52px;border-radius:26px;background:var(--card);display:grid;place-items:center;font-size:18px;font-weight:700}.c .ks .x{flex:2.800;font-size:15.500px}
.c .wb{padding:8px 14px 20px}.c .wh{display:flex;align-items:center;gap:22px;padding:4px 18px 16px}.c .wh h2{padding:0;font-size:29px}.c .wh .sub{padding:0}.c .kbdk{direction:ltr;font-size:14.500px;font-weight:600;background:var(--sc);border-radius:8px;padding:4px 12px}.c .wb .l div{min-height:54px}`
  const ck = (s, fill, inner, o) => `<div class="ck" style="width:${s}px;height:${s}px">${cookie(s, fill, o)}${inner}</div>`
  const setup = phone('c', `<h2>حرف بزن،<br>من می‌نویسم</h2><div class="steps"><div><i class="bdg" style="color:var(--on)">${cookie(40, 'var(--pri)', { n: 8, depth: .09 })}${ic('check', 22, 3)}</i>میکروفون آماده است</div><div class="now"><h3>دکمهٔ شناور را روشن کن</h3><p>کنار کیبورد خودت می‌آید، در هر برنامه‌ای که می‌نویسی.</p><div class="go">روشنش کن</div><div class="alt">به‌جایش کیبورد صوتی</div></div><div style="color:var(--mut)"><i class="bdg">${cookie(40, 'var(--sc)', { n: 8, depth: .09 })}${ic('mic', 22)}</i>یک جمله امتحان کن</div></div><div class="priv">${ic('lock', 22)}اینترنت ندارد. صدایت از گوشی بیرون نمی‌رود.</div>`, 'راه‌اندازی')
  const list = `<div>${ic('words')}<span>کلمه‌های من</span><small>۱۲ کلمه</small>${ic('left', 20)}</div><div>${ic('btn')}<span>دکمهٔ شناور</span>${sw(1)}</div><div>${ic('kbd')}<span>کیبورد صوتی</span><small>خاموش</small>${ic('left', 20)}</div>`
  const eng = `<div>${ic('lang')}<span>انگلیسی با حروف انگلیسی</span>${sw(1)}</div>`
  const home = c => phone('c ' + c, `<div class="hero">${c ? `<div style="position:absolute;inset:0;display:grid;place-items:center">${ck(284, 'var(--rc)', '<i></i>', { rot: .13, depth: .06 })}</div>` : ''}${ck(c ? 206 : 236, c ? 'var(--red)' : 'var(--pri)', `<div class="lb" style="color:${c ? '#5C0A0D' : 'var(--on)'}">${c ? stop(48, 12) : ic('mic', 74, 1.800)}<span>${c ? 'تمام' : 'بزن و بگو'}</span></div>`, { rot: c ? .1 : 0 })}</div>${c ? '<div class="said">فردا ساعت ده جلسه داریم، deadline هم آخر هفته است<u></u></div><div class="l">' : `<div class="grp"><b class="on">فارسی</b><b>انگلیسی</b></div><div class="l">${eng}`}${list}<div>${ic('info')}<span>درباره و مجوزها</span>${ic('left', 20)}</div></div>`, c ? 'صفحهٔ اصلی، تیره، وقت حرف زدن' : 'صفحهٔ اصلی و تنظیمات')
  const fidle = st => `<div class="fab cf" style="${st}">${cookie(50, '#0F6A37', { n: 9, depth: .055 })}${ic('mic', 25, 2.200)}</div>`
  const frec = st => `<div class="fab cf" style="${st}">${cookie(74, 'rgba(255,120,112,.42)', { n: 9, depth: .07, rot: .2 }).replace('inset:0', 'left:-12px;top:-12px')}<div style="position:absolute!important;inset:0">${cookie(50, '#C4302E', { n: 9, depth: .055, rot: .3 })}</div>${stop(16, 4, '#fff')}</div>`
  BTN.push([fidle(''), frec('')])
  const kb = `<div class="kb"><div class="mid"><b>${ic('kbd', 28)}</b><div style="position:relative;display:grid;place-items:center"><div style="position:absolute">${ck(164, 'var(--rc)', '<i></i>', { rot: .2, depth: .06 })}</div>${ck(120, 'var(--red)', `<div style="color:#5C0A0D">${stop(36, 9)}</div>`)}</div><b>${ic('back', 28)}</b></div><div class="ks"><b>،</b><b>.</b><b class="x">فاصله</b><b>؟</b><b>${ic('enter', 24)}</b></div></div>`
  const w = win('c', `<div class="wb"><div class="wh">${ck(112, 'var(--pri)', `<div style="color:var(--on)">${ic('mic', 46, 1.900)}</div>`)}<div><h2>بزن و بگو</h2><div class="sub">یک جمله امتحان کن.</div></div></div><div class="grp"><b class="on">فارسی</b><b>انگلیسی</b></div><div class="l">${eng}<div>${ic('words')}<span>کلمه‌های من</span><small>۱۲ کلمه</small>${ic('left', 20)}</div><div>${ic('key')}<span>میان‌بر</span><small class="kbdk">Ctrl + Shift + Space</small></div><div>${ic('btn')}<span>دکمه همیشه دیده شود</span>${sw(0)}</div><div>${ic('check')}<span>با روشن شدن ویندوز اجرا شود</span>${sw(1)}</div></div></div>`)
  fs.writeFileSync('3-bold.html', page(css, '۳. پررنگ', 'سبک تازهٔ اندروید: یک دکمهٔ خیلی بزرگ، نوشته‌های درشت و رنگ سبز. دکمهٔ شناور موقع حرف زدن پهن نمی‌شود؛ قرمز می‌شود و لبه‌هایش با صدا تکان می‌خورد.',
    [setup, home(''), phone('is-chat', chat('', fidle('right:9px;bottom:300px')), 'دکمهٔ شناور، آماده'), phone('is-chat dark', chat(SAID + '<u></u>', frec('right:20px;bottom:342px')), 'دکمهٔ شناور، وقت حرف زدن')],
    [home('dark'), phone('is-chat dark c', chat(SAID + '<u></u>', '', kb), 'کیبورد صوتی'), `<figure><div class="wincol">${w}${desk(frec('bottom:22px;margin-left:0'))}</div><figcaption>ویندوز: تنظیمات و دکمه</figcaption></figure>`]))
}

// ================================================================ the three buttons side by side
{
  const src = ['1-line.html', '2-notebook.html', '3-bold.html'].map(f => fs.readFileSync(f, 'utf8').match(/<style>([^]*?)<\/style>/)[1])
  const only = src.map((c, i) => c.split('\n').filter(l => new RegExp('^\\.' + 'abc'[i] + 'f[.{]').test(l)).join('\n')).join('\n')
  const strip = h => h.replace(/style="(right|bottom|)[^"]*"/, '')
  const names = [['۱. یک خط', 'خود لوگو؛ موقع حرف زدن موج صدا'], ['۲. دفتر مشق', 'میکروفون؛ موقع حرف زدن آخرین کلمه‌ها'], ['۳. پررنگ', 'میکروفون؛ موقع حرف زدن قرمز و در حال تکان']]
  const cell = (h, z) => `<div class="z" style="zoom:${z}">${strip(h)}</div>`
  const col = BTN.map((b, i) => `<section><h2>${names[i][0]}</h2><p>${names[i][1]}</p>${['lt', 'dk'].map(t => `<div class="${t}"><div class="big">${cell(b[0], 2)}</div><div class="big">${cell(b[1], 1.7)}</div></div>`).join('')}</section>`).join('')
  fs.writeFileSync('4-buttons.html', page(only + `:root{--board:#fff;--bt:#15171a}section{width:510px}section h2{font-size:30px;line-height:1.5}section p{font-size:18px;margin-bottom:16px}.z .fab{position:relative}.lt,.dk{border-radius:24px;margin-bottom:18px;padding:34px 10px;display:grid;gap:40px;justify-items:center}.lt{background:#E7EAEE}.dk{background:#1C1F24}.big{height:112px;display:grid;place-items:center}`, 'دکمهٔ شناور، از نزدیک', 'در هر رنگ، بالا دکمهٔ آماده است و پایین دکمه وقت حرف زدن. اینجا بزرگ‌تر از اندازهٔ واقعی‌اند.', [col], []))
}

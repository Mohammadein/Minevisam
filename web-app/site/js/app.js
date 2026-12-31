import { English } from './english.js'
import { S, save, said } from './store.js'
import { pic, $, $$, tr, num, percent, esc, plain, copy, told, offer, paper, calm, glide, melt, GO, DOWN, BACK, COPY, CLOSE, EDIT, LOCK, TURN, STAR } from './common.js'
import { E, watch, fetched, quit, take, tell, how, loading, old, megabytes } from './brain.js'
import * as Files from './files.js'
import { Line, Voice } from './line.js'
import { Mic } from './mic.js'
import * as Help from './help.js'
import * as Often from './often.js'
import * as Ways from './ways.js'
import { Translation, parts, megabytes as more } from './translate.js'

const root = document.documentElement, VERSION = '1.2'
const phone = navigator.userAgentData?.mobile ?? /Android|iPhone|iPad|Mobile/.test(navigator.userAgent)
// only Chrome, Edge and their relatives give the sound of a tab, and only on computers
const canTab = !phone && !!navigator.mediaDevices?.getDisplayMedia && !!window.chrome

// ------------------------------------------------ one recording
/** phase: idle, get (the engine is downloading for it), ask (the browser asks for the microphone), rec, busy (the last words are coming). from: mic, tab. */
const D = { phase: 'idle', from: '', id: 0, base: '', final: '', part: '' }
const voice = new Voice(), line = new Line($('#talk'), voice), text = $('#said'), sheet = $('#paper')
const mic = new Mic($('#mic'), () => D.phase == 'idle' && !Files.busy())
let message = '', sound = null, lastWord = 0, clock = 0, awake = null

/** What was there before, then what is said now. */
const full = () => { const t = plain(D.final + D.part).trimStart(); return D.base + (D.base && t && !/^\n/.test(t) && !/\n$/.test(D.base) ? ' ' : '') + t }
const written = () => text.hidden ? '' : text.innerText.replace(/\u00a0/g, ' ').replace(/\n+$/, '')
const put = t => { text.textContent = t; text.hidden = !t }

function heard(m) {
  if (m.t == 'done') return done(m)
  const before = D.final + D.part
  D.final = D.final.slice(0, D.final.length - m.b) + m.c
  D.part = m.p
  if (before != D.final + D.part) { lastWord = performance.now(); paint() }
}
function done(m) {
  const t = plain(D.final + (m.error ? D.part : '')).trim()
  D.final = t; D.part = ''
  // too much for this device: from now on with less work
  if (m.load > .6 && !S.slow) { S.slow = true; save() }
  close()
  D.phase = 'idle'
  put(full())
  const kept = t && S.history && said.add(t)
  note(m.error ? t ? tr('وسط کار یه مشکلی پیش اومد. متن تا همین‌جا مونده.', 'Something went wrong on the way. The text so far is here.') : tr('یه مشکلی پیش اومد. دوباره امتحان کن.', 'Something went wrong. Try again.')
    : t ? '' : tr('چیزی نشنیدم. دوباره بزن.', 'I heard nothing. Tap again.'))
  show()
  if (t && S.translate) Promise.resolve(kept).then(() => D.phase == 'idle' && turn())
}
function stop() {
  if (D.phase == 'get') return quit()
  if (D.phase != 'rec') return
  D.phase = 'busy'
  voice.stop()
  sound.node.port.postMessage(0) // its last piece, then the end
  show()
}
function close() {
  clearInterval(clock)
  sound?.stream.getTracks().forEach(t => t.stop())
  sound?.ctx.close().catch(() => {})
  sound = null
  awake?.release().catch(() => {})
  awake = null
}

async function listen(from) {
  if (D.phase != 'idle') return
  document.body.classList.remove('first')
  if (!E.able) return note(old())
  if (Files.busy()) return note(tr('اول باید کار فایل‌ها تموم بشه.', 'The files have to finish first.'))
  if (E.state == 'no' || E.state == 'get') {
    D.phase = 'get'
    note('')
    show()
    const ok = await fetched()
    D.phase = 'idle'
    note(!ok ? E.able ? E.why : old() : from == 'mic' ? tr('آماده‌ام. بزن و حرف بزن.', 'Ready. Tap and speak.') : tr('آماده‌ام. دوباره «صدای یه تب مرورگر» رو بزن.', 'Ready. Choose “The sound of a browser tab” again.'))
    return show()
  }
  if (from == 'mic' && !navigator.mediaDevices?.getUserMedia) return note(isSecureContext ? tr('این مرورگر میکروفون رو به سایت‌ها نمی‌ده.', 'This browser does not give websites the microphone.')
    : tr('میکروفون فقط با آدرس امن (https) کار می‌کنه. ولی فایل رو همین‌جا می‌تونی به متن تبدیل کنی.', 'The microphone works only over https. Files can be turned into text here.'))
  // the browser wants this to begin with the tap itself
  const ctx = new AudioContext()
  D.phase = 'ask'
  let stream
  try {
    stream = from == 'mic' ? await navigator.mediaDevices.getUserMedia({ audio: { channelCount: 1, echoCancellation: false, noiseSuppression: true, autoGainControl: true } })
      : await navigator.mediaDevices.getDisplayMedia({ video: { frameRate: 1, width: 320 }, audio: { echoCancellation: false, noiseSuppression: false, autoGainControl: false, suppressLocalAudioPlayback: false }, selfBrowserSurface: 'exclude', systemAudio: 'include', surfaceSwitching: 'include' })
    if (!stream.getAudioTracks().length) throw new Error('no sound')
    await ctx.audioWorklet.addModule(new URL('capture.js', import.meta.url))
    await ctx.resume()
  } catch (e) {
    stream?.getTracks().forEach(t => t.stop())
    ctx.close().catch(() => {})
    D.phase = 'idle'
    if (from == 'tab') note(e.message == 'no sound' ? tr('صداش نیومد. دوباره بزن، یه تب رو انتخاب کن و اشتراک صداش رو هم روشن کن.', 'It came without sound. Try again: pick a tab and turn on sharing its audio, too.') : '')
    else note(e.name == 'NotAllowedError' ? tr('اجازه‌ی میکروفون رو ندارم. از نشان کنار آدرس سایت روشنش کن و دوباره بزن.', 'The microphone is not allowed. Turn it on from the icon beside the address, then tap again.')
      : e.name == 'NotFoundError' ? tr('میکروفونی پیدا نکردم. یکی وصل کن و دوباره بزن.', 'No microphone found. Connect one and tap again.')
        : tr('میکروفون در دسترس نیست. شاید یه برنامه‌ی دیگه داره ازش استفاده می‌کنه.', 'The microphone is not available. Another app may be using it.'))
    return show()
  }
  Object.assign(D, { phase: 'rec', from, base: written().trimEnd(), final: '', part: '' })
  text.contentEditable = 'false'
  turned(null)
  message = ''
  follow = true
  lastWord = performance.now()
  paint()
  const node = new AudioWorkletNode(ctx, 'capture', { numberOfOutputs: 0 })
  sound = { ctx, stream, node, src: ctx.createMediaStreamSource(new MediaStream(stream.getAudioTracks())) }
  voice.start()
  const me = D.id = take('listen', { set: how(from == 'tab'), rate: ctx.sampleRate }, heard)
  node.port.onmessage = ({ data: x }) => { if (!x) return tell('stop', { id: me }); voice.hear(x, ctx.sampleRate); tell('pcm', { id: me, x }, [x.buffer]) }
  sound.src.connect(node)
  for (const t of stream.getTracks()) t.onended = () => { if (D.id == me) stop() }
  navigator.wakeLock?.request('screen').then(w => D.id == me && D.phase == 'rec' ? awake = w : w.release()).catch(() => {})
  clock = setInterval(() => { if (performance.now() - lastWord > (from == 'tab' ? 300 : S.silence) * 1000) stop() }, 1000)
  show()
}

// ------------------------------------------------ the text on the page
let follow = true, fin, neu
function paint() {
  const t = full(), sure = (D.base + (D.base && D.final && !/\n$/.test(D.base) ? ' ' : '') + plain(D.final).trimStart()).trimEnd()
  if (!fin?.isConnected) { text.innerHTML = '<span></span><span class="new"></span><i class="car"></i>'; [fin, neu] = text.children }
  // what is settled, and after it what may still change
  const k = t.startsWith(sure) ? sure.length : D.base.length
  if (fin.textContent != t.slice(0, k)) fin.textContent = t.slice(0, k)
  fresh(t.slice(k))
  long(t)
  if (follow) { const over = text.lastChild.getBoundingClientRect().bottom - ($('#bar').getBoundingClientRect().top - 24); if (over > 0) sheet.scrollBy({ top: over, behavior: calm.matches ? 'instant' : 'smooth' }) }
}
/** What may still change, word by word: only a word that was not there yet appears softly. */
function fresh(t) {
  let at = neu.firstChild
  for (const w of t.match(/\s*\S+|\s+$/g) || []) {
    let s = at
    while (s && s.textContent != w) s = s.nextSibling
    // a word that stays is not touched: moving it would begin its appearing anew
    if (s) { while (at != s) { const x = at; at = at.nextSibling; x.remove() } at = s.nextSibling } else neu.insertBefore(Object.assign(document.createElement('span'), { textContent: w }), at)
  }
  while (at) { const x = at; at = at.nextSibling; x.remove() }
}

// ------------------------------------------------ its translation
let other = null
/** Puts a translation under the text; null: takes it away. */
function turned(t) {
  if (other != t) other?.stop()
  other = t
  $('#other').replaceChildren(...t ? [t.el] : [])
}
function turn() {
  const t = written()
  if (!t) return
  if (other?.state != 'bad') turned(new Translation(t, '', o => {
    if (o.done && S.history) said.translated(o.text, o.translation)
    if (o == other && !o.state) turned(null)
    show()
  }))
  other.start()
  show()
  // it stands under the text, which may be longer than the window
  const el = other?.el, y = el && el.getBoundingClientRect().top
  if (el && y > $('#bar').getBoundingClientRect().top - 90) sheet.scrollBy({ top: y - sheet.getBoundingClientRect().top - sheet.clientHeight * .3, behavior: calm.matches ? 'instant' : 'smooth' })
}
const long = t => text.classList.toggle('long', t.length > 260)
// whoever scrolls back to read is left alone, until the end is in sight again
let still = 0
for (const e of ['wheel', 'touchmove']) addEventListener(e, () => { follow = false; clearTimeout(still); still = setTimeout(() => { follow = !text.lastElementChild || text.lastElementChild.getBoundingClientRect().top < sheet.getBoundingClientRect().bottom }, 400) }, { passive: true })

function note(t) { message = t; status() }
function status() {
  const el = $('#status'), p = D.phase
  // numbers that run are not read out one by one
  el.setAttribute('aria-live', p == 'get' ? 'off' : 'polite')
  el.classList.toggle('bad', !!message)
  const t = message || (p == 'get' ? loading() : p == 'busy' ? tr('یه لحظه…', 'One moment…')
    : p == 'rec' ? D.from == 'tab' ? tr('دارم صدای تب رو می‌نویسم. تموم شد، بزن.', 'Writing the sound of the tab. Tap to finish.') : tr('گوش می‌دم. حرفت تموم شد، بزن.', 'Listening. Tap to finish.')
      : E.state == 'no' ? tr(`بار اول حدود ${megabytes()} مگابایت دانلود می‌شه. صدات از این دستگاه بیرون نمی‌ره.`, `The first time downloads about ${megabytes()} MB. Your voice stays on this device.`)
        : tr('صدات از این دستگاه بیرون نمی‌ره.', 'Your voice never leaves this device.'))
  const h = (message || p != 'idle' ? '' : LOCK) + `<span>${esc(t)}</span>`
  if (el.dataset.h != h) { el.dataset.h = h; el.innerHTML = h; el.classList.toggle('runs', p == 'get') }
}

/** Everything that depends on what is going on. */
function show() {
  const p = D.phase, going = p == 'rec' || p == 'busy', t = going ? full() : written()
  const edit = !going && !!t, look = () => {
    $('#hero').hidden = going || !!t
    text.hidden = !going && !t
    sheet.hidden = text.hidden
    // with a page they are simply there; after speaking they come one by one
    if ($('#acts').hidden && edit) $('#acts').classList.toggle('come', document.body.dataset.page == 'home' && !$('#home').classList.contains('enter'))
    $('#acts').hidden = !edit
    $('#more').hidden = going
    $('#hello').hidden = S.helped || !!t || Often.count() > 0
    $('[data-do=turn]').hidden = !!other && other.state != 'bad'
    text.classList.toggle('over', !!other)
    if (!going) long(t)
  }
  // what stands below makes room, and does not jump
  const how = [going || !!t, edit, !!other].join()
  if (page() == 'home' && show.how != how) glide(() => [['bar', $('#bar')], ['more', $('#more')], ['rows', innerWidth < 900 ? $('#rows') : null]], look); else look()
  show.how = how
  // between two recordings the text can be put right by hand
  if (edit != text.isContentEditable) { if (edit) { try { text.contentEditable = 'plaintext-only' } catch { text.contentEditable = 'true' } } else text.contentEditable = 'false' }
  line.set({ get: 'way', rec: 'live', busy: 'busy' }[p] || 'rest', E.way)
  $('#talk').setAttribute('aria-label', p == 'rec' ? tr('تمام', 'Finish') : p == 'busy' ? tr('یه لحظه', 'One moment') : p == 'get' ? tr('توقف دانلود', 'Stop the download') : tr('بزن روش و حرف بزن', 'Tap it and speak'))
  $('[data-way=tab]')?.setAttribute('aria-disabled', p != 'idle')
  other?.paint()
  status()
}
text.oninput = () => { if (other && written() != other.text) { turned(null); show() } if (!written()) { put(''); show() } }
$('#talk').onclick = () => D.phase == 'idle' ? listen('mic') : stop()
watch(show)

$('#acts').onclick = async e => {
  const b = e.target.closest('button'), k = b?.dataset.do, t = written()
  if (!b || D.phase != 'idle') return
  if (k == 'copy') { await copy(t); told(b, tr('کپی شد', 'Copied')) }
  else if (k == 'turn') turn()
  else if (k == 'clear') { const o = other?.done ? other : null; turned(null); put(''); note(''); show(); offer(tr('پاک شد', 'Cleared'), tr('برش گردون', 'Undo'), () => { if (D.phase != 'idle') return; const now = written(); put(t + (now && ' ' + now)); turned(now ? null : o); go(''); show() }) }
  else paper(k, parts('', t, other), b)
}
/** A text from elsewhere, to go on with here. */
function edit(t, y = '') {
  if (D.phase != 'idle') return
  const was = written()
  put(t); turned(y ? new Translation(t, y) : null); note(''); go(''); show()
  if (was && was != t) offer(tr('متن قبلی رفت کنار', 'The text before it was put away'), tr('برش گردون', 'Undo'), () => { if (D.phase == 'idle') { put(was); turned(null); show() } })
}
Files.onEdit(edit)

// ------------------------------------------------ rows and pages
const OF = { lang: 'speech', theme: 'look', silence: 'timer', lines: 'newline', playful: 'animation' } // options whose icon has another name
const row = {
  go: (k, t, v = '', s = '') => `<a class="row" href="#${k}">${pic(k)}<b>${t}${s && `<small>${s}</small>`}</b><em>${v}</em>${GO}</a>`,
  sw: (k, t, s = '', on = S[k]) => `<button class="row" role="switch" aria-checked="${!!on}" data-sw="${k}">${pic(k == 'history' ? 'keep' : OF[k] || k)}<b>${t}${s && `<small>${s}</small>`}</b><i class="sw"></i></button>`,
  pick: (k, t, all, s = '') => `<label class="row">${pic(OF[k] || k)}<b>${t}${s && `<small>${s}</small>`}</b><select data-pick="${k}">${all.map(([v, n]) => `<option value="${v}"${String(S[k]) == String(v) ? ' selected' : ''}>${n}</option>`).join('')}</select>${DOWN}</label>`,
}
const speech = () => row.pick('lang', tr('<span>زبان</span> گفتار', '<span>Speech</span> language'), [['fa', tr('فارسی', 'Persian')], ['en', tr('انگلیسی', 'English')]])
const title = t => `<div class="title"><a class="back" href="#" aria-label="${tr('برگشت', 'Back')}">${BACK}</a><h2 tabindex="-1">${t}</h2></div>`

const PAGES = {
  files: () => title(tr('فایل به متن', 'Files to text')) + `<p>${tr('ویس، ضبط جلسه، پادکست یا ویدیو رو بده، متنش رو بگیر. چند تا هم می‌تونی با هم بدی؛ هم‌زمان می‌نویسمشون.', 'Give a voice message, a meeting, a podcast or a video, and get its text. Give several, and they are written at the same time.')}</p>
    <div class="give"><button class="go" id="choose">${pic('folder')}${tr('فایل‌ها رو انتخاب کن', 'Choose files')}</button><p class="drag">${tr('یا بکششون روی صفحه و ول کن.', 'Or drag them onto the page.')}</p></div><div class="only">${speech()}</div><div id="ftop"></div><ul id="fl"></ul><div id="fall"></div>`,
  words: () => title(tr('کلمه‌های من', 'My words')) + `<p>${tr('اگه یه کلمه رو درست نمی‌نویسم، اینجا بهم بگو درستش چیه.', 'If I do not write a word as you want it, tell me here what it should be.')}</p>
    <form id="wf"><label>${tr('من چی می‌نویسم', 'What I write')}<input id="w1" dir="rtl" required placeholder="فیگما" autocomplete="off"></label><label>${tr('باید چی باشه', 'What it should be')}<input id="w2" dir="auto" required placeholder="Figma" autocomplete="off"></label><button class="go">${pic('add')}${tr('اضافه کن', 'Add')}</button></form>
    <ul>${S.words.map(([a, b], i) => `<li class="word"><b><bdi>${esc(b)}</bdi></b><span><bdi>${esc(a)}</bdi></span><button class="ic" data-del="${i}" aria-label="${tr('حذف', 'Remove')} ${esc(b)}">${CLOSE}</button></li>`).join('')}</ul>${English.show()}`,
  phrases: () => title(tr('عبارت‌های پرکاربرد', 'Phrases I use a lot')) + Often.page(),
  help: () => title(tr('راهنما', 'Help')) + Help.show(),
  download: () => title(tr('دانلود و لینک‌ها', 'Downloads and links')) + Ways.show(),
  history: () => title(tr('سابقه‌ی گفته‌ها', 'What I said')) + '<p id="hp"></p><div id="hl"></div>',
  settings: () => title(tr('تنظیمات', 'Settings')) + [
    row.pick('theme', tr('ظاهر', 'Appearance'), [['', tr('مثل دستگاه', 'As the device')], ['light', tr('روشن', 'Light')], ['dark', tr('تیره', 'Dark')]]),
    row.sw('english', tr('کلمه‌های انگلیسی وسط فارسی', 'English words inside Persian'), tr('روشن: فایل رو save کن<br>خاموش: فایل رو سیو کن', 'On: <bdi dir="rtl">فایل رو save کن</bdi><br>Off: <bdi dir="rtl">فایل رو سیو کن</bdi>')),
    row.sw('punctuation', tr('علامت‌گذاری خودکار', 'Automatic punctuation'), tr('نقطه، ویرگول و علامت سؤال رو خودم می‌ذارم.', 'I put full stops, commas and question marks by myself.')),
    row.sw('lines', tr('گفتن «خط جدید»', 'Say “new line”'), tr('بگو «خط جدید» یا «پاراگراف جدید» تا برم خط بعد.', 'Say “new line” or “new paragraph” to move on. In Persian: <bdi>«خط\u00A0جدید»</bdi> and <bdi>«پاراگراف\u00A0جدید»</bdi>.')),
    row.sw('marks', tr('گفتن علامت‌ها', 'Say the marks'), tr('بگو «ویرگول» یا «علامت سؤال» تا خود علامت رو بذارم. «کاما»، «نقطه» و «علامت تعجب» هم می‌شه.', 'Say “comma” or “question mark” and I write the mark itself. “Full stop” and “exclamation mark” work, too.')),
    row.pick('digits', tr('رقم‌ها', 'Digits'), [['', tr('خودکار', 'Automatic')], ['fa', '۱۲۳'], ['latin', '123']]),
    row.pick('silence', tr('اگه ساکت شدی، کی خاموش بشم؟', 'Turn off after silence'), [[10, tr('بعد از ۱۰ ثانیه', '10 seconds')], [30, tr('بعد از ۳۰ ثانیه', '30 seconds')], [60, tr('بعد از ۱ دقیقه', '1 minute')], [300, tr('بعد از ۵ دقیقه', '5 minutes')]]),
    row.sw('saving', tr('کم‌مصرف', 'Less work'), tr('دستگاهت کمتر کار می‌کنه، ولی متن یه کم دیرتر میاد. اگه ببینم بهت نمی‌رسم، خودم روشنش می‌کنم.', 'Your device works less, but the text comes a little later. If I cannot keep up with you, I turn it on myself.'), S.saving ?? S.slow),
    row.sw('translate', tr('ترجمه‌ی خودکار', 'Translate by itself'), tr(`حرفت که تموم شد، ترجمه‌ش رو هم زیرش می‌نویسم. بار اول حدود ${more()} مگابایت دانلود می‌شه.`, `When you finish speaking, I write the translation under it. The first time, about ${more()} MB is downloaded.`)),
    row.sw('history', tr('نگه داشتن سابقه', 'Keep a history'), tr('متن حرف‌هات فقط توی همین مرورگر می‌مونه. صدات رو هیچ‌وقت نگه نمی‌دارم.', 'The text of what you say stays in this browser only. Your voice is never kept.')),
    row.go('phrases', tr('عبارت‌های پرکاربرد', 'Phrases I use a lot'), Often.count() ? num(Often.count()) : '', tr('تا ۵ تا؛ توی صفحه‌ی اول با یه ضربه کپی می‌شن.', 'Up to 5; on the first page a tap copies one.')),
    row.sw('playful', tr('انیمیشن‌های میکروفون', 'Microphone animations'), tr('میکروفون صفحه‌ی اول هر چند وقت یه بار یه حرکتی می‌کنه. خاموشش کنی، بی‌حرکت می‌مونه.', 'The microphone on the first page appears with a little jump and moves now and then. Turned off, it stays still.')),
    `<button class="row" data-way="intro">${pic('play')}<b>${tr('انیمیشن آغاز سایت', 'The opening of the site')}<small>${tr('همونی که بار اول پخش شد؛ حدود ۴۰ ثانیه.', 'The one from your first visit; about 40 seconds.')}</small></b>${GO}</button>`,
    row.go('about', tr('درباره و مجوزها', 'About and licenses')),
  ].join(''),
  about: () => title(tr('درباره و مجوزها', 'About and licenses')) + `<div class="text"><p>${tr('می‌نویسم، نسخه‌ی وب ', 'Minevisam for the web, version ')}${num(+VERSION, { minimumFractionDigits: 1 })}</p>
    <h3>${tr('سازنده', 'Made by')}</h3><p class="who">${tr('محمدحسین جدیدی', 'Mohammadhossein Jadidi')}</p><a class="link" href="https://mohammadhosseinjadidi.ir" target="_blank" rel="noopener" dir="ltr">mohammadhosseinjadidi.ir</a>
    <h3>${tr('حریم خصوصی', 'Privacy')}</h3>${tr([
    'صدا و فایل‌هایت داخل همین مرورگر به متن تبدیل می‌شوند، ترجمه هم همین‌جا انجام می‌شود و چیزی جایی فرستاده نمی‌شود. سایت حساب کاربری، تبلیغ و آمارگیری ندارد.',
    'میکروفون فقط وقتی روشن می‌شود که خودت دکمه را بزنی. اگر مدتی چیزی نگویی (در حالت عادی ۳۰ ثانیه)، خودش خاموش می‌شود. صدا ذخیره نمی‌شود.',
    'در همین مرورگر چه می‌ماند: مدل گفتار و مدل ترجمه، تنظیمات، «کلمه‌های من»، «عبارت‌های پرکاربرد» و ۳۰۰ متن آخر با ترجمه‌شان، از حرف‌هایت و از فایل‌ها. سابقه را می‌توانی در تنظیمات خاموش یا در صفحهٔ خودش پاک کنی. اگر داده‌های سایت را از مرورگر پاک کنی، همهٔ این‌ها پاک می‌شود.',
    'مثل هر سایتی، موقع باز کردن صفحه و دانلود مدل‌ها، سروری که فایل‌های سایت رویش است نشانی اینترنتی (IP) تو را می‌بیند.',
  ], [
    'Your voice and your files are turned into text inside this browser, translations are made here too, and nothing is sent anywhere. The site has no accounts, no ads and no statistics.',
    'The microphone is on only after you press the button. If you say nothing for a while (normally 30 seconds), it turns itself off. Sound is not saved.',
    'What stays in this browser: the speech and translation models, the settings, “My words”, your phrases and the last 300 texts with their translations, from your speech and from files. You can turn the history off in the settings, or clear it on its own page. Clearing the site data in the browser deletes all of it.',
    'As with any website, the server that holds the site sees your internet address (IP) when the page opens and the models are downloaded.',
  ]).map(p => `<p>${p}</p>`).join('')}
    <h3>${tr('ابزارها و مجوزها', 'Credits and licenses')}</h3>${tr([
    'می‌نویسم نرم‌افزار آزاد است: اپ‌ها و همین سایت با مجوز GPL-3.0 منتشر می‌شوند. هر کس می‌تواند از کدش استفاده کند و تغییرش بدهد، به شرطی که نسخهٔ خودش را هم با همین مجوز و با کد باز پخش کند. بخش‌های زیر کار دیگران است و مجوز خودش را دارد.',
    'موتور تشخیص گفتار و مدل: TinyASR، با مجوز Apache 2.0. موتور را کمی تغییر داده‌ایم، از جمله برای نوشتن کلمه‌های انگلیسی.',
    'دادهٔ آموزش مدل: بیشتر از مجموعهٔ YODAS v3 (گروه ESPnet)، با مجوز CC BY 3.0.',
    'تشخیص شروع و پایان گفتار: Silero VAD، با مجوز MIT.',
    'ترجمهٔ فارسی و انگلیسی: مدل‌های Firefox Translations از Mozilla، با مجوز MPL 2.0. مدل‌ها را تغییر نداده‌ایم؛ اصلشان در github.com/mozilla/firefox-translations-models است.',
    'خواندن فایل‌های صوتی و ویدیویی: Mediabunny، با مجوز MPL 2.0.',
    'حروف فارسی در PDF: HarfBuzz، با مجوز MIT.',
    'قلم: وزیرمتن، با مجوز SIL Open Font License 1.1.',
  ], [
    'Minevisam is free software: the apps and this site are released under the GPL-3.0 license. Anyone may use and change the code, as long as they release their own version under the same license, with its source. The parts below are the work of others and keep their own licenses.',
    'Speech recognition engine and model: TinyASR, under the Apache 2.0 license. We have changed the engine a little, among other things to write English words.',
    'Training data of the model: mostly YODAS v3 (by ESPnet), under the CC BY 3.0 license.',
    'Finding where speech starts and ends: Silero VAD, under the MIT license.',
    'Translation between Persian and English: the Firefox Translations models by Mozilla, under the MPL 2.0 license. They are unmodified; you can get them at github.com/mozilla/firefox-translations-models.',
    'Reading audio and video files: Mediabunny, under the MPL 2.0 license.',
    'Persian letters in PDF files: HarfBuzz, under the MIT license.',
    'Font: Vazirmatn, under the SIL Open Font License 1.1.',
  ]).map(p => `<p>${p}</p>`).join('')}<a class="link" href="licenses.txt" target="_blank">${tr('متن کامل مجوزها (انگلیسی)', 'Full text of the licenses')}</a></div>`,
}

const page = () => { const h = location.hash.slice(1).split('/')[0]; return PAGES[h] ? h : 'home' }
const go = h => { if (page() != (h || 'home')) location.hash = h }

function rows() {
  $('#rows').setAttribute('aria-label', tr('بخش‌ها', 'Sections'))
  $('#rows').innerHTML = `<a class="row home" href="#">${pic('speak')}<b>${tr('حرف زدن', 'Speak')}</b>${GO}</a>`
    + row.go('files', tr('فایل به متن', 'Files to text'), '', tr('ویس، جلسه، ویدیو؛ چند تا با هم', 'Voice, meetings, videos, many at once'))
    + (canTab ? `<button class="row" data-way="tab">${pic('tab')}<b>${tr('صدای یه تب مرورگر', 'The sound of a browser tab')}<small>${tr('ویدیو یا جلسه‌ای که توی یه تب دیگه پخش می‌شه.', 'A video or a meeting that plays in another tab.')}</small></b>${GO}</button>` : '')
    + speech() + (S.lang == 'fa' ? row.go('words', tr('کلمه‌های من', 'My words'), S.words.length ? num(S.words.length) : '') : '')
    + row.go('history', tr('سابقه‌ی گفته‌ها', 'What I said')) + row.go('settings', tr('تنظیمات', 'Settings')) + row.go('help', tr('راهنما', 'Help')) + row.go('download', tr('دانلود و لینک‌ها', 'Downloads and links'), '', tr('اپ ویندوز و اندروید، و گیت‌هاب', 'The Windows and Android apps, and GitHub')).replace('"row"', '"row down"')
  const at = page()
  $(at == 'home' ? '#rows .home' : `#rows [href="#${at}"]`)?.setAttribute('aria-current', 'page')
  going()
  show()
}
/** How far the files are, in their row. */
function going() {
  const el = $('#rows [href="#files"] em'), n = Files.now(), t = !n ? '' : n.many > 1 ? tr(`${num(n.many)} فایل`, `${n.many} files`) : n.way >= 0 ? percent(n.way) : ''
  if (el && el.textContent != t) el.textContent = t
}
Files.onChange(going)

let most = 40
/** Translations made on the history page, by the time of their text. */
const turns = new Map()
async function past() {
  const all = await said.all(), el = $('#hl'), when = new Intl.DateTimeFormat(S.ui == 'en' ? 'en' : 'fa-IR', { day: 'numeric', month: 'long', hour: '2-digit', minute: '2-digit' })
  if (!el) return
  $('#hp').textContent = !S.history ? tr('سابقه خاموشه و حرف‌های تازه رو نگه نمی‌دارم. از تنظیمات می‌تونی روشنش کنی.', 'The history is off: nothing new is kept. You can turn it on in the settings.') : all.length ? tr('فقط توی همین مرورگره. اگه نمی‌خوایش، از تنظیمات خاموشش کن.', 'In this browser only. If you do not want it, turn it off in the settings.') : tr('هنوز چیزی اینجا نیست. هر چی بگی اینجا می‌مونه، فقط هم توی همین مرورگر.', 'Nothing here yet. What you say is kept here, in this browser only.')
  const fill = () => el.innerHTML = all.slice(0, most).map(o => `<div class="past" data-t="${o.t}">${o.n ? `<b><bdi>${esc(o.n)}</bdi></b>` : ''}<p class="${o.x.length > 500 ? 'cut' : ''}" dir="auto">${esc(o.x)}</p><div><time>${when.format(o.t)}</time>${o.y || turns.has(o.t) ? '' : `<button class="ic" data-past="turn" aria-label="${tr('ترجمه', 'Translate')}">${TURN}</button>`}<button class="ic" data-past="star" aria-pressed="${Often.has(o.x)}" aria-label="${tr('عبارت پرکاربرد', 'A phrase I use a lot')}">${STAR}</button><button class="ic" data-past="open" aria-label="${tr('ویرایش', 'Edit')}">${EDIT}</button><button class="ic" data-past="copy" aria-label="${tr('کپی', 'Copy')}">${COPY}</button><button class="ic" data-past="del" aria-label="${tr('پاک کردن', 'Delete')}">${CLOSE}</button></div></div>`).join('')
    + (all.length > most ? `<button class="quiet" data-past="more">${tr('بیشتر', 'More')}</button>` : '') + (all.length ? `<button class="quiet" data-past="all">${pic('delete')}${tr('همه رو پاک کن', 'Delete all')}</button>` : '')
  const under = o => {
    const d = Object.assign(document.createElement('div'), { className: o.x.length > 500 ? 'under cut' : 'under' })
    d.append((turns.get(o.t) || new Translation(o.x, o.y)).el)
    $(`[data-t="${o.t}"]`, el)?.append(d)
  }
  glide(() => $$('.past', el).map(p => [p.dataset.t, p]), () => { fill(); for (const o of all.slice(0, most)) if (o.y || turns.has(o.t)) under(o) })
  el.onclick = async e => {
    const b = e.target.closest('[data-past]'), k = b?.dataset.past, o = all.find(o => o.t == b?.closest('.past')?.dataset.t), undo = tr('برش گردون', 'Undo')
    if (k == 'more') { most += 40; past() }
    if (k == 'open') edit(o.x, o.y)
    if (k == 'star') Often.star(o.x, past)
    if (k == 'turn') {
      b.remove()
      turns.set(o.t, new Translation(o.x, '', async t => {
        if (t.state == 'bad') return
        if (t.done) await said.put([Object.assign(o, { y: t.translation })])
        turns.delete(o.t)
        if (!t.done) { t.el.remove(); past() }
      }).start())
      under(o)
    }
    if (k == 'copy') { await copy(o.x); offer(tr('کپی شد', 'Copied')) }
    if (k == 'del') { await said.remove(o.t); past(); offer(tr('پاک شد', 'Deleted'), undo, () => said.put([o]).then(past)) }
    if (k == 'all') { await said.clear(); past(); offer(tr('همه پاک شد', 'All deleted'), undo, () => said.put(all).then(past)) }
  }
}

const enter = (el, on, ms) => { el.classList.toggle('enter', on); if (on) { clearTimeout(el.enters); el.enters = setTimeout(() => el.classList.remove('enter'), ms) } }
function view(move) {
  const p = page(), was = document.body.dataset.page, first = !was, narrow = innerWidth < 900
  // the microphone is never on where it cannot be seen
  if (p != 'home' && D.phase == 'rec' && D.from == 'mic') stop()
  document.body.dataset.page = p
  // from one part of the help to another nothing else changes
  if (move && p == 'help' && was == p) move = false
  if (p == 'help' && !S.helped) { S.helped = true; save() }
  // a page comes from where its arrow points, and home from the other side
  root.style.setProperty('--dx', `${(first || !narrow || p == 'home' ? 1 : -1) * (S.ui == 'en' ? -18 : 18)}px`)
  for (const s of $$('.scr')) enter(s, s.id == p && (move || first && p != 'home'), first ? 2400 : 900)
  enter($('#rows'), first || move && narrow && p == 'home', first ? 2400 : 900)
  for (const s of $$('.scr')) { s.hidden = s.id != p; if (s.id != 'home') s.innerHTML = s.id == p ? PAGES[p]() : '' }
  Files.show(p == 'files' ? $('#files') : null)
  if (p == 'history') past()
  Often.paint()
  rows()
  if (move) { scrollTo(0, 0); if (p != 'home') $('h2', $('#' + p)).focus({ preventScroll: true }) }
  if (p == 'help') Help.reach()
  if (p == 'download') Ways.line()
  line.wake()
  if (move && p == 'home' && !mic.last) mic.greet(1300)
}
addEventListener('hashchange', () => { if (location.hash == '#intro') { bare(); opening(true) } view(true) })

/** The list of words has changed. */
const again = () => glide(() => $$('.word').map(w => [w.textContent, w]), () => view())

document.addEventListener('click', e => {
  if (e.target.closest('#hello button')) { S.helped = true; save(); return glide(() => [['more', $('#often')], ['rows', innerWidth < 900 ? $('#rows') : null]], show) }
  if (e.target.closest('#choose')) return $('#file').click()
  if (e.target.closest('#files')) return Files.click(e)
  const b = e.target.closest('[data-way],[data-sw],[data-del]'), d = b?.dataset
  if (!b) return
  if (d.way == 'intro') return opening(true)
  if (d.way == 'tab') { if (D.phase == 'idle') { go(''); listen('tab') } }
  if (d.sw) {
    const on = b.getAttribute('aria-checked') != 'true'
    S[d.sw] = on
    b.setAttribute('aria-checked', on)
    save()
    if (d.sw == 'playful') $('#mic').classList.toggle('still', !on)
    if (d.sw == 'history' && !on) said.all().then(all => { if (all.length) offer(tr('حرف‌های قبلی هنوز هستن.', 'What was kept before is still there.'), tr('همه رو پاک کن', 'Delete all'), () => said.clear()) })
  }
  if (d.del) {
    const i = +d.del, [w] = S.words.splice(i, 1)
    save(); again()
    offer(tr('حذف شد', 'Removed'), tr('برش گردون', 'Undo'), () => { S.words.splice(i, 0, w); save(); again() })
  }
})
document.addEventListener('change', e => {
  const k = e.target.dataset.pick
  if (!k) return
  S[k] = k == 'silence' ? +e.target.value : e.target.value
  save()
  if (k == 'theme') melt(look)
  if (k == 'lang') {
    if (page() == 'words') return go('')
    const inside = !!e.target.closest('.scr')
    if (inside) rows(); else { for (const s of $$('.scr [data-pick=lang]')) s.value = S.lang; rows(); $('#rows [data-pick=lang]').focus() }
  }
})
document.addEventListener('submit', e => {
  e.preventDefault()
  const a = $('#w1').value.trim(), b = $('#w2').value.trim()
  if (!a || !b) return
  S.words = [[a, b], ...S.words.filter(([x]) => x != a)]
  save(); again()
  $('#w1').focus()
})

function give(files) {
  if (!files.length) return
  if (D.phase == 'rec' || D.phase == 'busy') return note(tr('اول ضبط رو تموم کن، بعد فایل بده.', 'Finish the recording first, then give a file.'))
  go('files')
  Files.add(files)
}
$('#file').onchange = e => { const f = [...e.target.files]; e.target.value = ''; give(f) }
// files can also be dropped anywhere
let over = 0
const has = e => [...e.dataTransfer?.types || []].includes('Files')
addEventListener('dragenter', e => { if (has(e)) { over++; $('#drop').classList.add('open') } })
addEventListener('dragleave', e => { if (has(e) && --over <= 0) { over = 0; $('#drop').classList.remove('open') } })
addEventListener('dragover', e => { if (has(e)) e.preventDefault() })
addEventListener('drop', e => { if (has(e)) { e.preventDefault(); over = 0; $('#drop').classList.remove('open'); give([...e.dataTransfer.files]) } })
addEventListener('beforeunload', e => { if (D.phase == 'rec' || Files.busy()) e.preventDefault() })

// ------------------------------------------------ language and look
function look() { if (S.theme) root.dataset.theme = S.theme; else delete root.dataset.theme }
function speak() {
  root.lang = S.ui
  root.dir = S.ui == 'en' ? 'ltr' : 'rtl'
  document.title = tr('می‌نویسم: تو حرف بزن، من می‌نویسم', 'Minevisam: you talk, I write')
  $('.foot .down').innerHTML = pic('download', 18) + '<span data-t="links"></span>'
  $('.replay').innerHTML = pic('play', 18) + `<span>${tr('پخش انیمیشن', 'Play intro')}</span>`
  const T = { tap: tr('بزن روش و حرف بزن', 'Tap it and speak'), links: tr('دانلود و لینک‌ها', 'Downloads'), maker: tr('محمدحسین جدیدی', 'Mohammadhossein Jadidi'), name: tr('می‌نویسم', 'Minevisam'), copy: tr('کپی', 'Copy'), clear: tr('پاک کن', 'Clear'), turn: tr('ترجمه', 'Translate'), drop: tr('همین‌جا ولش کن.', 'Drop it here.') }
  for (const el of $$('[data-t]')) el.textContent = T[el.dataset.t]
  text.setAttribute('aria-label', tr('متن', 'Text'))
  $('#hello a').innerHTML = pic('help') + `<span>${tr('تازه اومدی؟ <u>راهنما رو ببین</u>', 'New here? <u>See how it works</u>')}</span>`
  $('#hello button').setAttribute('aria-label', tr('بستن', 'Close'))
  const u = $('#ui'), en = S.ui == 'en'
  u.textContent = en ? 'فارسی' : 'English'
  u.lang = en ? 'fa' : 'en'
  u.dir = en ? 'rtl' : 'ltr'
  view()
}
$('#ui').onclick = () => { S.ui = S.ui == 'en' ? 'fa' : 'en'; save(); message = ''; melt(speak) }

$('#mic').classList.toggle('still', !S.playful)
look()
/** #intro is no page: the address becomes the first page's, so that loading it again shows that. */
function bare() { history.replaceState(null, '', location.pathname + location.search) }
const asked = location.hash == '#intro'
if (asked) bare()
speak()
/** The first look at the page. after: the opening has written the headline already, and only the rest comes. */
function arrive(after) {
  const c = document.body.classList
  if (after) { c.add('first', 'after'); enter($('#rows'), true, 2400) }
  setTimeout(() => c.remove('first', 'after'), 3600)
  // the wave is drawn while the button is still unfolding
  const unfold = $('#talk').getAnimations()[0]
  line.arrive(unfold ? (unfold.effect.getTiming().delay + 350 - (unfold.currentTime || 0)) / 1000 : 0)
  // the microphone comes when the headline is written, and waves
  const comes = $('#mic').getAnimations()[0]
  mic.greet(1300 + (comes ? Math.max(0, comes.effect.getTiming().delay - (comes.currentTime || 0)) : 0))
}
/** The opening: on the first visit by itself, later from the settings. Its logo flies to its place in the headline. */
async function opening(again) {
  if (again && (D.phase != 'idle' || Files.busy())) return note(tr('اول باید این کار تموم بشه.', 'This has to finish first.'))
  const c = root.classList
  if (again && (c.contains('opens') || c.contains('lands'))) return
  const bars = $$('meta[name=theme-color]'), were = bars.map(m => m.content)
  c.add('opens')
  document.body.classList.remove('first')
  for (const m of bars) m.content = '#0E1512'
  // the English headline has no logo to fly to: there the picture melts away
  const target = () => $$('.logo svg').find(x => x.getClientRects().length)
  let left = false, show
  const leave = () => {
    if (left) return
    left = true
    c.remove('opens'); c.add('lands')
    bars.forEach((m, i) => { m.content = were[i] })
    if (!target()) show?.el?.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 600, easing: 'ease-out', fill: 'forwards' })
    if (!S.seen) { S.seen = true; save() }
  }
  const done = () => { leave(); c.remove('lands'); arrive(true) }
  try {
    const { play } = await import('./intro.js')
    if (again) { go(''); await new Promise(f => setTimeout(f, 80)) }
    scrollTo(0, 0)
    show = play({ lang: S.ui, anyway: again, light: !(S.theme ? S.theme == 'dark' : matchMedia('(prefers-color-scheme: dark)').matches), sound: new URL('../sound/intro.m4a', import.meta.url).href, target: target(), leave, done })
  } catch (e) { console.warn(e); done(); if (again) note(tr('الان نشد پخشش کنم.', 'It could not be played now.')) }
}
if (asked) { root.classList.remove('opens'); opening(true) } else if (root.classList.contains('opens')) opening(); else arrive()
// while nobody has spoken yet, a wave runs along the line now and then
$('#talk').addEventListener('pointerenter', e => { if (e.pointerType == 'mouse') line.ripple() })
setInterval(() => { if (!document.hidden && page() == 'home' && D.phase == 'idle' && !written()) line.ripple() }, 7000)
// works without the internet after the first visit
if ('serviceWorker' in navigator && isSecureContext) navigator.serviceWorker.register('sw.js').catch(() => {})

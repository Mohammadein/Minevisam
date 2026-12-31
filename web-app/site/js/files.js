// Files to text: several at the same time, each with its own way, text and stop.
import { pic, $, tr, num, percent, esc, plain, copy, told, offer, paper, glide, COPY, CLOSE, EDIT, PAGE, TURN } from './common.js'
import { E, watch, fetched, quit, take, tell, another, most, how, loading, old } from './brain.js'
import { S, said } from './store.js'
import { Line, Voice } from './line.js'
import { Translation, parts } from './translate.js'

/** state: wait (all engines are taken), get (the engine is on its way), run, end (the last words are coming), done, cut, held (not started), bad. */
export const list = []
let changed = () => {}, last = 0, limit = 9
const on = f => f.state == 'get' || f.state == 'run' || f.state == 'end', going = () => list.filter(on), waiting = () => list.filter(f => f.state == 'wait')
export const busy = () => list.some(on)
export const now = () => { const g = going(); return g.length ? { many: g.length + waiting().length, way: g[0].way } : null }
export const onChange = f => changed = f
/** Opens a text on the writing page. */
let edit = () => {}
export const onEdit = f => edit = f

export function add(files) {
  for (const file of files) list.push({ id: ++last, file, name: file.name, state: 'wait', text: '', way: -1, note: '', open: false, turn: 0 })
  run()
  if (box) $(`[data-id="${last - files.length + 1}"]`, box)?.scrollIntoView({ block: 'nearest' })
}

/** The engines that have nothing to do; undefined is the page's own, which also writes the microphone. */
const free = [undefined]
/** Starts as many files as this device can take. */
function run() {
  while (going().length < Math.min(limit, most()) && waiting().length) start(waiting()[0])
  // no more engines are kept than are about to be used
  let soon = going().filter(f => f.state == 'get').length
  for (const w of free.splice(0)) if (!w || soon-- > 0) free.push(w); else w.terminate()
  draw()
}

async function start(f) {
  const turn = ++f.turn
  f.state = 'get'
  f.note = ''
  const ok = E.able && await fetched()
  if (f.turn != turn || f.state != 'get') return
  if (!ok) { for (const o of list) if (o.state == 'wait' || o.state == 'get') o.state = 'held'; f.note = E.able ? E.why : old(); return draw() }
  f.state = 'run'
  f.way = -1
  f.raw = ''
  f.w = free.length ? free.pop() : another()
  const hear = m => {
    if (m.t == 'text') {
      f.raw = f.raw.slice(0, f.raw.length - m.b) + m.c
      f.text = plain(f.raw).trim()
      if (m.at >= 0 && f.state == 'run') f.way = m.at
      return update(f)
    }
    // no room for one more engine here: from now on fewer at once, and this file waits for one of the others
    if (m.engine && f.w) {
      f.w.terminate()
      limit = Math.max(1, going().length - 1)
      Object.assign(f, { state: f.cut ? 'held' : 'wait', cut: false, text: '', way: -1 })
      return run()
    }
    // a type the quick reader does not know: the browser itself may
    if (m.other && !f.raw && f.state == 'run') return here(f, hear)
    f.state = m.error && !f.text ? 'bad' : f.cut ? 'cut' : 'done'
    f.note = !m.error ? (f.text ? '' : tr('حرفی توش نشنیدم.', 'I heard no words in it.'))
      : f.text ? tr('وسط کار یه مشکلی پیش اومد. متن تا همین‌جا مونده.', 'Something went wrong on the way. The text so far is here.')
        : m.error == 'no sound' ? tr('این فایل صدا نداره.', 'There is no sound in this file.')
          : tr('نتونستم بازش کنم. شاید مرورگر این نوع فایل رو نمی‌شناسه؛ MP3، M4A، WAV یا MP4 رو امتحان کن.', 'I could not open it. The browser may not know this type; try MP3, M4A, WAV or MP4.')
    if (f.text && S.history) said.add(f.text, f.name)
    f.file = f.state == 'bad' ? f.file : null
    free.push(f.w)
    run()
  }
  f.take = take('read', { set: how(true), file: f.file }, hear, [], f.w)
  // with the engine here, there may be room for more
  run()
}

async function here(f, hear) {
  try {
    const b = await new OfflineAudioContext(1, 1, 16000).decodeAudioData(await f.file.arrayBuffer()), x = b.getChannelData(0).slice(), n = b.numberOfChannels
    for (let c = 1; c < n; c++) { const y = b.getChannelData(c); for (let i = 0; i < x.length; i++) x[i] += y[i] }
    if (n > 1) for (let i = 0; i < x.length; i++) x[i] /= n
    if (f.state != 'run') return hear({ t: 'done' })
    f.take = take('read', { set: how(true), pcm: x }, m => hear({ ...m, other: false }), [x.buffer], f.w)
  } catch (e) { hear({ t: 'done', error: String(e?.message || e) }) }
}

/** Enough: what is written stays, the rest is not turned into text. */
function stop(f) {
  if (f.state == 'get') { f.state = 'held'; if (!waiting().length) quit() }
  else if (f.state == 'run') { f.state = 'end'; f.cut = true; tell('stop', { id: f.take }, [], f.w) }
  run()
}
function stopAll() {
  for (const f of waiting()) f.state = 'held'
  going().forEach(stop)
}

// ------------------------------------------------ the page
let box = null
/** What is shown of each file: id -> { li, html, line, voice }. */
const cards = new Map()
const texts = () => list.filter(f => f.text && ['done', 'cut'].includes(f.state))
const act = (k, i, t) => `<button data-f="${k}">${i}<span>${t}</span></button>`
const acts = turn => act('copy', COPY, tr('کپی', 'Copy')) + (turn ? act('turn', TURN, tr('ترجمه', 'Translate')) : '') + act('word', PAGE, 'Word') + act('pdf', PAGE, 'PDF')
const LONG = 700
/** Without a translation, and none on its way. */
const plainly = f => !f.other || f.other.state == 'bad'
function turn(f) {
  if (f.other?.state != 'bad') f.other = new Translation(f.text, '', t => {
    if (t.done && S.history) said.translated(t.text, t.translation)
    if (!t.state) f.other = null
    draw()
  })
  f.other.start()
}

function state(f) {
  if (f.state == 'get') return E.state == 'get' ? loading() : tr('الان شروع می‌کنم…', 'Starting…')
  return f.note || { wait: tr('تو نوبته', 'Waiting its turn'), held: tr('شروع نشده', 'Not started'), end: tr('یه لحظه…', 'One moment…'), done: '',
    run: f.way < 0 ? tr('دارم بازش می‌کنم…', 'Opening it…') : tr(`${percent(f.way)} نوشته شده.`, `${percent(f.way)} is written.`) + (going()[0] == f ? tr(' اگه همین‌قدر بسه، بزن روش؛ متن می‌مونه.', ' If that is enough, tap it: the text stays.') : ''),
    cut: tr(`تا ${percent(Math.max(0, f.way))} نوشته شد و همون‌جا نگهش داشتی.`, `Written up to ${percent(Math.max(0, f.way))}, where you stopped it.`) }[f.state]
}

/** The page is put into el; null: it is not shown now. */
export function show(el) { box = el; cards.clear(); draw() }

function card(f) {
  const now = on(f), text = f.text && !now, long = text && f.text.length > LONG, both = f.other?.done && f.other.from.length > 1 && (f.open || !long)
  return `<div class="head"><b><bdi>${esc(f.name)}</bdi></b>${now ? '' : `<button class="ic" data-f="away" aria-label="${tr('برداشتن', 'Remove')} ${esc(f.name)}">${CLOSE}</button>`}</div>`
    + (now ? `<button class="talk slim" data-f="stop" aria-label="${tr('همین‌قدر بسه', 'That is enough')}: ${esc(f.name)}"><canvas aria-hidden="true"></canvas><span></span></button>` : '')
    + `<p class="state">${now ? '' : esc(state(f))}</p><p class="body${long && !f.open ? ' cut' : ''}" dir="auto">${now || both ? '' : esc(f.text)}</p>${f.other ? `<div class="under${long && !f.open ? ' cut' : ''}" data-both="${both}"></div>` : ''}`
    + (long ? `<button class="link" data-f="open" aria-expanded="${f.open}">${f.open ? tr('جمعش کن', 'Show less') : tr('همه‌شو نشون بده', 'Show all of it')}</button>` : '')
    + (text ? `<div class="acts">${acts(plainly(f))}${act('edit', EDIT, tr('ویرایش', 'Edit'))}</div>` : '')
    + (f.state == 'held' ? `<div class="acts"><button data-f="start"><span>${tr('شروع کن', 'Start')}</span></button></div>` : '')
}

/** Only the cards that are not as they were are made new, so nothing jumps while other files are being written. */
export function draw() {
  changed()
  if (!box) return
  const ul = $('#fl', box), many = going().length, left = waiting().length, ready = texts()
  glide(() => [...ul.children].map(li => [li.dataset.id, li]).concat([['all', $('#fall', box)]]), () => {
  list.forEach((f, i) => {
    const html = card(f), v = cards.get(f.id)
    if (v?.html != html) {
      const li = document.createElement('li'), here = v?.li.contains(document.activeElement)
      li.dataset.id = f.id
      li.innerHTML = html
      v?.li.replaceWith(li)
      cards.set(f.id, { li, html })
      li.dataset.come = !v && !box.classList.contains('enter')
      if (f.other) { $('.under', li).append(f.other.el); f.other.paint(!!(f.other.done && f.other.from.length > 1 && !$('.under.cut', li))) }
      if (here) $('button', li)?.focus({ preventScroll: true })
    }
    const { li } = cards.get(f.id)
    li.className = on(f) ? 'file on' : 'file'
    if (ul.children[i] != li) ul.insertBefore(li, ul.children[i] || null)
    if (on(f)) update(f)
  })
  for (const [id, v] of cards) if (!list.some(f => f.id == id)) { v.li.remove(); cards.delete(id) }
  })
  $('#choose', box).innerHTML = pic(list.length ? 'add' : 'folder') + (list.length ? tr('فایل دیگه‌ای هم اضافه کن', 'Add more files') : tr('فایل‌ها رو انتخاب کن', 'Choose files'))
  const top = many + left < 2 ? '' : `<div class="count"><span>${many ? tr(`${num(many)} تا داره نوشته می‌شه`, `${many} being written`) : ''}${left ? tr(`، ${num(left)} تا تو نوبته`, `, ${left} waiting`) : ''}</span><button data-f="stopall">${tr('همه رو نگه دار', 'Stop all')}</button></div>`
  if (cards.top != top || !$('#ftop', box).innerHTML != !top) $('#ftop', box).innerHTML = cards.top = top
  $('#fall', box).innerHTML = ready.length > 1 ? `<div class="all"><b>${tr('همه با هم', 'All together')}</b><div class="acts" data-all>${acts(ready.some(plainly))}</div></div>` : ''
}

/** Only what changes while a file is being written. */
function update(f) {
  changed()
  const v = box && cards.get(f.id), b = v && $('.talk', v.li)
  if (!b) return
  if (!v.line) { v.voice = new Voice(); v.line = new Line(b, v.voice); v.line.m = 1 }
  const { line, voice } = v, busy = f.state == 'end', way = f.state == 'get' ? (E.state == 'get' ? E.way : -1) : f.way
  if (busy && line.mode != 'busy') { voice.start(); voice.stop() }
  line.set(busy ? 'busy' : 'way', way)
  if (f.p !== undefined && line.p == 0) line.p = f.p
  f.p = Math.max(0, way)
  const s = $('.state', v.li), p = $('.body', v.li), t = state(f)
  if (s.textContent != t) s.textContent = t
  if (p.textContent != f.text) p.textContent = f.text
}
let was = ''
watch(() => {
  for (const f of list) if (f.state == 'get') update(f)
  // now that the engine is known to be here, more files can begin
  if (was != E.state) { was = E.state; if (was == 'on' && waiting().length) run() }
})

export function click(e) {
  const b = e.target.closest('[data-f]'), k = b?.dataset.f, f = list.find(f => f.id == b?.closest('[data-id]')?.dataset.id)
  if (!b) return
  const docs = b.closest('[data-all]') ? texts() : [f]
  if (k == 'stop') stop(f)
  if (k == 'stopall') stopAll()
  if (k == 'start') { f.state = 'wait'; f.note = ''; run() }
  if (k == 'open') { f.open = !f.open; draw() }
  if (k == 'edit') edit(f.text, f.other?.done ? f.other.translation : '')
  if (k == 'turn') { for (const f of docs) if (plainly(f)) turn(f); draw() }
  if (k == 'copy') copy(docs.length > 1 ? docs.flatMap(f => parts(f.name, f.text, f.other)).map(d => d.name + '\n\n' + d.text).join('\n\n\n') : docs[0].text).then(() => told(b, tr('کپی شد', 'Copied')))
  if (k == 'word' || k == 'pdf') paper(k, docs.flatMap(f => parts(docs.length > 1 ? f.name : '', f.text, f.other)), b, docs.length > 1 ? '' : f.name)
  if (k == 'away') { const i = list.indexOf(f); list.splice(i, 1); draw(); if (f.text) offer(tr('برداشته شد', 'Removed'), tr('برش گردون', 'Undo'), () => { list.splice(i, 0, f); draw() }) }
}

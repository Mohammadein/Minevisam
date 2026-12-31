// Puts everything the page needs into site/: node build.mjs   (after: sh engine/build.sh)
// The big files are cut into parts, so that a broken download goes on where it stopped and any static host can cache them.
import fs from 'node:fs'
import path from 'node:path'
import zlib from 'node:zlib'
import crypto from 'node:crypto'
import { fileURLToPath } from 'node:url'
import { make } from './videos.mjs'

const here = path.dirname(fileURLToPath(import.meta.url)), app = path.dirname(here), site = path.join(here, 'site')
const read = (...p) => fs.readFileSync(path.join(...p))
const PART = 4 << 20

const wasm = (v, name = 'minevisam_web') => zlib.gzipSync(read(here, 'engine/target', v, `wasm32-unknown-unknown/release/${name}.wasm`), { level: 9 })
const files = { plain: wasm('plain'), relaxed: wasm('relaxed'), vad: read(app, 'engine/models/silero_vad.onnx.gz'), asr: read(app, 'engine/models/en-fa.tzf.gz'), translate: wasm('translate', 'minevisam_translate_web') }
// the translation, one file for each direction: its three files, each at a multiple of 16 bytes
const inside = {}
for (const pair of ['faen', 'enfa']) {
  const all = []
  let n = 0
  inside[pair] = ['model', 'lex', 'spm'].map(e => { const b = read(app, 'engine/models', `${pair}.${e}`), from = n, fill = -b.length & 15; all.push(b, Buffer.alloc(fill)); n += b.length + fill; return [from, b.length] })
  files[pair] = zlib.gzipSync(Buffer.concat(all), { level: 9 })
}

fs.rmSync(path.join(site, 'model'), { recursive: true, force: true })
fs.mkdirSync(path.join(site, 'model'), { recursive: true })
const list = {}
for (const [name, b] of Object.entries(files)) {
  const hash = crypto.createHash('sha256').update(b).digest('hex').slice(0, 10), parts = []
  for (let i = 0; i < b.length; i += PART) {
    const f = `${name}-${hash}-${parts.length}.bin`, p = b.subarray(i, i + PART)
    fs.writeFileSync(path.join(site, 'model', f), p)
    parts.push([f, p.length])
  }
  list[name] = { parts, size: b.length, raw: zlib.gunzipSync(b).length, files: inside[name] }
}
fs.writeFileSync(path.join(site, 'js/model.js'), `// written by build.mjs\nexport default ${JSON.stringify(list)}\n`)

// the English words the engine knows, for «کلمه‌های من»; the page must show the very list that is inside the engine
const known = read(app, 'engine/core/src/english.tsv')
for (const v of ['plain', 'relaxed']) if (!zlib.gunzipSync(files[v]).includes(known)) throw new Error('the list of English words has changed: sh engine/build.sh first')
fs.writeFileSync(path.join(site, 'js/list.js'), `// written by build.mjs from engine/core/src/english.tsv\nexport default ${JSON.stringify(known.toString().split(/\r?\n/).filter(l => l && !/^[#!]/.test(l) && l.includes('\t')).map(l => l.split('\t')).map(([en, fa]) => [en, fa.split(/[,،]/).map(x => x.trim()).filter(Boolean)]))}\n`)

// the microphone character is drawn once for the apps and the site
fs.copyFileSync(path.join(app, 'design/mascot.js'), path.join(site, 'js/mascot.js'))

// the opening is made in teaser/ (see teaser/web/README.md); without its music it stays silent
fs.copyFileSync(path.join(app, 'teaser/web/intro.js'), path.join(site, 'js/intro.js'))
fs.mkdirSync(path.join(site, 'sound'), { recursive: true })
if (fs.existsSync(path.join(app, 'teaser/web/intro.m4a'))) fs.copyFileSync(path.join(app, 'teaser/web/intro.m4a'), path.join(site, 'sound/intro.m4a'))

// the help: its texts. The videos go to the site by themselves (videos.mjs); here only for looking at them on this computer
const topics = JSON.parse(read(app, 'design/help.json')), films = make(console.log)
for (const w of films.wrong) console.log('videos/' + w)
fs.rmSync(path.join(site, 'video'), { recursive: true, force: true })
fs.mkdirSync(path.join(site, 'video'), { recursive: true })
for (const f of films.files) fs.copyFileSync(path.join(here, 'videos/.made', f), path.join(site, 'video', f))
fs.writeFileSync(path.join(site, 'video/list.json'), JSON.stringify(films.list))
for (const k in topics) topics[k] = topics[k].filter(o => !o.hide)
fs.writeFileSync(path.join(site, 'js/topics.js'), `// written by build.mjs from design/help.json\nexport default ${JSON.stringify(topics)}\n`)

// the addresses of the page with the downloads
const links = JSON.parse(read(here, 'links.json'))
for (const [k, l] of Object.entries(links)) if (l.url && !/^https:\/\/[\w.-]+\//.test(l.url)) throw new Error(`links.json: ${k} needs a full https address`)
fs.writeFileSync(path.join(site, 'js/links.js'), `// written by build.mjs from links.json\nexport default ${JSON.stringify(links)}\n`)

// the licences: of the apps' file only what is in the site
const all = read(app, 'legal/licenses.txt').toString().replace(/\r/g, ''), bar = '='.repeat(72)
const section = name => { const i = all.indexOf(`${bar}\n${name}`); if (i < 0) throw new Error('no licence: ' + name); const body = all.indexOf(bar, i + 80) + 73, end = all.indexOf(`\n${bar}\n`, body); return all.slice(i, end < 0 ? undefined : end).trim() }
const lib = (title, link, note, file) => `${bar}\n${title}\n${bar}\n\n${link}\n${note}\n\n${read(here, 'licenses', file).toString().replace(/\r/g, '').trim()}`
fs.writeFileSync(path.join(site, 'licenses.txt'), [
  `${bar}\nMinevisam (this site)\n${bar}\n\nCopyright (C) 2026 Mohammadhossein Jadidi\n\nThis program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public\nLicense, version 3, as published by the Free Software Foundation. It is distributed in the hope that it will be useful,\nbut WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.\nThe full text of the license is at the end of this file. The parts below are the work of others, under their own licenses.`,
  section('TinyASR'), section('Silero VAD'), section('Vazirmatn'), section('Rust standard library'),
  lib('Mediabunny (reads audio and video files)', 'https://github.com/Vanilagy/mediabunny', 'Used unmodified, version 1.66.8. The source code is at the address above.', 'mediabunny.txt'),
  lib('HarfBuzz and harfbuzzjs (Persian letters in PDF files)', 'https://github.com/harfbuzz/harfbuzzjs', 'Used unmodified, version 1.6.4.', 'harfbuzzjs.txt'),
  section('Firefox Translations models'), section('Apache License, Version 2.0'),
  `${bar}\nGNU General Public License, Version 3\n${bar}\n\n${read(here, 'licenses', 'gpl-3.0.txt').toString().replace(/\r/g, '').trim()}`,
].join('\n\n') + '\n')

// the page, with the logo and the icons drawn into it
const word = (file, k) => read(app, 'logo', file).toString().replace(/ xmlns="[^"]*"/, ` class="${k}"`).replace(/id="(g\w*)"/g, `id="${k}-$1"`).replace(/url\(#(g\w*)\)/g, `url(#${k}-$1)`).replaceAll('<path ', '<path pathLength="1" ')
const ICONS = JSON.parse(read(app, 'design/icons/icons.json'))
fs.writeFileSync(path.join(site, 'js/icons.js'), `// written by build.mjs from ../design/icons\nexport default ${JSON.stringify(ICONS)}\n`)
const icon = k => `<svg class="i" width="22" height="22" viewBox="0 0 24 24" aria-hidden="true"><path d="${ICONS[k]}"/></svg>`
fs.writeFileSync(path.join(site, 'index.html'), read(here, 'index.src.html').toString()
  .replace('@WORD@', word('word-on-light.svg', 'light') + word('word-on-dark.svg', 'dark'))
  .replaceAll('@COPY@', icon('copy'))
  .replaceAll('@TURN@', icon('translate'))
  .replaceAll('@PAGE@', icon('page'))
  .replaceAll('@CLOSE@', icon('close')))

let sum = 0
const walk = d => { for (const f of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, f.name); f.isDirectory() ? walk(p) : sum += fs.statSync(p).size } }
walk(site)
console.log('site:', (sum / 1048576).toFixed(1), 'MB; first visit:', ((list.relaxed.size + list.vad.size + list.asr.size) / 1048576).toFixed(1), 'MB; translation:', ((list.translate.size + list.faen.size) / 1048576).toFixed(1), 'MB each way')

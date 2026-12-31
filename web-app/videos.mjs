// The videos of the help. Everything by itself: node videos.mjs, or a double click on videos/publish.cmd
// Takes videos/<app>-<topic>.mp4 (.mov, .mkv, .webm, .m4v), makes each small enough for the web, puts it on the site and
// writes video/list.json there. The help page reads that list each time, so neither the site nor the apps need a new version.
import fs from 'node:fs'
import os from 'node:os'
import path from 'node:path'
import crypto from 'node:crypto'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { execFileSync } from 'node:child_process'

const here = path.dirname(fileURLToPath(import.meta.url)), dir = path.join(here, 'videos'), made = path.join(dir, '.made')
const BUCKET = 'minevisam-site', DOMAIN = 'minevisamapp.ir', STORAGE = 'https://storage.arvanapis.ir/v1', CDN = `https://napi.arvancloud.ir/cdn/4.0/domains/${DOMAIN}`
const MOST = 45 << 20 // a larger file would have to go up in parts

/** Makes what is missing in videos/.made. list: what the page reads; files: names in .made; wrong: what was left out, and why. */
export function make(say = () => {}) {
  const topics = JSON.parse(fs.readFileSync(path.join(here, '../design/help.json'))), list = {}, files = [], wrong = []
  const names = Object.entries(topics).flatMap(([k, all]) => all.filter(o => !o.hide).map(o => [`${k}-${o.id}`, o.fa[0]]))
  fs.writeFileSync(path.join(dir, 'names.txt'), '\ufeffاسم فایل هر ویدیو (پسوند mov و mkv و webm هم می‌شود):\r\n\r\n' + names.map(([n, t]) => `${n}.mp4\t${t}`).join('\r\n') + '\r\n')
  const run = (...a) => execFileSync('ffmpeg', ['-v', 'error', '-y', ...a], { stdio: ['ignore', 'inherit', 'inherit'] })
  for (const f of fs.readdirSync(dir).filter(f => /\.(mp4|mov|mkv|webm|m4v)$/i.test(f)).sort()) {
    const name = path.parse(f).name.trim().toLowerCase(), key = name.replace('-', '/')
    if (!names.some(([n]) => n == name)) { wrong.push(`${f}: no topic has this name. The right names are in videos/names.txt`); continue }
    if (list[key]) { wrong.push(`${f}: there is already another file for this topic`); continue }
    const from = path.join(dir, f), hash = crypto.createHash('sha256').update(fs.readFileSync(from)).digest('hex').slice(0, 10), out = path.join(made, `${name}-${hash}`)
    try {
      if (!fs.existsSync(out + '.jpg')) {
        say(`${f}: making it small enough for the web ...`)
        fs.mkdirSync(made, { recursive: true })
        run('-i', from, '-map', '0:v:0', '-map', '0:a:0?', '-map_metadata', '-1', '-vf', "scale='if(gte(iw,ih),min(1280,iw),-2)':'if(gte(iw,ih),-2,min(1280,ih))',scale=trunc(iw/2)*2:trunc(ih/2)*2,format=yuv420p", '-r', '30', '-c:v', 'libx264', '-preset', 'slow', '-crf', '27', '-c:a', 'aac', '-b:a', '96k', '-ac', '2', '-movflags', '+faststart', out + '.mp4')
        run('-ss', '0.5', '-i', out + '.mp4', '-frames:v', '1', '-q:v', '4', out + '.jpg')
        if (!fs.existsSync(out + '.jpg')) run('-i', out + '.mp4', '-frames:v', '1', '-q:v', '4', out + '.jpg')
      }
      const size = fs.statSync(out + '.mp4').size
      if (size > MOST) { wrong.push(`${f}: too long, ${Math.round(size / 1048576)} MB even when made small`); continue }
      const [w, h] = execFileSync('ffprobe', ['-v', 'error', '-select_streams', 'v:0', '-show_entries', 'stream=width,height', '-of', 'csv=p=0', out + '.mp4']).toString().trim().split(',').map(Number)
      list[key] = { src: `video/${name}-${hash}.mp4`, poster: `video/${name}-${hash}.jpg`, w, h }
      files.push(`${name}-${hash}.mp4`, `${name}-${hash}.jpg`)
    } catch (e) { fs.rmSync(out + '.jpg', { force: true }); wrong.push(`${f}: ${e.code == 'ENOENT' ? 'ffmpeg is not installed' : 'ffmpeg could not read it'}`) }
  }
  return { list, files, wrong }
}

// ------------------------------------------------ onto the site; keys and upload addresses are never printed
const TYPE = { '.mp4': 'video/mp4', '.jpg': 'image/jpeg', '.json': 'application/json' }
function key() {
  const f = path.join(os.homedir(), '.cloudup/credentials.env'), k = process.env.ARVAN_API_KEY || fs.existsSync(f) && /^\s*ARVAN_API_KEY\s*=\s*(.+?)\s*$/m.exec(fs.readFileSync(f, 'utf8'))?.[1].replace(/^['"]|['"]$/g, '')
  if (!k) throw new Error('The key of ArvanCloud is not on this computer.')
  return k.replace(/^Apikey /, '').trim()
}
async function ask(what, url, o) {
  for (let turn = 0; ; turn++) {
    try {
      const r = await fetch(url, { redirect: 'error', signal: AbortSignal.timeout(600000), ...o })
      if (r.ok) return r
      throw new Error(`${what}: HTTP ${r.status}`)
    } catch (e) { if (turn == 3) throw new Error(/HTTP/.test(e.message) ? e.message : `${what}: no connection`); await new Promise(f => setTimeout(f, 2000 << turn)) }
  }
}
const api = (what, url, json) => ask(what, url, { method: 'POST', headers: { Authorization: 'Apikey ' + key(), Accept: 'application/json', 'Content-Type': 'application/json' }, body: JSON.stringify(json) })
async function put(name, body) {
  const { data } = await (await api('Arvan', STORAGE + '/uploads', { bucketName: BUCKET, objectName: 'video/' + name, size: body.length, contentType: TYPE[path.extname(name)], isPublic: true })).json()
  const u = new URL(data?.singlePartUploadInfo?.url ?? 'x:')
  if (!u.hostname.endsWith('.arvanstorage.ir')) throw new Error('Arvan gave no place for ' + name)
  u.protocol = 'https:'
  await ask('upload of ' + name, u, { method: 'PUT', headers: data.singlePartUploadInfo.headers, body })
}
const there = async name => { try { const r = await fetch(`https://${DOMAIN}/video/${name}`, { method: 'HEAD' }); return r.ok && +r.headers.get('content-length') == fs.statSync(path.join(made, name)).size } catch { return false } }

if (process.argv[1] && import.meta.url == pathToFileURL(process.argv[1]).href) {
  try {
    const { list, files, wrong } = make(console.log)
    for (const f of files) if (!await there(f)) { console.log(`uploading ${f} ...`); await put(f, fs.readFileSync(path.join(made, f))); if (!await there(f)) throw new Error(f + ' did not arrive whole') }
    // the list last: the page never names a video that is not there yet
    const text = JSON.stringify(list), url = `https://${DOMAIN}/video/list.json`
    await put('list.json', Buffer.from(text))
    await api('cache', CDN + '/caching/purge', { purge: 'individual', purge_urls: [url] })
    for (let i = 0; await (await ask('list', url, { cache: 'no-store' })).text() != text; i++) { if (i == 10) throw new Error('The site still shows the old list. Try again in a few minutes.'); await new Promise(f => setTimeout(f, 3000)) }
    console.log(`\nDone. Videos on the site: ${Object.keys(list).length}`)
    for (const k in list) console.log(`  https://${DOMAIN}/#help/${k}`)
    if (wrong.length) { console.log('\nLeft out:'); for (const w of wrong) console.log('  ' + w); process.exitCode = 1 }
  } catch (e) { console.log('\nIt did not work: ' + e.message + '\nNothing on the site is broken; try again.'); process.exitCode = 1 }
}

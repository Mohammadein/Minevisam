// Makes release/ out of site/, ready to be put on the internet: node release.mjs
// Everything that changes with a version gets an address of its own (releases/<id>/), so nobody is ever served half of
// an old version. The model stays outside of it: who has it does not download it again after an update.
import fs from 'node:fs'
import path from 'node:path'
import crypto from 'node:crypto'
import { fileURLToPath } from 'node:url'

const here = path.dirname(fileURLToPath(import.meta.url)), site = path.join(here, 'site'), out = path.join(here, 'release')
const files = fs.readdirSync(site, { recursive: true, withFileTypes: true }).filter(f => f.isFile()).map(f => path.relative(site, path.join(f.parentPath, f.name)).replaceAll('\\', '/')).filter(f => !f.startsWith('video/')).sort() // the videos: videos.mjs
const sum = crypto.createHash('sha256')
for (const f of files) sum.update(f + '\0').update(fs.readFileSync(path.join(site, f)))
const id = sum.digest('hex').slice(0, 20), R = `releases/${id}/`
const top = f => f.startsWith('model/') || !f.includes('/') && f != 'app.css'

const change = (t, ...all) => { for (const [a, b] of all) { if (!t.includes(a)) throw new Error('not found: ' + a); t = t.replaceAll(a, b) } return t }
const edit = {
  'index.html': t => t.replace(/(href|src)="(img|fonts|js|app\.css)/g, `$1="${R}$2`),
  'manifest.webmanifest': t => change(t, ['"img/', `"${R}img/`]),
  'js/parts.js': t => change(t, ["'../model/'", "'../../../model/'"]),
  'sw.js': t => change(t, ["const R = ''", `const R = '${R}'`]),
}
fs.rmSync(out, { recursive: true, force: true })
for (const f of files) {
  const to = path.join(out, top(f) ? f : R + f)
  fs.mkdirSync(path.dirname(to), { recursive: true })
  if (edit[f]) fs.writeFileSync(to, edit[f](fs.readFileSync(path.join(site, f), 'utf8')))
  else fs.copyFileSync(path.join(site, f), to)
}
console.log('release', id, files.length, 'files')

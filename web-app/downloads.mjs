// Turns the download links on once the files of the GitHub release really download, with their size: node downloads.mjs
// The addresses are always those of the newest release, so a new version needs nothing here; run it again only when the size has changed much.
import fs from 'node:fs'
const FROM = 'https://github.com/Mohammadein/Minevisam/releases/latest/download/', FILES = { windows: ['Minevisam-Setup.exe', 'MZ'], android: ['Minevisam.apk', 'PK'] }
const file = new URL('links.json', import.meta.url), links = JSON.parse(fs.readFileSync(file)), found = {}
for (const [k, [name, starts]] of Object.entries(FILES)) {
  const r = await fetch(FROM + name, { headers: { Range: 'bytes=0-1' }, signal: AbortSignal.timeout(60000) }).catch(() => null)
  const size = +r?.headers.get('content-range')?.split('/')[1], head = r?.status == 206 ? Buffer.from(await r.arrayBuffer()).toString('latin1') : ''
  if (head != starts || !(size > 10e6)) { console.log(`${name} does not download yet (${r?.status ?? 'no connection'}); nothing changed`); process.exit(1) }
  found[k] = { url: FROM + name, version: '', mb: Math.round(size / 1e6) }
  console.log(name, found[k].mb, 'MB')
}
fs.writeFileSync(file, '{\n' + Object.entries({ ...links, ...found }).map(([k, v]) => `  "${k}": ${JSON.stringify(v).replace(/([,:{])(?=["\d])/g, '$1 ').replace('}', ' }')}`).join(',\n') + '\n}\n')
console.log('links.json is written. Now: node build.mjs, node release.mjs, python publish.py')

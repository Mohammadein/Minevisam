// Shows site/ on this computer only: node server.mjs [--open]
import http from 'node:http'
import fs from 'node:fs'
import path from 'node:path'
import { spawn } from 'node:child_process'
import { fileURLToPath } from 'node:url'

const site = path.join(path.dirname(fileURLToPath(import.meta.url)), process.env.DIR || 'site'), PORT = +process.env.PORT || 8790, here = `http://localhost:${PORT}/`
const TYPE = { html: 'text/html; charset=utf-8', js: 'text/javascript; charset=utf-8', css: 'text/css; charset=utf-8', txt: 'text/plain; charset=utf-8', svg: 'image/svg+xml', png: 'image/png', jpg: 'image/jpeg', mp4: 'video/mp4', json: 'application/json', m4a: 'audio/mp4', woff2: 'font/woff2', ttf: 'font/ttf', wasm: 'application/wasm', webmanifest: 'application/manifest+json' }
const open = () => { if (process.argv.includes('--open')) spawn('explorer.exe', [here], { detached: true, stdio: 'ignore' }).unref() }

const server = http.createServer((q, r) => {
  let f
  try { f = path.join(site, decodeURIComponent(new URL(q.url, here).pathname)) } catch { r.writeHead(400).end(); return }
  if (f != site && !f.startsWith(site + path.sep)) { r.writeHead(403).end(); return }
  if (f.endsWith(path.sep)) f += 'index.html'
  fs.stat(f, (e, s) => {
    if (e || !s.isFile()) { r.writeHead(404).end('404'); return }
    const head = { 'Content-Type': TYPE[path.extname(f).slice(1)] || 'application/octet-stream', 'Cache-Control': 'no-cache', 'Accept-Ranges': 'bytes' }, m = /^bytes=(\d+)-(\d*)$/.exec(q.headers.range || '')
    if (m && +m[1] < s.size) {
      const start = +m[1], end = Math.min(m[2] ? +m[2] : Infinity, s.size - 1)
      r.writeHead(206, { ...head, 'Content-Length': end - start + 1, 'Content-Range': `bytes ${start}-${end}/${s.size}` })
      return fs.createReadStream(f, { start, end }).pipe(r)
    }
    r.writeHead(200, { ...head, 'Content-Length': s.size })
    fs.createReadStream(f).pipe(r)
  })
})
server.on('error', e => { if (e.code != 'EADDRINUSE') throw e; console.log('Already running: ' + here); open() })
server.listen(PORT, 'localhost', () => { console.log(`Minevisam: ${here}\nClose this window to stop it.`); open() })

// The page itself without the internet: always the newest version when there is a connection, else the last one seen.
// The model is not here: engine.js keeps it.
const R = '' // where this version is, written by release.mjs
const NAME = 'minevisam-page'
const FILES = ['./', 'licenses.txt', 'manifest.webmanifest', ...['app.css', 'js/early.js', 'js/app.js', 'js/model.js', 'js/store.js', 'js/common.js', 'js/brain.js', 'js/files.js', 'js/line.js', 'js/mic.js', 'js/mascot.js', 'js/help.js', 'js/topics.js', 'js/often.js', 'js/ways.js', 'js/icons.js', 'js/english.js', 'js/list.js', 'js/intro.js', 'js/links.js', 'js/engine.js', 'js/parts.js', 'js/translate.js', 'js/translator.js', 'js/capture.js', 'js/papers.js',
  'lib/mediabunny.js', 'lib/hb.js', 'lib/harfbuzz.js', 'lib/harfbuzz.wasm', 'fonts/Vazirmatn.woff2', 'fonts/Vazirmatn-Regular.ttf', 'img/icon.svg', 'img/icon-tiny.svg', 'img/icon-192.png'].map(f => R + f)]
self.addEventListener('install', e => { self.skipWaiting(); e.waitUntil(caches.open(NAME).then(c => c.addAll(FILES.map(f => new Request(f, { cache: 'no-cache' }))))) })
self.addEventListener('activate', e => e.waitUntil((async () => {
  // files of older versions
  if (R) { const c = await caches.open(NAME); for (const r of await c.keys()) if (r.url.includes('/releases/') && !r.url.includes(R)) await c.delete(r) }
  await self.clients.claim()
})()))
self.addEventListener('fetch', e => {
  const u = new URL(e.request.url)
  if (e.request.method != 'GET' || u.origin != location.origin || u.pathname.includes('/model/') || u.pathname.includes('/video/') || u.pathname.includes('/sound/')) return
  e.respondWith((async () => {
    const c = await caches.open(NAME)
    // what has a version in its address never changes
    if (u.pathname.includes('/releases/')) { const r = await c.match(e.request); if (r) return r }
    try {
      const r = await fetch(e.request.url, { cache: 'no-cache' })
      if (r.ok) e.waitUntil(c.put(e.request, r.clone()))
      return r
    } catch (err) {
      const r = await c.match(e.request, { ignoreSearch: true }) || (e.request.mode == 'navigate' && await c.match('./'))
      if (r) return r
      throw err
    }
  })())
})

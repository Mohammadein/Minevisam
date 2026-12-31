// Settings (localStorage) and what was said (IndexedDB); both only in this browser.
const KEY = 'minevisam'
const FIRST = {
  ui: 'fa', theme: '', lang: 'fa', english: true, words: [], persian: [], punctuation: true, lines: true, marks: false, digits: '', silence: 30,
  saving: null, // null: not decided by the user; switched on by itself on a device that cannot keep up
  slow: false, history: true, translate: false, playful: true,
  phrases: [], // five places, '' for one that is free
  helped: false, // whether the help has been offered already
  seen: false, // the opening plays by itself only once
}
let saved = {}
try { saved = JSON.parse(localStorage.getItem(KEY)) || {} } catch {}
export const S = { ...FIRST, ...saved }
export const save = () => { try { localStorage.setItem(KEY, JSON.stringify(S)) } catch {} }

const MOST = 300
let db
const open = () => db ||= new Promise((yes, no) => {
  const r = indexedDB.open(KEY, 1)
  r.onupgradeneeded = () => r.result.createObjectStore('said', { keyPath: 't' })
  r.onsuccess = () => yes(r.result)
  r.onerror = () => no(r.error)
})
const run = async (mode, f) => {
  const s = (await open()).transaction('said', mode)
  const r = f(s.objectStore('said'))
  return new Promise((yes, no) => { s.oncomplete = () => yes(r?.result); s.onerror = s.onabort = () => no(s.error) })
}
/** Newest first. */
export const said = {
  all: async () => { try { return (await run('readonly', s => s.getAll())).reverse() } catch { return [] } },
  /** n: the name of the file it came from; y: its translation, once there is one. */
  async add(x, n) {
    try {
      await run('readwrite', s => s.put({ t: Date.now(), x, n }))
      const old = (await said.all()).slice(MOST)
      if (old.length) await run('readwrite', s => { for (const o of old) s.delete(o.t) })
    } catch {}
  },
  /** Keeps the translation y beside the newest text that is x. */
  async translated(x, y) { const o = (await said.all()).find(o => o.x == x && !o.y); if (o) await said.put([{ ...o, y }]) },
  put: list => run('readwrite', s => { for (const o of list) s.put(o) }).catch(() => {}),
  remove: t => run('readwrite', s => s.delete(t)).catch(() => {}),
  clear: () => run('readwrite', s => s.clear()).catch(() => {}),
}

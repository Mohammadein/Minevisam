// The big files, for the workers: downloaded once, in parts, and kept in the browser's own store.
import MODEL from './model.js'

const CACHE = 'minevisam-model', url = f => new URL('../model/' + f, import.meta.url).href
const can = b => WebAssembly.validate(new Uint8Array(b))
const HEAD = [0, 97, 115, 109, 1, 0, 0, 0, 1, 5, 1, 96, 0, 1, 123, 3, 2, 1, 0, 10]
export const RELAXED = can([...HEAD, 15, 1, 13, 0, 65, 1, 253, 15, 65, 2, 253, 15, 253, 128, 2, 11])
export const SIMD = can([...HEAD, 10, 1, 8, 0, 65, 0, 253, 15, 253, 98, 11])

/** Private windows and plain http have no store: then a part is kept in memory for this visit. */
export const memory = new Map()
const store = async () => { try { return await self.caches?.open(CACHE) } catch { return null } }
const kept = async (c, f) => { const r = c && await c.match(url(f)); return r ? r.arrayBuffer() : memory.get(f) }

/** How many bytes of these files are here already. */
export async function have(need) {
  const c = await store()
  let n = 0
  for (const f of need) for (const [name, size] of f.parts) if (memory.has(name) || c && await c.match(url(name))) n += size
  return n
}

/** Brings what is missing; `told` hears how many bytes are here. */
export async function download(need, signal, told) {
  const c = await store(), parts = need.flatMap(f => f.parts), got = new Map()
  let shown = 0
  const tell = force => { const t = performance.now(); if (force || t - shown > 80) { shown = t; let n = 0; for (const v of got.values()) n += v; told(n) } }
  const one = async ([name, size]) => {
    if (await kept(c, name)) { got.set(name, size); return tell() }
    for (let turn = 0; ; turn++) {
      try {
        const r = await fetch(url(name), { signal })
        if (!r.ok) throw new Error('http ' + r.status)
        const b = new Uint8Array(size)
        let n = 0
        for (const rd = r.body.getReader(); ;) {
          const { done, value } = await rd.read()
          if (done) break
          if (n + value.length > size) throw new Error('not the file')
          b.set(value, n)
          got.set(name, n += value.length)
          tell()
        }
        if (n != size) throw new Error('cut short')
        try { await c.put(url(name), new Response(b)) } catch { memory.set(name, b.buffer) }
        return
      } catch (e) {
        got.set(name, 0)
        if (signal.aborted || turn > 3 || navigator.onLine === false) throw e
        await new Promise(r => setTimeout(r, 700 * 2 ** turn))
      }
    }
  }
  const queue = [...parts]
  await Promise.all([0, 1, 2].map(async () => { while (queue.length) await one(queue.shift()) }))
  tell(true)
  // parts of older versions
  if (c) { const all = new Set(Object.values(MODEL).flatMap(f => f.parts.map(([n]) => url(n)))); for (const r of await c.keys()) if (!all.has(r.url)) await c.delete(r) }
}

/** The parts of a file, unpacked, as a stream. */
export async function open(f) {
  const c = await store()
  let i = 0
  return new ReadableStream({
    async pull(s) {
      if (i == f.parts.length) return s.close()
      const b = await kept(c, f.parts[i++][0])
      if (!b) throw new Error('the store lost a part')
      s.enqueue(new Uint8Array(b))
    }
  }).pipeThrough(new DecompressionStream('gzip')).getReader()
}

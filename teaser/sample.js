// getPointAtLength begins at the start of the path each time, and a slow phone needs many seconds for all of them: each piece of the path is measured by itself
const pieces = d => {
  let x = 0, y = 0, X = 0, Y = 0; const all = []
  const line = (a, b) => { const n = hypot(a - x, b - y), p = x, q = y; if (n) all.push({ n, at: s => [p + (a - p) * s / n, q + (b - q) * s / n] }); x = a; y = b }
  for (const [, k, t] of d.matchAll(/([a-zA-Z])([^a-zA-Z]*)/g)) {
    const v = (t.match(/-?(?:\d+\.?\d*|\.\d+)(?:e-?\d+)?/g) || []).map(Number)
    if (k == 'M') { [x, y] = [X, Y] = v; for (let i = 2; i < v.length; i += 2) line(v[i], v[i + 1]) }
    else if (k == 'L') for (let i = 0; i < v.length; i += 2) line(v[i], v[i + 1])
    else if (k == 'H') v.forEach(a => line(a, y)); else if (k == 'V') v.forEach(b => line(x, b)); else if (k == 'Z') line(X, Y)
    else if (k == 'C' || k == 'A') for (let i = 0, m = k == 'C' ? 6 : 7; i < v.length; i += m) { const p = shape(`M${x} ${y}${k}${v.slice(i, i + m).join(' ')}`), n = p.getTotalLength(); all.push({ n, at: s => { const q = p.getPointAtLength(s); return [q.x, q.y] } }); [x, y] = v.slice(i + m - 2, i + m) }
    else throw new Error('path: ' + k)
  }
  return all
}
const sample = (d, n) => { const all = pieces(d), L = all.reduce((a, p) => a + p.n, 0); let i = 0, from = 0; return Array.from({ length: n }, (_, j) => { const s = L * j / (n - 1); while (i < all.length - 1 && s > from + all[i].n) from += all[i++].n; return all[i].at(min(s - from, all[i].n)) }) }

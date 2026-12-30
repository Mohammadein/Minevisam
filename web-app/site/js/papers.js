// A text as a Word file or a PDF, made here in the page.

import { isPersian, paragraphs } from './common.js'

// ------------------------------------------------ Word
const CRC = Uint32Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ n >>> 1 : n >>> 1; return n })
const crc = b => { let c = -1; for (const v of b) c = CRC[(c ^ v) & 255] ^ c >>> 8; return ~c >>> 0 }

/** A zip file without compression: enough for a few pages of text. */
function zip(files) {
  const out = [], list = []
  let at = 0
  const num = (...a) => { const b = new Uint8Array(a.reduce((s, [, n]) => s + n, 0)), v = new DataView(b.buffer); let i = 0; for (const [x, n] of a) { n == 2 ? v.setUint16(i, x, true) : v.setUint32(i, x, true); i += n } return b }
  const add = b => { out.push(b); at += b.length }
  for (const [name, text] of files) {
    const f = new TextEncoder().encode(name), b = new TextEncoder().encode(text), sum = crc(b), from = at
    // 0x5c21: a fixed date (2026-01-01), as the time is not needed
    const head = [[20, 2], [0x800, 2], [0, 2], [0, 2], [0x5c21, 2], [sum, 4], [b.length, 4], [b.length, 4], [f.length, 2], [0, 2]]
    add(num([0x04034b50, 4], ...head)); add(f); add(b)
    list.push(num([0x02014b50, 4], [20, 2], ...head, [0, 2], [0, 2], [0, 2], [0, 4], [from, 4]), f)
  }
  const from = at
  list.forEach(add)
  add(num([0x06054b50, 4], [0, 2], [0, 2], [files.length, 2], [files.length, 2], [at - from, 4], [from, 4], [0, 2]))
  return out
}

const xml = t => t.replace(/[\u0000-\u001f\ufffe\uffff]/g, '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')

/** Word has to be told which parts are Latin; the marks around them belong to the Persian. */
function runs(p, rtl) {
  if (!rtl) return [[p, false]]
  const all = []
  let at = 0
  for (const m of p.matchAll(/[A-Za-z][A-Za-z0-9'’.@/_-]*(?: +[A-Za-z0-9][A-Za-z0-9'’.@/_-]*)*|[0-9]+(?:[.,:/-][0-9]+)*%?/g)) {
    const t = m[0].replace(/[.\-'’/]+$/, '')
    if (m.index > at) all.push([p.slice(at, m.index), true])
    all.push([t, false])
    at = m.index + t.length
  }
  if (at < p.length) all.push([p.slice(at), true])
  return all
}

/** docs: [{ name, text }]; a name becomes a heading. */
export function word(docs) {
  const w = 'xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"', pack = 'http://schemas.openxmlformats.org/package/2006'
  const doc = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships', kind = 'application/vnd.openxmlformats-officedocument.wordprocessingml'
  // a name stands on the side of its text
  const line = (p, head, rtl = isPersian(p)) => {
    const big = head ? '<w:b/><w:bCs/><w:sz w:val="30"/><w:szCs w:val="30"/>' : ''
    return `<w:p><w:pPr>${head ? '<w:keepNext/>' : ''}${rtl ? '<w:bidi/>' : ''}${head ? '<w:spacing w:before="360"/>' : ''}</w:pPr>${runs(p, rtl && (!head || RTL.test(p))).map(([t, right]) => `<w:r><w:rPr>${big}${right ? '<w:rtl/>' : ''}</w:rPr><w:t xml:space="preserve">${xml(t)}</w:t></w:r>`).join('')}</w:p>`
  }
  const body = docs.map(d => (d.name ? line(d.name, true, isPersian(d.text)) : '') + paragraphs(d.text).map(p => line(p)).join('')).join('')
  const files = [
    ['[Content_Types].xml', `<Types xmlns="${pack}/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="${kind}.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="${kind}.styles+xml"/></Types>`],
    ['_rels/.rels', `<Relationships xmlns="${pack}/relationships"><Relationship Id="rId1" Type="${doc}/officeDocument" Target="word/document.xml"/></Relationships>`],
    ['word/_rels/document.xml.rels', `<Relationships xmlns="${pack}/relationships"><Relationship Id="rId1" Type="${doc}/styles" Target="styles.xml"/></Relationships>`],
    ['word/styles.xml', `<w:styles ${w}><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Calibri" w:hAnsi="Calibri" w:cs="Tahoma"/><w:sz w:val="24"/><w:szCs w:val="24"/><w:lang w:val="en-US" w:bidi="fa-IR"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="200" w:line="360" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults><w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/></w:style></w:styles>`],
    ['word/document.xml', `<w:document ${w}><w:body>${body}<w:sectPr><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1440" w:right="1440" w:bottom="1440" w:left="1440" w:header="708" w:footer="708" w:gutter="0"/>${isPersian(docs.map(d => d.text).join(' ')) ? '<w:bidi/>' : ''}</w:sectPr></w:body></w:document>`],
  ].map(([n, x]) => [n, '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>\n' + x])
  return new Blob(zip(files), { type: kind + '.document' })
}

// ------------------------------------------------ PDF
// The browser itself lays the text out (lines, and the order of Persian and English), and HarfBuzz gives the joined
// letters of each piece. So the file holds real text: sharp, and it can be searched and copied.
const W = 595, H = 842, EDGE = 62, SIZE = 12.5, BIG = 8 // laid out 8 times larger, so that nothing is rounded
let tools
const need = () => tools ||= (async () => {
  const [hb, ttf] = await Promise.all([import('../lib/hb.js'), fetch(new URL('../fonts/Vazirmatn-Regular.ttf', import.meta.url)).then(r => { if (!r.ok) throw new Error('font'); return r.arrayBuffer() })])
  const face = new hb.Face(new hb.Blob(ttf)), font = new hb.Font(face)
  document.fonts.add(await new FontFace('Paper', ttf.slice(0)).load())
  return { hb, font, upem: face.upem, ttf: new Uint8Array(ttf) }
})().catch(e => { tools = null; throw e })

const deflate = async b => new Uint8Array(await new Response(new Blob([b]).stream().pipeThrough(new CompressionStream('deflate'))).arrayBuffer())
const hex = n => n.toString(16).padStart(4, '0')
const RTL = /[\u0590-\u08ff\ufb1d-\ufdff\ufe70-\ufefc]/, MIRROR = { '(': ')', ')': '(', '[': ']', ']': '[', '{': '}', '}': '{', '«': '»', '»': '«', '<': '>', '>': '<' }
const PIECE = /[\u0610-\u061a\u0620-\u065f\u066e-\u06d3\u06d5-\u06ef\u06fa-\u06ff\u0750-\u08ff\u200c\u200d\ufb50-\ufdff\ufe70-\ufefc]+|[A-Za-z\u00c0-\u024f\u0300-\u036f]+|[0-9]+|[\u06f0-\u06f9]+|[\u0660-\u0669]+|[\s\S]/gu

/** Whether the bracket at i of a Persian paragraph stands as in English: the browser's own rule (Unicode bidi, N0 to N2). */
function english(p, i) {
  const last = t => t.match(/\p{L}(?=\P{L}*$)/u)?.[0], next = t => t.match(/\p{L}/u)?.[0], left = c => !!c && !RTL.test(c)
  const c = p[i], other = MIRROR[c], open = '([{'.includes(c), by = open ? 1 : -1
  if ('()[]{}'.includes(c)) for (let j = i + by, deep = 1; p[j]; j += by) {
    deep += p[j] == c ? 1 : p[j] == other ? -1 : 0
    if (deep) continue
    const [a, z] = open ? [i, j] : [j, i], inside = p.slice(a + 1, z), before = left(last(p.slice(0, a)))
    if (RTL.test(inside)) return false
    if (/[\p{L}0-9]/u.test(inside)) return before
    break
  }
  return left(last(p.slice(0, i))) && left(next(p.slice(i + 1)))
}

/** docs: as for word. */
export async function pdf(docs) {
  const { hb, font, upem, ttf } = await need()
  const sheet = document.createElement('div')
  sheet.style.cssText = `position:absolute;visibility:hidden;left:0;top:0;width:${(W - 2 * EDGE) * BIG}px;font:400 ${SIZE * BIG}px/1.85 Paper;letter-spacing:0;overflow-wrap:anywhere;contain:strict;height:9px;overflow:hidden;text-align:start;font-synthesis:none`
  document.body.append(sheet)
  const glyphs = new Map(), pages = []
  try {
    // where the letters stand in their line
    sheet.innerHTML = '<p style="margin:0">ا<i style="display:inline-block;width:1px;height:0"></i></p>'
    const range = document.createRange()
    range.selectNodeContents(sheet.firstChild.firstChild)
    const base = sheet.querySelector('i').getBoundingClientRect().bottom - range.getBoundingClientRect().top

    let ops = [], y = EDGE // of the paper, from the top
    const turn = () => { pages.push(ops); ops = []; y = EDGE }
    const all = docs.flatMap(d => [...d.name ? [[d.name, 17, isPersian(d.text)]] : [], ...paragraphs(d.text).map(p => [p, SIZE])])
    for (const [p, size, right] of all) {
      const rtl = isPersian(p), head = size != SIZE, k = size / upem, el = document.createElement('p')
      el.style.margin = 0
      el.style.fontSize = size * BIG + 'px'
      el.dir = rtl ? 'rtl' : 'ltr'
      if (right !== undefined) el.style.textAlign = right ? 'right' : 'left'
      el.textContent = p
      sheet.replaceChildren(el)
      const node = el.firstChild, box = el.getBoundingClientRect(), left = sheet.getBoundingClientRect().left, step = size * 1.85
      if (head && y > EDGE) y += 16
      // a name does not stay alone at the end of a page
      if (head && y + box.height / BIG + 3 * SIZE * 1.85 > H - EDGE) turn()
      ops.push(`/F ${size} Tf`)
      let from = 0 // the first line of the paragraph on this page
      const put = (t, i) => {
        range.setStart(node, i)
        range.setEnd(node, i + t.length)
        const rs = [...range.getClientRects()].filter(r => r.width > 0)
        if (!rs.length) return
        if (rs.length > 1 && [...t].length > 1) { for (const ch of t) { put(ch, i); i += ch.length } return }
        const r = rs[0], line = Math.round((r.top - box.top) / (step * BIG))
        while (y + (line - from + 1) * step > H - EDGE) { turn(); from = line; ops.push(`/F ${size} Tf`) }
        const x = EDGE + (r.left - left) / BIG, at = H - (y + (line - from) * step + ((r.top - box.top) / BIG - line * step) + base * size / SIZE / BIG)
        let own = RTL.test(t)
        if (MIRROR[t] && rtl && !english(p, i)) t = MIRROR[t]
        const b = new hb.Buffer()
        b.addText(t)
        b.guessSegmentProperties()
        b.setDirection(own && !/^[\u06f0-\u06f9\u0660-\u0669]/.test(t) ? hb.Direction.RTL : hb.Direction.LTR)
        hb.shape(font, b)
        const gs = b.getGlyphInfos(), ps = b.getGlyphPositions(), starts = [...new Set(gs.map(g => g.cluster))].sort((a, z) => a - z), seen = new Set()
        let pen = 0, last = null, run = ''
        const flush = () => { if (run) ops.push(`1 0 0 1 ${last} Tm <${run}> Tj`); run = '' }
        gs.forEach((g, n) => {
          const o = ps[n], id = g.codepoint, own = t.slice(g.cluster, starts[starts.indexOf(g.cluster) + 1] ?? t.length)
          if (!glyphs.has(id)) glyphs.set(id, { w: Math.round(font.glyphHAdvance(id) * 1000 / upem), u: seen.has(g.cluster) ? '' : own })
          seen.add(g.cluster)
          const plain = !o.xOffset && !o.yOffset && Math.abs(o.xAdvance - font.glyphHAdvance(id)) < 1
          if (!plain) flush()
          if (!run) last = `${(x + (pen + o.xOffset) * k).toFixed(2)} ${(at + o.yOffset * k).toFixed(2)}`
          run += hex(id)
          if (!plain) flush()
          pen += o.xAdvance
        })
        flush()
      }
      for (const m of p.matchAll(PIECE)) put(m[0], m.index)
      y += (Math.round(box.height / (step * BIG)) - from) * step + 9
    }
    if (ops.length || !pages.length) turn()
  } finally { sheet.remove() }
  return new Blob([await bytes(pages, glyphs, ttf)], { type: 'application/pdf' })
}

async function bytes(pages, glyphs, ttf) {
  const out = [], at = []
  let n = 0
  const add = b => { b = typeof b == 'string' ? new TextEncoder().encode(b) : b; out.push(b); n += b.length }
  const obj = async (id, dict, stream) => {
    at[id] = n
    add(`${id} 0 obj\n`)
    if (stream) { const raw = typeof stream == 'string' ? new TextEncoder().encode(stream) : stream, z = await deflate(raw); add(`<<${dict}/Length ${z.length}/Filter/FlateDecode>>\nstream\n`); add(z); add('\nendstream') } else add(`<<${dict}>>`)
    add('\nendobj\n')
  }
  const v = new DataView(ttf.buffer, ttf.byteOffset), table = tag => { for (let i = 0; i < v.getUint16(4); i++) { const e = 12 + i * 16; if (String.fromCharCode(...ttf.subarray(e, e + 4)) == tag) return v.getUint32(e + 8) } }
  const head = table('head'), hhea = table('hhea'), s = 1000 / v.getUint16(head + 18), box = [36, 38, 40, 42].map(i => Math.round(v.getInt16(head + i) * s)).join(' ')
  add('%PDF-1.5\n%\xe2\xe3\xcf\xd3\n')
  const ids = [...glyphs].sort((a, b) => a[0] - b[0]), kids = pages.map((_, i) => 8 + 2 * i)
  await obj(1, '/Type/Catalog/Pages 2 0 R')
  await obj(2, `/Type/Pages/Count ${pages.length}/Kids[${kids.map(i => i + ' 0 R').join(' ')}]`)
  await obj(3, '/Type/Font/Subtype/Type0/BaseFont/AAAAAA+Vazirmatn/Encoding/Identity-H/DescendantFonts[4 0 R]/ToUnicode 7 0 R')
  await obj(4, `/Type/Font/Subtype/CIDFontType2/BaseFont/AAAAAA+Vazirmatn/CIDSystemInfo<</Registry(Adobe)/Ordering(Identity)/Supplement 0>>/FontDescriptor 5 0 R/CIDToGIDMap/Identity/DW 0/W[${ids.map(([id, g]) => `${id}[${g.w}]`).join('')}]`)
  await obj(5, `/Type/FontDescriptor/FontName/AAAAAA+Vazirmatn/Flags 4/FontBBox[${box}]/ItalicAngle 0/Ascent ${Math.round(v.getInt16(hhea + 4) * s)}/Descent ${Math.round(v.getInt16(hhea + 6) * s)}/CapHeight 700/StemV 80/FontFile2 6 0 R`)
  await obj(6, `/Length1 ${ttf.length}`, ttf)
  const map = ids.filter(([, g]) => g.u).map(([id, g]) => `<${hex(id)}> <${[...Array(g.u.length)].map((_, i) => hex(g.u.charCodeAt(i))).join('')}>`)
  let cmap = '/CIDInit /ProcSet findresource begin 12 dict begin begincmap /CMapName /U def /CMapType 2 def /CIDSystemInfo <</Registry(Adobe)/Ordering(UCS)/Supplement 0>> def 1 begincodespacerange <0000> <ffff> endcodespacerange\n'
  for (let i = 0; i < map.length; i += 100) cmap += `${Math.min(100, map.length - i)} beginbfchar\n${map.slice(i, i + 100).join('\n')}\nendbfchar\n`
  await obj(7, '', cmap + 'endcmap CMapName currentdict /CMap defineresource pop end end')
  for (const [i, ops] of pages.entries()) {
    await obj(kids[i], `/Type/Page/Parent 2 0 R/MediaBox[0 0 ${W} ${H}]/Resources<</Font<</F 3 0 R>>>>/Contents ${kids[i] + 1} 0 R`)
    await obj(kids[i] + 1, '', `BT\n${ops.join('\n')}\nET`)
  }
  const xref = n
  add(`xref\n0 ${at.length}\n0000000000 65535 f \n${at.slice(1).map(a => String(a).padStart(10, '0') + ' 00000 n \n').join('')}trailer\n<</Size ${at.length}/Root 1 0 R>>\nstartxref\n${xref}\n%%EOF\n`)
  return new Blob(out)
}

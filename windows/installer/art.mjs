// Writes the pictures of the setup as web pages, from the same character and logo as the app; any browser turns them into art/*.png
// (328x628 and 174x174, on a transparent page). Only needed when one of those changes.
//   node windows/installer/art.mjs <folder>
import { readFileSync, writeFileSync } from 'node:fs'
import { draw, STILL } from '../../design/mascot.js'

const word = readFileSync(new URL('../../logo/word-on-dark.svg', import.meta.url), 'utf8')
const icon = readFileSync(new URL('../../logo/icon-dark-rounded.svg', import.meta.url), 'utf8')
const page = (w, h, body) => `<body style="margin:0;width:${w}px;height:${h}px;position:relative;overflow:hidden;background:transparent">${body}</body>`
const side = color => page(328, 628, `<div style="position:absolute;inset:0;background:${color}"></div>
  <svg style="position:absolute;left:54px;top:96px" width="220" height="220" viewBox="-22 -22 44 44">${draw(STILL)}</svg>
  <div style="position:absolute;left:44px;top:360px;width:240px">${word.replace('<svg ', '<svg width="240" ')}</div>`)
const out = process.argv[2]
writeFileSync(out + '/side-light.html', side('#0E1512'))
writeFileSync(out + '/side-dark.html', side('#1A2520'))
writeFileSync(out + '/small.html', page(174, 174, `<div style="position:absolute;left:14px;top:22px">${icon.replace('<svg ', '<svg width="136" height="136" ')}</div>`))

// The icons the app uses (R.drawable.i_*), from design/icons/icons.json. Run again when one is added: node android/icons.mjs
import { mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs'

const at = p => new URL(p, import.meta.url)
const all = JSON.parse(readFileSync(at('../design/icons/icons.json'), 'utf8'))
const code = at('app/src/main/java/ir/minevisamapp/'), to = at('app/src/main/res/drawable/')
const used = new Set(readdirSync(code).flatMap(f => [...readFileSync(new URL(f, code), 'utf8').matchAll(/R\.drawable\.i_(\w+)/g)].map(m => m[1])))
mkdirSync(to, { recursive: true })
for (const f of readdirSync(to)) if (f.startsWith('i_')) rmSync(new URL(f, to))
for (const name of [...used].sort()) {
  if (!all[name]) throw new Error(`no icon "${name}"`)
  writeFileSync(new URL(`i_${name}.xml`, to), `<?xml version="1.0" encoding="utf-8"?>
<!-- made by android/icons.mjs -->
<vector xmlns:android="http://schemas.android.com/apk/res/android" android:width="22dp" android:height="22dp" android:viewportWidth="24" android:viewportHeight="24">
    <path android:pathData="${all[name]}" android:strokeColor="#FFFFFFFF" android:strokeWidth="1.8" android:strokeLineCap="round" android:strokeLineJoin="round" />
</vector>
`)
}
console.log(`${used.size} icons`)

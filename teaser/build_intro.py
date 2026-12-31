"""Writes web/intro.js: the drawing code of web-scenes.html (the fourth version of teaser.html, which has other things to eat since) and the doubtful word of teaser.html, inside a player that fits any window. python build_intro.py"""
import pathlib, re
H = pathlib.Path(__file__).parent; s = (H / 'web-scenes.html').read_text(encoding='utf8'); s = s[s.index('const { sin, cos'):s.index('</script>')]
def cut(a, b): i = s.index(a); return s[i:s.index(b, i)]
def r(t, *all):
    for a, b in all:
        assert t.count(a) == 1, (t.count(a), a); t = t.replace(a, b)
    return t
base = cut('const { sin, cos', '// ---------- rivals')
base = base.replace('const el = d =>', 'const shape = d =>').replace('= el(d)', '= shape(d)').replace('el(d).get', 'shape(d).get')
base = r(base, ("if (pr) { c.strokeStyle = p.col; c.lineWidth = w; c.beginPath(); c.moveTo(...pr); c.lineTo(x, y); c.stroke() } pr = [x, y]", "stroke(pr, x, y, p.col, w); pr = [x, y]"),
    ("  if (o.pen && pr)", "  flush()\n  if (o.pen && pr)"),
    ("/** the logo creature.", "// neighbours of one colour and width are drawn in one go\nlet run = null\nconst flush = () => { if (run) c.stroke(); run = null }\nconst stroke = (a, x, y, col, w) => { if (!a) return; w = Math.round(w * 4) / 4; if (run?.[0] != col || run[1] != w) { flush(); run = [col, w]; c.strokeStyle = col; c.lineWidth = w; c.lineJoin = 'round'; c.beginPath(); c.moveTo(...a) } c.lineTo(x, y) }\n\n/** the logo creature."))
i = base.index('const sample = '); base = base[:i] + (H / 'sample.js').read_text(encoding='utf8').rstrip() + base[base.index('\n', i):]
opening = cut('// ---------- rivals', '// ---------- the line that becomes everything')
opening = r(opening, ("const RIVALS = [[", "const RIVALS = o.rivals ? [["), ("'#6fd0ff']]", "'#6fd0ff']] : tr([['net', 'اینترنت'], ['card', 'اشتراک ماهانه'], ['user', 'ثبت‌نام'], ['ad', 'تبلیغ'], ['limit', 'محدودیت زمانی']], [['net', 'Internet'], ['card', 'Subscription'], ['user', 'Sign up'], ['ad', 'Ads'], ['limit', 'Time limits']]).map((x, i) => [...x, [10, 12, 13, 14, 15][i], [2, 1.5, 1, 1, 1][i], ['#8fa99b', '#c9a227', '#6d8fd6', '#d67a4a', '#a88bd8'][i]])"),
    ("for (const k of [...RIVALS.map(r => r[0]), 'wispr']) { img[k] = new Image(); img[k].src = `logos/${k}.jpg` }", "if (o.rivals) for (const k of [...RIVALS.map(r => r[0]), 'wispr']) { img[k] = new Image(); img[k].src = o.logos + k + '.jpg' }"),
    ("c.drawImage(img[k], -h, -h, s, s)", "img[k] ? c.drawImage(img[k], -h, -h, s, s) : drawn(k, s)"),
    ("c.translate(W / 2 + sin(b * 61) * sh, 900 + cos(b * 53) * sh)", "c.translate(CX + sin(b * 61) * sh, OY + cos(b * 53) * sh)"),
    ("mix(mix(790, 560, inx)", "mix(mix(wide ? 1060 : 790, 560, inx)"), ("mix(800, 478, inx)", "mix(wide ? 1100 : 800, 478, inx)"),
    ("c.fillText('Wispr Flow', px, -124)", "c.fillText(o.rivals ? 'Wispr Flow' : tr('تایپ با انگشت', 'Typing by hand'), px, -124)"),
    ("creature({ written", "creature({ written"),
    ("say('گشنمه…'", "say(tr('گشنمه…', 'Hungry…')"), ("say('به‌به!'", "say(tr('به‌به!', 'Oh, yum!')"), ("say('آخیش…'", "say(tr('آخیش…', 'Ahh…')"),
    ("c.translate(W / 2, 1450); c.scale(.85", "c.translate(wide ? CX - DIR * -690 * (o.lang == 'en' ? 1 : -1) * -1 : CX, wide ? 960 : 1450); c.scale(.85"),
    ("c.direction = 'rtl'; c.fillText(s, 0, 0)", "c.direction = tr('rtl', 'ltr'); c.fillText(s, 0, 0)"))
opening = opening.replace("c.translate(wide ? CX - DIR * -690 * (o.lang == 'en' ? 1 : -1) * -1 : CX", "c.translate(wide ? CX - 690 : CX")
shapes = cut('const N = 360', '// [beat, shape, y, stroke]')
T = (H / 'teaser.html').read_text(encoding='utf8'); i = T.index('// ---------- a doubtful word'); doubt = r(T[i:T.index('// [beat, shape, y, stroke', i)], ("'✓ همین درسته'", "tr('✓ همین درسته', '\u2066✓ It is right\u2069')"), ("col: MUT, head: false }", "col: MUT, head: false, dir: 'rtl' }"))
mic = cut('function mic(', 'function chip('); chip = r(cut('function chip(', 'function scenes('), ("dir = 'rtl' } = {}", "dir = tr('rtl', 'ltr') } = {}"))
write = cut('/** words come one by one', 'const sub = ')
write = r(write, ("dir = 'rtl', w0", "dir = tr('rtl', 'ltr'), head = true, w0"),
    ("if (b < a || b > z) return; let k = 0;", "if (b < a || b > z) return; let k = 0; const side = wide && head; if (side) y = head === true ? 960 + size * .35 - (lines.length - 1) * size * lead / 2 : head;"),
    ("let x = W / 2 + (dir == 'rtl' ? 1 : -1) * total / 2;", "let x = side ? CX - DIR * 880 : CX + (dir == 'rtl' ? 1 : -1) * total / 2;"))
view = cut("  if (b >= 32 && b < 36) {", "  write(['*انگلیسی'")
view = r(view, ("['تلگرام', 'واتساپ', 'ایمیل', 'ورد']", "tr(['تلگرام', 'واتساپ', 'ایمیل', 'ورد'], ['Telegram', 'WhatsApp', 'Email', 'Word'])"),
    ("c.direction = 'rtl'; c.textAlign = 'right'; c.fillStyle = MUT; c.fillText(ap, W / 2 + 420,", "c.direction = tr('rtl', 'ltr'); c.textAlign = tr('right', 'left'); c.fillStyle = MUT; c.fillText(ap, CX - DIR * 420,"),
    ("'سلام، پنج دقیقه دیگه می‌رسم'", "tr('سلام، پنج دقیقه دیگه می‌رسم', 'Hi, there in five minutes')"), ("c.fillText(s, W / 2 + 385, 948)", "c.fillText(s, CX - DIR * 385, 948)"),
    ("c.fillRect(W / 2 + 385 - c.measureText(s).width - (n ? 14 : 0), 895, 5, 70)", "c.fillRect(CX - DIR * (385 - c.measureText(s).width - (n ? 14 : 0)) - 2, 895, 5, 70)"))
files = cut("  if (b >= 44.4 && b < 48) [", "  write(['*صدای خود گوشی'")
files = r(files, ("['ویس تلگرام', 'پادکست', 'ویدیو']", "tr(['ویس تلگرام', 'پادکست', 'ویدیو'], ['Voice message', 'Podcast', 'Video'])"), ("c.fillRect(330 - 660 * f, -48, 660 * f, 96)", "c.fillRect(DIR < 0 ? 330 - 660 * f : -330, -48, 660 * f, 96)"),
    ("c.direction = 'rtl'; c.textAlign = 'right'; c.fillText(s, 285, 15); c.textAlign = 'left'; c.direction = 'ltr';", "c.direction = tr('rtl', 'ltr'); c.textAlign = tr('right', 'left'); c.fillText(s, -DIR * 285, 15); c.textAlign = 'left'; c.direction = 'ltr'; c.translate(tr(0, 510), 0);"),
    ("(floor(f * 100) + '٪').replace(/\\d/g, d => '۰۱۲۳۴۵۶۷۸۹'[d])", "tr((floor(f * 100) + '٪').replace(/\\d/g, d => '۰۱۲۳۴۵۶۷۸۹'[d]), floor(f * 100) + '%')"))
sound = cut("  if (b >= 48 && b < 50) {", "  write(['یه منو *دور")
menu = cut("  if (b >= 50 && b < 52) {", "  write(['جمله‌های *همیشگیت'")
menu = r(menu, ("'کپی'", "tr('کپی', 'Copy')"), ("'عبارت‌ها'", "tr('عبارت‌ها', 'Phrases')"), ("'زبان'", "tr('زبان', 'Language')"), ("'ترجمه'", "tr('ترجمه', 'Translate')"), ("'فرستادن'", "tr('فرستادن', 'Share')"))
js = (H / 'intro.src.js').read_text(encoding='utf8')
for k, v in dict(BASE=base, OPENING=opening, SHAPES=shapes, DOUBT=doubt, WRITE=write, MIC=mic + chip, VIEW=view, FILES=files, SOUND=sound, MENU=menu).items(): js = r(js, (f'//@{k}@', v.rstrip().replace('W / 2', 'CX')))
js = re.sub(r"(px) V([`'])", r"\1 ${F}\2", js); js = re.sub(r"'(\d+ \d+px) \$\{F\}'", r"`\1 ${F}`", js)
(H / 'web/intro.js').write_text(js, encoding='utf8', newline='\n'); print(len(js))

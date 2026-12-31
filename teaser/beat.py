"""The music and all sounds of the teaser, made here from nothing (no samples): out/beat.wav. 120 beats a minute, the same beats as in teaser.html.
python beat.py web: the music of the website's opening, out/beat-web.wav, where the keyboard has no beats of its own."""
import numpy as np, wave, pathlib, sys
WEB = 'web' in sys.argv; KEYS = 0 if WEB else 4; DOUBT = 8  # beats of the keyboard, and of the doubtful word
SR = 48000; B = .5; END = 66.5 + KEYS + DOUBT; SH = 0; LEAD = 4; n = int((END + LEAD) * B * SR); rng = np.random.default_rng(7)
dry = np.zeros((n + SR * 3, 2)); duck = dry.copy(); wet = np.zeros(n + SR * 3)
def put(x, beat, g=1., pan=0., rev=0., bus=None):
    i = int((beat + SH + LEAD) * B * SR); x = x[:len(dry) - i]; b = dry if bus is None else bus
    b[i:i + len(x), 0] += x * g * min(1, 1 - pan); b[i:i + len(x), 1] += x * g * min(1, 1 + pan); wet[i:i + len(x)] += x * g * rev
T = lambda s: np.arange(int(s * SR)) / SR
ph = lambda f: 2 * np.pi * np.cumsum(f) / SR
def noise(s, lo, hi):
    k = int(s * SR); F = np.fft.rfft(rng.standard_normal(k)); f = np.fft.rfftfreq(k, 1 / SR); F *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4); x = np.fft.irfft(F, k); return x / np.abs(x).max()
hz = lambda m: 440 * 2 ** ((m - 69) / 12)
def fade(x, a=.002, r=.01):
    x = x.copy(); a = int(a * SR); r = int(r * SR); x[:a] *= np.linspace(0, 1, a); x[-r:] *= np.linspace(1, 0, r); return x
def kick():
    t = T(.38); return fade(np.sin(ph(48 + 130 * np.exp(-t * 38))) * np.exp(-t * 9) + .3 * noise(.38, 2000, 9000) * np.exp(-t * 300))
def clap():
    t = T(.25); e = sum(np.exp(-np.maximum(t - d, 0) * (120 if d < .02 else 24)) * (t >= d) for d in (0, .01, .021)); return fade(noise(.25, 900, 6500) * e * .5)
def hat(o=False):
    t = T(.2 if o else .06); return fade(noise(len(t) / SR, 7000, 16000) * np.exp(-t * (18 if o else 70)))
def tom(lo):  # a goblet drum: "tom" in the middle, "bak" at the rim
    if lo: t = T(.35); return fade(np.sin(ph(92 + 50 * np.exp(-t * 40))) * np.exp(-t * 13) + .15 * noise(.35, 300, 3000) * np.exp(-t * 90))
    t = T(.12); return fade((np.sin(2 * np.pi * 430 * t) * .5 + np.sin(2 * np.pi * 835 * t) * .3 + .7 * noise(.12, 1500, 7000)) * np.exp(-t * 55))
def pluck(m, s=1.1, br=.5):  # a struck string, three of them a little out of tune, like a santur
    o = np.zeros(int(s * SR))
    for d in (-.06, 0, .07):
        p = int(SR / hz(m + d)); x = np.zeros(len(o)); buf = rng.uniform(-1, 1, p); buf = br * buf + (1 - br) * np.roll(buf, 1)
        k = 0
        while k < len(o): z = min(p, len(o) - k); x[k:k + z] = buf[:z]; buf = .996 * (.5 * buf + .5 * np.roll(buf, 1)); k += p
        o += x
    return fade(o / 3 * np.exp(-T(s) * 2.2), .001, .05)
def bass(m, s=.22):
    t = T(s); f = hz(m); x = sum(np.sin(2 * np.pi * f * k * t) / k * np.exp(-t * k * 3) for k in range(1, 9)); return fade(np.tanh(x * 1.3) * np.exp(-t * 3), .004, .03)
def pad(ms, s):
    t = T(s); x = sum(np.sin(2 * np.pi * hz(m) * (1 + d) * k * t + rng.uniform(0, 6)) / k ** 1.6 for m in ms for d in (-.003, .003) for k in range(1, 7)); return fade(x / len(ms) / 4, .08, .15)
def pop(f=500, up=2.2, s=.11): t = T(s); return fade(np.sin(ph(f * (1 + (up - 1) * t / s))) * np.exp(-t * 22))
def whoosh(s, rise=True, lo=400, hi=5000): t = T(s) / s; e = t ** 2.2 if rise else (1 - t) ** 2; x = noise(s, lo, hi); return fade(x * e, .005, .02)
def chomp(big=1.):
    t = T(.3); x = 1.1 * np.sin(ph(65 + 190 * np.exp(-t * 45))) * np.exp(-t * 14)
    for d, g in ((0, 1), (.035, .7), (.075, .55), (.12, .35)): x += g * noise(.3, 700, 5200) * np.exp(-np.maximum(t - d, 0) * 85) * (t >= d) * .8
    return fade(x) * big
def gulp(): t = T(.28); return fade(np.sin(ph(330 * np.exp(-t * 6) + 70 + 160 * np.exp(-((t - .17) / .03) ** 2))) * np.sin(np.pi * t / .28) ** .6)
def burp():
    t = T(.5); f = 88 - 26 * t + 7 * np.sin(2 * np.pi * 23 * t) + 5 * np.repeat(rng.standard_normal(100), len(t) // 100 + 1)[:len(t)]; p = ph(f) / (2 * np.pi) % 1; x = np.exp(-p * 7) * np.sin(2 * np.pi * p * 5.4) + .6 * np.exp(-p * 5) * np.sin(2 * np.pi * p * 11)
    return fade(x * np.minimum(t * 30, 1) * np.minimum((.5 - t) * 9, 1))
tick = lambda: fade(noise(.025, 2500, 9000) * np.exp(-T(.025) * 220))
def tone(f, s, cut, q=0):  # a bright saw whose lid closes: cut(t) is the edge in Hz
    t = T(s); c = cut(t); x = np.zeros(len(t)); p0 = 2 * np.pi * f * t
    for k in range(1, int(min(70, 11000 / f)) + 1): x += np.sin(p0 * k) / k / (1 + (f * k / c) ** 4) * (1 + q * np.exp(-((f * k / c - 1) / .25) ** 2))
    return x
def growl(m, s=.24):  # the bass: a saw with a biting edge and a clean floor under it
    f = hz(m); t = T(s); x = np.tanh(1.8 * tone(f, s, lambda t: 220 + 1900 * np.exp(-t * 13), 1.5)) * .75 + .8 * np.sin(2 * np.pi * f * t); return fade(x * np.exp(-t * 2.2), .003, .03)
def stab(ms, s=.26, bright=6500):  # many saws at once, short
    x = sum(tone(hz(m) * (1 + d), s, lambda t: 500 + bright * np.exp(-t * 9), .6) for m in ms for d in (-.006, 0, .007)); return fade(np.tanh(x / len(ms) / 1.6) * np.exp(-T(s) * 5), .002, .04)
def lead(m, s=.3):
    x = tone(hz(m) * 1.004, s, lambda t: 1200 + 7000 * np.exp(-t * 7), .8) + tone(hz(m) * .996, s, lambda t: 1200 + 7000 * np.exp(-t * 7), .8) + .6 * tone(hz(m - 12), s, lambda t: 2500 + 0 * t); return fade(np.tanh(x * .7) * np.exp(-T(s) * 3.5), .003, .05)
def hey(s=.26):  # a small crowd
    t = T(s); o = np.zeros(len(t))
    for v in range(7):
        f0 = (150, 175, 196, 220, 262, 300, 330)[v] * (1 + .12 * np.exp(-t * 18) - .25 * t); p = ph(f0) + v
        for k in range(1, 22): f = f0.mean() * k; o += np.sin(p * k) * (np.exp(-((f - 560) / 160) ** 2) + .8 * np.exp(-((f - 1850) / 260) ** 2) + .4 * np.exp(-((f - 2600) / 300) ** 2) + .03)
    o = o / np.abs(o).max() + .25 * noise(s, 1200, 6000) * np.exp(-t * 25); return fade(o * np.minimum(t * 60, 1) * np.exp(-t * 7), .004, .05)
def snare():
    t = T(.22); return fade((np.sin(ph(190 + 90 * np.exp(-t * 50))) * np.exp(-t * 22) + .9 * noise(.22, 1500, 11000) * np.exp(-t * 20)) * .7)
kicks = []
def boom(b, g=.95): kicks.append(b + SH); put(K, b, g)
def fill(b, n, g=.3):
    for i in range(n): put(SN if i % 2 == 0 or i > n - 4 else TM, b + i * .25, g * (.55 + .6 * i / n), .25 * (-1) ** i, .1)
SN, HEY = snare(), hey()
K, C, HT, HO, TM, BK = kick(), clap(), hat(), hat(True), tom(True), tom(False)

# ---- -4..4: the pen writes, the strings follow it down ----
t = T(6.8 * B); put(fade(noise(6.8 * B, 1800, 6000) * (.35 + .65 * np.abs(np.sin(2 * np.pi * 3.4 * t))) * .8), -3.8, .07)
for i, m in enumerate([86, 0, 82, 81, 78, 0, 81, 82, 81, 0, 78, 75, 78, 74]):
    if m: put(pluck(m), -4 + i * .5, .5, .3 * (-1) ** i, .4)
for b, f in ((2.55, 420), (3, 640), (3.25, 720), (3.5, 520)): put(pop(f), b, .5, 0, .3)
put(pluck(62, 2), 3.5, .5, 0, .5)
def pulse(b, root, g=1.):  # one eighth of THE beat: a drum on every beat, the bass on every eighth, a rim between. It never stops until beat 56
    k = b % 1
    if k == 0: boom(b, .9 * g)
    else: put(HT, b, .24 * g, .3)
    put(growl(root, .15), b, .5 * g, 0, 0, duck); put(BK, b + .25, .34 * g, -.3, .1)
for i in range(14):  # it grows while the pen writes
    b = -4 + i * .5; put(growl(38 if i % 8 < 6 else 39, .15), b, .16 + .024 * i, 0, 0, duck)
    if i % 2 == 0: boom(b, .4 + .035 * i)
    elif i > 3: put(HT, b, .1 + .012 * i, .3)
    if i > 7: put(BK, b + .25, .3, -.3, .1)
fill(2, 5, .3); put(HEY, 3.5, .5, 0, .3)
# ---- 4..8: the eyes ----
for b in (4, 4.25, 4.5, 4.75): put(pop(700, 1.3, .06), b, .3)
put(pop(260, 4.2, .3), 5, .55, -.2, .3); put(pop(320, 4.2, .3), 5.2, .45, .2, .3)
for b in (7, 7.5): put(tom(False), b, .9, 0, .2); put(chomp(.5), b, .5)
# ---- 5..18: the hunt, already with the whole drum ----
put(noise(1.2, 3500, 15000) * np.exp(-T(1.2) * 4), 5, .28, 0, .3)
for b in [*np.arange(5, 17.5, .25), *(() if WEB else np.arange(19.5, 21.5, .25))]:
    k = b % 4
    if k in (1, 3): put(SN, b, .5, 0, .15); put(C, b, .35, 0, .2)
    if k % .5 == .25: put(HT, b, .14, -.3)
    if k in (.5, 1.5, 2.5, 3.5): put(HO, b, .16, .25)
    if b >= 8 and k in (.5, 1.25, 2.5): put(stab((62, 66, 69) if k != 1.25 else (63, 67, 70), .18, 4500), b, .24, .3 * (-1) ** int(b), .3, duck)
for b in np.arange(3, 24 + KEYS, .5):  # softer where the logo swallows and burps, so that those are heard
    pulse(b, 39 if b % 4 == 3.5 else 38, .6 if b < 5 else .55 if 19.5 + KEYS <= b < 23 + KEYS else 1)
for b in (9.5, 11.5): put(HEY, b, .32, 0, .3)
line = [38, 0, 39, 0, 42, 0, 39, 38]
for q in range(24):
    b = 6 + q / 2; m = line[q % 8]
    if q % 2 and b < 17.5: put(HT, b, .16, .3)
for b in np.arange(8, 17.5, .25):
    k = int(b * 4) % 8; put(TM if k in (0, 3) else BK, b, (.55, 0, .22, .45, .35, 0, .3, .14)[k], -.15, .12)
for i, b in enumerate((8, 11.05, 12.2, 13.2, 14.2)): put(whoosh(.35), b - .3, .1, .6); put(pluck([78, 79, 81, 82, 84][i], .6), b + .3, .3, .4, .3)
crunch = (10, 12, 13, 14, 15)
for i, b in enumerate(crunch): put(chomp(), b, .95, 0, .12); put(C, b, .35, 0, .2); put(pluck(62 + [0, 1, 4, 5, 7][i]), b, .5, 0, .4); put(gulp(), b + .55, .32); put(pop(300, 2, .09), b + 2, .28, -.5, .3)
# the two big ones: Wispr Flow on 18, the keyboard on 22 (a step higher)
for at, long, up in ((18, 2.6, 0), (22, 2, 1))[:1 if WEB else 2]:
    t = T(long * B); put(fade(np.sin(ph(np.linspace(38, 55 + 6 * up, len(t)))) * (t / t[-1]) + .25 * noise(long * B, 60, 300) * (t / t[-1]) ** 2, .1, .02), at - long - .1, .55)
    for i, b in enumerate(np.arange(at - 1.5, at - .3, .125)): put(BK, b, .12 + .05 * i, .2, .2)
    for i, b in enumerate((at, at + .5, at + 1)): put(chomp(1.2), b, 1, 0, .15); put(K, b, .7); put(C, b, .5, 0, .3); put(pluck([62, 63, 50][i] + up, 1.4), b, .6, 0, .5); put(stab(tuple(m + up for m in (50, 62, 66, 69)), .35), b, .4, 0, .4)
if not WEB: put(gulp(), 19.45, .6, 0, .2); put(whoosh(.35), 19.3, .14, .5); put(pop(300, 2, .09), 21.3, .28, -.5, .3)
SH = KEYS  # from here on the beats are written as if the keyboard had not come
for b in (19.7, 20.2): put(chomp(.3), b, .5)
fill(23, 4, .45)
put(gulp(), 20.75, .75, 0, .2); put(gulp(), 21.15, .5, 0, .2)
put(burp(), 21.9, .55, 0, .25)
put(pop(1100, .35, .3), 22.7, .35, 0, .3); put(pop(900, .35, .3), 22.85, .3, 0, .3); put(pop(400), 23.45, .4, 0, .3)
put(whoosh(1.25 * B * 2, True, 300, 9000), 21.5 + .0, .28)
for i, b in enumerate(np.arange(23, 24, .125)): put(BK, b, .15 + .06 * i, 0, .15)

# ---- 24..56: everything ----
roots = [38, 39, 36, 38]; chords = [(62, 66, 69), (63, 67, 70), (60, 63, 67), (62, 66, 69)]
hook = [(0, 81), (.5, 82), (.75, 81), (1.25, 78), (1.75, 79), (2, 78), (2.5, 75), (3, 78), (3.5, 74)]
var = {1: {81: 82, 82: 84, 78: 79, 79: 82, 74: 75}, 2: {81: 79, 78: 75, 75: 74, 74: 72}}
memo = {}
def once(f, *a):
    if (f, a) not in memo: memo[f, a] = f(*a)
    return memo[f, a]
for place, bar in enumerate((0, 1, 2, 3, 8, 9, 4, 5, 6, 7)):  # 8 and 9: the doubtful word
    s = 24 + 4 * place; up = 2 if 4 <= bar < 8 else 0; r = roots[bar % 4] + up; ch = tuple(m + up for m in chords[bar % 4]); last = bar in (3, 9, 7)  # from beat 48 on everything is a step higher
    for q in range(4):
        pulse(s + q, r, 1.15); pulse(s + q + .5, r + (1 if q == 3 else 0), 1.15); put(SN if q % 2 else HT, s + q, .5 if q % 2 else .1, 0, .12)
        if q % 2: put(C, s + q, .5, 0, .25)
        put(HO, s + q + .5, .26, .2)
        for h in (.25, .75): put(HT, s + q + h, .17, -.3)
    for b in (.5, 1.5, 2.5, 3.5):
        if not (last and b > 2.9): put(once(stab, ch, .24), s + b, .34 if bar > 1 else .26, -.25 if b in (.5, 2.5) else .25, .3, duck)
    for k, g in enumerate((.5, 0, .2, .45, 0, .2, .4, .25, .5, 0, .2, .45, .3, .2, .4, .3)):
        if g: put(TM if k in (0, 6, 8) else BK, s + k * .25, g * .6, -.35, .1)
    put(pad(ch, 4 * B), s, .45, 0, .3, duck)
    for b, m in hook:
        if last and b > 2.9: continue
        m2 = var.get(bar % 4, {}).get(m, m) + up
        if bar != 8: put(once(lead, m2, .28), s + b, .22, .1, .4, duck); put(once(pluck, m2), s + b, .5, .3, .3)
        if 4 <= bar < 8: put(once(pluck, m2 - 12), s + b, .32, -.35, .3)
    for b in ((1.5, 3.5) if bar % 2 else (3.5,)):
        if not last: put(HEY, s + b, .42, 0, .3)
    if last: fill(s + 3, 4, .5); put(HEY, s + 3, .5, 0, .3); put(HEY, s + 3.5, .5, 0, .3)
put(np.sin(ph(110 * np.exp(-T(1.2) * 2.2) + 30)) * np.exp(-T(1.2) * 3), 24, .7)
crash = noise(1.6, 3500, 15000) * np.exp(-T(1.6) * 3.2)
for b in (24, 32, 40, 48, 56, 64): put(crash, b, .3, 0, .3); put(whoosh(.45), b - .9, .16) if b > 24 else None
for b in (28, 36, 42, 52, 58, 60, 62): put(whoosh(.3), b - .6, .11, .3)
put(chomp(.4), 30, .5); put(pop(900, .6, .07), 30, .5); put(pop(500), 33.2, .5)          # the lock, the tap
for i in range(5): put(tick(), 33.5 + i * .35, .5, .2)
for b, m in ((42.25, 74), (42.5, 80)): put(pluck(m, 1.2), b, .55, .2, .5)  # hm?
for b in (43.5, 45.45): put(tick(), b, .7); put(pop(600), b, .45)
put(pop(900, .7, .1), 43.65, .4, 0, .2)
for i, m in enumerate((74, 78, 81, 86)): put(pluck(m, 1.4), 45.75 + i * .125, .5, .3 * (-1) ** i, .5)  # right!
for i in range(3): put(pop(700 + 120 * i), 52.5 + i * .25, .3); put(pop(1300 + 200 * i, 1.4, .08), 53.9 + i * .5, .3, 0, .3)
for i in range(5): put(pop(500 + 110 * i), 58.25 + i * .15, .35, -.4 + .2 * i, .2)
# ---- the logo again, one last bite: written from 56 on ----
SH += DOUBT
put(K, 56, 1); put(np.sin(ph(110 * np.exp(-T(1.2) * 2.2) + 30)) * np.exp(-T(1.2) * 3), 56, .7); put(pad((50, 62, 66, 69), 6), 56, .5, 0, .5)
for b, m in hook: put(pluck(m, 1.6), 56 + b, .5, .2, .5)
for b, m in ((60, 78), (60.75, 81), (61.6, 79), (62.3, 74)): put(pluck(m, 1.8), b, .4, -.2, .5)
for b in (56.0, 57.0, 58, 59, 60, 61): put(TM, b, .4); put(BK, b + .75, .25, 0, .1); put(BK, b + .5, .15, 0, .1)
put(pop(260, 4.2, .3), 59.5, .4, 0, .3)
for b in (60.5, 61): put(chomp(.6), b, .7, 0, .1)
put(pop(1100, .35, .3), 61.7, .35, 0, .3); put(K, 62.3, .9); put(C, 62.3, .4, 0, .4)
for m in (50, 57, 62, 66, 74): put(pluck(m, 2), 62.3, .4, 0, .6)

g = np.ones(len(dry))  # the bass and the pad make room for the drum
for b in kicks: i = int((b + LEAD) * B * SR); k = int(.24 * SR); g[i:i + k] = np.minimum(g[i:i + k], np.linspace(.15, 1, k))
ir = noise(1.5, 300, 6000) * np.exp(-T(1.5) * 4.2); L = 2 ** 22; W = np.fft.rfft(wet, L); rv = [np.fft.irfft(W * np.fft.rfft(np.roll(ir, 0) if c == 0 else noise(1.5, 300, 6000) * np.exp(-T(1.5) * 4.2), L), L)[:len(dry)] for c in (0, 1)]
mix = dry + duck * g[:, None] + np.stack(rv, 1) * .035
mix = mix[:n]; 
# less floor, more edge: most people will hear it from a phone, which plays nothing below 200 Hz
Fq = np.fft.rfftfreq(len(mix), 1 / SR); eq = 10 ** ((-5 / (1 + (Fq / 130) ** 2) + 7 / (1 + (700 / np.maximum(Fq, 1)) ** 2) + 4 / (1 + (5000 / np.maximum(Fq, 1)) ** 2)) / 20); mix = np.fft.irfft(np.fft.rfft(mix, axis=0) * eq[:, None], len(mix), axis=0)
env = np.sqrt(np.convolve((mix ** 2).mean(1), np.ones(4800) / 4800, 'same')) + 1e-6; gain = np.minimum(1.8, (.26 / env) ** .45)  # even it out
e0 = int((56.3 + SH + LEAD) * B * SR); gain[e0:] = 1; gain[e0 - SR // 4:e0] = np.linspace(gain[e0 - SR // 4], 1, SR // 4); mix *= gain[:, None]  # but let the end die away by itself
mix = np.tanh(mix * 1.0); mix[-int(.5 * SR):] *= np.linspace(1, 0, int(.5 * SR))[:, None]; mix *= .72 / np.abs(mix).max()
o = pathlib.Path(__file__).parent / 'out'; o.mkdir(exist_ok=True)
with wave.open(str(o / ('beat-web.wav' if WEB else 'beat.wav')), 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix * 32767).astype('<i2').tobytes())
for a in range(0, 74, 4): print(a, round(20 * np.log10(np.sqrt((mix[int(a * B * SR):int((a + 4) * B * SR)] ** 2).mean()) + 1e-9), 1), end=' | ')

"""python render.py            the whole video: out/minevisam-teaser.mp4 (needs out/beat.wav from beat.py, and rivals' logos in logos/)
python render.py 3 5.5 10  single frames at these seconds, on one sheet: out/sheet.jpg
With the word wide before the seconds: the horizontal film, out/minevisam-teaser-wide.mp4."""
import sys, base64, pathlib, subprocess, threading, functools, http.server
from playwright.sync_api import sync_playwright
H = pathlib.Path(__file__).resolve().parent; O = H / 'out'; O.mkdir(exist_ok=True); FPS = 60; WIDE = 'wide' in sys.argv; args = [x for x in sys.argv[1:] if x != 'wide']
class Q(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a): pass
Q.extensions_map = {**Q.extensions_map, '.js': 'text/javascript'}
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), functools.partial(Q, directory=str(H.parent))); threading.Thread(target=srv.serve_forever, daemon=True).start()
with sync_playwright() as p:
    b = p.chromium.launch(); g = b.new_page(); g.on('pageerror', lambda e: print('ERROR', e)); g.on('console', lambda m: print(m.text))
    g.goto(f'http://127.0.0.1:{srv.server_port}/teaser/teaser.html' + '#wide' * WIDE); g.wait_for_function('window.go', timeout=15000)
    shot = lambda t, q=.96: base64.b64decode(g.evaluate("([t,q])=>{draw(t);return document.getElementById('c').toDataURL('image/jpeg',q).slice(23)}", [t, q]))
    if args:
        ts = [float(x) for x in args]; n = min(4 if WIDE else 6, len(ts)); r = -(-len(ts) // n)
        f = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'mjpeg', '-i', '-', '-vf', f'scale={520 if WIDE else 360}:-1,tile={n}x{r}:padding=6:color=gray', '-frames:v', '1', '-update', '1', str(O / 'sheet.jpg')], stdin=subprocess.PIPE)
    else:
        d = g.evaluate('duration'); ts = [i / FPS for i in range(round(d * FPS))]
        f = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'mjpeg', '-framerate', str(FPS), '-i', '-', '-i', str(O / 'beat.wav'), '-vf', 'scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-color_range', 'tv',
            '-c:v', 'libx264', '-preset', 'slow', '-crf', '17', '-c:a', 'aac', '-b:a', '256k', '-shortest', '-movflags', '+faststart', str(O / f'minevisam-teaser{"-wide" * WIDE}.mp4')], stdin=subprocess.PIPE)
    for t in ts: f.stdin.write(shot(t))
    f.stdin.close(); f.wait(); b.close()

"""python shoot_intro.py <width> <height> <query> <seconds...>: a sheet of the website's opening, out/intro.jpg"""
import sys, io, pathlib, threading, functools, http.server
from PIL import Image
from playwright.sync_api import sync_playwright
H = pathlib.Path(__file__).resolve().parent; w, h, q = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3]; ts = [float(x) for x in sys.argv[4:]]
class Q(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *a): pass
Q.extensions_map = {**Q.extensions_map, '.js': 'text/javascript'}
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), functools.partial(Q, directory=str(H.parent))); threading.Thread(target=srv.serve_forever, daemon=True).start()
with sync_playwright() as p:
    b = p.chromium.launch(); g = b.new_page(viewport={'width': w, 'height': h}); g.on('pageerror', lambda e: print('ERROR', e)); g.on('console', lambda m: print(m.text))
    g.goto(f'http://127.0.0.1:{srv.server_port}/teaser/web/demo.html?still&{q}'); g.wait_for_function('window.go', timeout=15000); im = []
    for t in ts: g.evaluate('t=>intro.at(t)', t); im.append(Image.open(io.BytesIO(g.screenshot())))
    n = 4 if w > h else 7; s = (520 if w > h else 270) / w; W, HH = int(w * s), int(h * s); o = Image.new('RGB', ((W + 6) * min(n, len(im)), (HH + 6) * -(-len(im) // n)), 'gray')
    for i, x in enumerate(im): o.paste(x.convert('RGB').resize((W, HH)), ((i % n) * (W + 6), i // n * (HH + 6)))
    o.save(H / 'out/intro.jpg', quality=88); b.close()

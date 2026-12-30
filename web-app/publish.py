"""Puts release/ on ArvanCloud: node release.mjs, then python publish.py [--origin-only]

Uses the helper of the arvan-static-deploy skill (its key handling, upload and checks). The page itself goes last, so
visitors never get a page whose files are not there yet; files of older versions stay for tabs that are still open.
"""
import re, sys, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
sys.path.insert(0, str(Path.home() / '.claude/skills/arvan-static-deploy/scripts'))
import publish as A

BUCKET, DOMAIN = 'minevisam-site', 'minevisamapp.ir'
A.MIME_TYPES |= {'.js': 'text/javascript', '.wasm': 'application/wasm', '.bin': 'application/octet-stream', '.ttf': 'font/ttf',
                 '.txt': 'text/plain; charset=utf-8', '.png': 'image/png', '.jpg': 'image/jpeg', '.mp4': 'video/mp4', '.webmanifest': 'application/manifest+json'}


class Site(A.Publication):
    def __init__(self):
        self.root, self.bucket, self.site = Path(__file__).resolve().parent / 'release', BUCKET, f'https://{DOMAIN}'
        self.dns_api = f'{A.CDN}/domains/{DOMAIN}'
        self.headers = {'Authorization': 'Apikey ' + A.api_key(), 'Accept': 'application/json'}
        self.index = self.root / 'index.html'
        self.release = re.search(r'releases/([a-f0-9]{20})/', self.index.read_text('utf-8'))[1]
        rest = sorted(f for f in self.root.rglob('*') if f.is_file() and f != self.index)
        # these keep their address from version to version, so they go after what they point to
        self.last = [f for f in rest if f.parent == self.root]
        self.fixed = [f for f in rest if f.parent != self.root]
        self.assets = rest
        config = self.api('GET', f'{A.STORAGE}/buckets/{BUCKET}/website')
        if not config.get('isActive') or config.get('indexFile') != 'index.html':
            raise RuntimeError('Static website hosting is off.')
        self.origin_host = A.arvan_host(config['endpoints'][0], website=True)
        self.origin = 'https://' + self.origin_host

    def there(self, f):
        """Whether this file is already up, the same."""
        if f.suffix == '.mp4':  # large, and its name has its hash: the size is enough
            r = A.requests.head(f'{self.origin}/{A.file_path(self.root, f)}', timeout=30)
            return r.status_code == 200 and int(r.headers.get('Content-Length', -1)) == f.stat().st_size
        try:
            self.verify_file(f'{self.origin}/{A.file_path(self.root, f)}', f)
            return True
        except RuntimeError:
            return False

    def put(self, f):
        for turn in range(4):
            try:
                self.upload(f)
                return
            except RuntimeError:
                if turn == 3:
                    raise
                time.sleep(2 ** turn)

    def go(self):
        with ThreadPoolExecutor(4) as pool:
            new = [f for f, ok in zip(self.fixed, pool.map(self.there, self.fixed)) if not ok]
            print(len(new), 'new files,', round(sum(f.stat().st_size for f in new) / 1048576, 1), 'MB')
            list(pool.map(self.put, new))
        for f in [*self.last, self.index]:
            self.put(f)
        self.verify_file(self.origin + '/', self.index)
        self.verify_assets(self.origin)
        print('at the origin:', self.origin)

    def purge(self):
        self.api('POST', self.dns_api + '/caching/purge', allowed=(200, 201, 202), json={'purge': 'individual', 'purge_urls': [self.site + '/', *(f'{self.site}/{f.name}' for f in [self.index, *self.last])]})


if __name__ == '__main__':
    s = Site()
    s.go()
    if '--origin-only' not in sys.argv:
        s.check_route()
        s.purge()
        time.sleep(5)
        s.verify_site()
        print('live:', s.site, s.release)

"""Takes chosen members out of a zip on a server that serves ranges, and nothing else of it.
   python3 -I range_zip.py list URL | get URL FOLDER PATTERN...
   Only from the servers under HOSTS, also when one of them sends us on to another."""
import fnmatch, hashlib, io, os, sys, urllib.parse, urllib.request, zipfile
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from tool_paths import allowed  # noqa: E402
HOSTS = ("files.makehumancommunity.org",)
UA = {"User-Agent": "Mozilla/5.0 (compatible; generic-client)"}
def known(url):
    """The address, put together again from a server that is under HOSTS and the place on it; anything else stops the tool."""
    u = urllib.parse.urlsplit(url)
    if u.scheme != "https" or u.netloc not in HOSTS: raise SystemExit(f"{url} is not on a server that this is for: {', '.join(HOSTS)}")
    return f"https://{HOSTS[HOSTS.index(u.netloc)]}{u.path}"
class Onward(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return super().redirect_request(req, fp, code, msg, headers, known(newurl))
OPENER = urllib.request.build_opener(Onward)
class Remote(io.RawIOBase):
    def __init__(self, url):
        self.url, self.at, self.got = url, 0, 0
        with OPENER.open(urllib.request.Request(url, headers=UA, method="HEAD")) as r:
            self.size = int(r.headers["Content-Length"])
        self.block, self.start = b"", 0
    def seekable(self): return True
    def readable(self): return True
    def tell(self): return self.at
    def seek(self, o, w=0):
        self.at = o if w == 0 else self.at + o if w == 1 else self.size + o
        return self.at
    def read(self, n=-1):
        n = self.size - self.at if n < 0 else min(n, self.size - self.at)
        if n <= 0: return b""
        if not (self.start <= self.at and self.at + n <= self.start + len(self.block)):
            take = min(max(n, 1 << 18), self.size - self.at)
            q = urllib.request.Request(self.url, headers={**UA, "Range": f"bytes={self.at}-{self.at + take - 1}"})
            with OPENER.open(q) as r:
                if r.status != 206: raise SystemExit("no ranges")
                self.block, self.start = r.read(), self.at
            self.got += len(self.block)
        o = self.at - self.start
        self.at += n
        return self.block[o:o + n]
    def readinto(self, b):
        d = self.read(len(b)); b[:len(d)] = d; return len(d)
r = Remote(known(sys.argv[2])); z = zipfile.ZipFile(r)
if sys.argv[1] == "list":
    for i in z.infolist(): print(i.file_size, i.compress_size, i.filename)
else:
    out = allowed(sys.argv[3])
    for i in z.infolist():
        if i.is_dir() or not any(fnmatch.fnmatch(i.filename, p) for p in sys.argv[4:]): continue
        to = os.path.realpath(os.path.join(out, i.filename))
        if not to.startswith(out + os.sep): raise SystemExit("bad path " + i.filename)
        d = z.read(i); os.makedirs(os.path.dirname(to), exist_ok=True); open(to, "wb").write(d)
        print(hashlib.sha256(d).hexdigest(), len(d), i.filename)
print("bytes fetched", r.got, file=sys.stderr)

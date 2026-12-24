"""Takes chosen members out of a zip on a server that serves ranges, and nothing else of it.
   python3 -I rangezip.py list URL | get URL FOLDER PATTERN..."""
import fnmatch, hashlib, io, os, sys, urllib.request, zipfile
UA = {"User-Agent": "Mozilla/5.0 (compatible; generic-client)"}
class Remote(io.RawIOBase):
    def __init__(self, url):
        self.url, self.at, self.got = url, 0, 0
        with urllib.request.urlopen(urllib.request.Request(url, headers=UA, method="HEAD")) as r:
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
            with urllib.request.urlopen(q) as r:
                if r.status != 206: raise SystemExit("no ranges")
                self.block, self.start = r.read(), self.at
            self.got += len(self.block)
        o = self.at - self.start
        self.at += n
        return self.block[o:o + n]
    def readinto(self, b):
        d = self.read(len(b)); b[:len(d)] = d; return len(d)
r = Remote(sys.argv[2]); z = zipfile.ZipFile(r)
if sys.argv[1] == "list":
    for i in z.infolist(): print(i.file_size, i.compress_size, i.filename)
else:
    out = os.path.realpath(sys.argv[3])
    for i in z.infolist():
        if i.is_dir() or not any(fnmatch.fnmatch(i.filename, p) for p in sys.argv[4:]): continue
        to = os.path.realpath(os.path.join(out, i.filename))
        if not to.startswith(out + os.sep): raise SystemExit("bad path " + i.filename)
        d = z.read(i); os.makedirs(os.path.dirname(to), exist_ok=True); open(to, "wb").write(d)
        print(hashlib.sha256(d).hexdigest(), len(d), i.filename)
print("bytes fetched", r.got, file=sys.stderr)

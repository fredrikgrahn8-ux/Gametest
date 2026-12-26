"""Reads and writes sound through libsndfile, measures it (BS.1770 loudness, true peak) and draws it as a PNG."""
import ctypes as C, numpy as np, struct, zlib, os
L=C.CDLL('libsndfile.so.1')
class I(C.Structure): _fields_=[('frames',C.c_int64),('rate',C.c_int),('ch',C.c_int),('fmt',C.c_int),('sections',C.c_int),('seek',C.c_int)]
L.sf_open.restype=C.c_void_p; L.sf_open.argtypes=[C.c_char_p,C.c_int,C.POINTER(I)]
L.sf_readf_float.argtypes=[C.c_void_p,C.c_void_p,C.c_int64]; L.sf_readf_float.restype=C.c_int64
L.sf_writef_float.argtypes=[C.c_void_p,C.c_void_p,C.c_int64]; L.sf_writef_float.restype=C.c_int64
L.sf_close.argtypes=[C.c_void_p]; L.sf_seek.argtypes=[C.c_void_p,C.c_int64,C.c_int]; L.sf_command.argtypes=[C.c_void_p,C.c_int,C.c_void_p,C.c_int]
def read(path,start=0,dur=None):
    i=I(); f=L.sf_open(path.encode(),0x10,C.byref(i)); assert f,path
    if start: L.sf_seek(f,int(start*i.rate),0)
    n=i.frames-int(start*i.rate) if dur is None else int(dur*i.rate)
    a=np.zeros((n,i.ch),np.float32); got=L.sf_readf_float(f,a.ctypes.data,n); L.sf_close(f)
    return a[:got].astype(np.float64),i.rate
def write(path,a,rate,quality=0.45):
    a=np.atleast_2d(np.asarray(a,np.float32).T).T
    ogg=path.endswith('.ogg'); i=I(0,rate,a.shape[1],(0x200000|0x60) if ogg else (0x10000|2),0,0)
    f=L.sf_open(path.encode(),0x20,C.byref(i)); assert f,path
    if ogg: q=C.c_double(quality); L.sf_command(f,0x1300,C.byref(q),8)
    else: L.sf_command(f,0x10C0,None,1)
    a=np.ascontiguousarray(a); p=0
    while p<len(a):
        b=a[p:p+4096]; b=np.ascontiguousarray(b); L.sf_writef_float(f,b.ctypes.data,len(b)); p+=4096
    L.sf_close(f)
def resample(x,r0,r1):
    if r0==r1: return x
    n=len(x); m=int(round(n*r1/r0)); X=np.fft.rfft(x,axis=0); k=m//2+1
    Y=np.zeros((k,)+x.shape[1:],complex); c=min(k,len(X)); Y[:c]=X[:c]; return np.fft.irfft(Y,m,axis=0)*m/n
def _k(x,rate):
    # K weighting in the frequency domain: the two biquads of BS.1770, from their analogue forms.
    n=len(x); N=1<<int(np.ceil(np.log2(n+rate//4))); f=np.fft.rfftfreq(N,1/rate); z=np.exp(-2j*np.pi*f/rate)
    def bq(b,a): return (b[0]+b[1]*z+b[2]*z*z)/(a[0]+a[1]*z+a[2]*z*z)
    f0,G,Q=1681.974450955533,3.999843853973347,0.7071752369554196; K=np.tan(np.pi*f0/rate); Vh=10**(G/20); Vb=Vh**0.4996667741545416; a0=1+K/Q+K*K
    H=bq([(Vh+Vb*K/Q+K*K)/a0,2*(K*K-Vh)/a0,(Vh-Vb*K/Q+K*K)/a0],[1,2*(K*K-1)/a0,(1-K/Q+K*K)/a0])
    f0,Q=38.13547087602444,0.5003270373238773; K=np.tan(np.pi*f0/rate); a0=1+K/Q+K*K
    H=H*bq([1,-2,1],[1,2*(K*K-1)/a0,(1-K/Q+K*K)/a0])
    return np.fft.irfft(np.fft.rfft(x,N,axis=0)*H[:,None],N,axis=0)[:n]
def loud(a,rate):
    """(integrated, loudest 400 ms) in LUFS; a sound shorter than 400 ms is measured padded with silence."""
    a=np.atleast_2d(a.T).T
    if a.shape[1]==1: a=np.repeat(a,2,1)  # a mono file as the engine plays it: the same in both ears
    b=int(.4*rate)
    if len(a)<b: a=np.vstack([a,np.zeros((b-len(a),a.shape[1]))])
    y=_k(a,rate)**2; c=np.vstack([np.zeros((1,y.shape[1])),np.cumsum(y,0)]); s=np.arange(0,len(y)-b+1,b//4)
    p=((c[s+b]-c[s])/b).sum(1); l=-.691+10*np.log10(p+1e-12); g=p[l>-70]
    if not len(g): return -99.,-99.
    t=-.691+10*np.log10(g.mean())-10; g=p[(l>-70)&(l>t)]; return -.691+10*np.log10(g.mean()),l.max()
def tpeak(a,rate):
    m=0
    for s in range(0,len(a),1<<18):
        b=a[s:s+(1<<18)]; n=len(b); X=np.fft.rfft(b,axis=0); Y=np.zeros((2*n+1,)+b.shape[1:],complex); Y[:len(X)]=X; m=max(m,np.abs(np.fft.irfft(Y,4*n,axis=0)*4).max())
    return 20*np.log10(max(m,1e-9))
def png(path,rgb):
    h,w,_=rgb.shape; raw=b''.join(b'\0'+rgb[y].astype(np.uint8).tobytes() for y in range(h)); c=lambda t,d:struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+c(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+c(b'IDAT',zlib.compress(raw,6))+c(b'IEND',b''))
def picture(a,rate,w=420,h=150,fmax=16000,wave=50):
    """The waveform above, the spectrogram (log frequency 40 Hz to fmax, -100 to -20 dB) below."""
    m=np.atleast_2d(a.T).T.mean(1); out=np.full((h+wave,w,3),16,np.uint8); n=len(m); e=np.linspace(0,n,w+1).astype(int); pk=max(np.abs(m).max(),1e-6)
    for x in range(w):
        s=m[e[x]:max(e[x+1],e[x]+1)]
        if len(s): lo,hi=s.min()/pk,s.max()/pk; y0=int((1-hi)*(wave-1)/2); y1=int((1-lo)*(wave-1)/2); out[y0:y1+1,x]=(120,190,230)
    N=2048 if n>rate else 512; win=np.hanning(N); pad=np.concatenate([np.zeros(N//2),m,np.zeros(N)]); f=np.fft.rfftfreq(N,1/rate); fy=np.geomspace(40,fmax,h)[::-1]; ix=np.clip(np.searchsorted(f,fy),1,len(f)-1)
    for x in range(w):
        c=(e[x]+e[x+1])//2; S=np.abs(np.fft.rfft(pad[c:c+N]*win))/N*4; d=20*np.log10(S[ix]/1.+1e-9); v=np.clip((d+100)/80,0,1)
        out[wave:,x,0]=255*np.clip(v*2-.4,0,1); out[wave:,x,1]=255*np.clip(v*1.8-.9,0,1); out[wave:,x,2]=255*np.clip(np.sin(v*np.pi)*.8+v**6,0,1)
    return out

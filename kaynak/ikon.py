# ikon.ico dosyasını üretir (16x16 piksel kurukafa, büyütülmüş boyutlarla).
import struct, zlib
G = """
.rrrrrrrrrrrrrr.
rrrrrrrrrrrrrrrr
rrrrwwwwwwwwrrrr
rrrwwwwwwwwwwrrr
rrwwwwwwwwwwwwrr
rrwwwwwwwwwwwwrr
rrwkkkwwwwkkkwrr
rrwkkkwwwwkkkwrr
rrwkkkwwwwkkkwrr
rrwwwwwkkwwwwwrr
rrrwwwwkkwwwwrrr
rrrrwwwwwwwwrrrr
rrrrwkwkkwkwrrrr
rrrrwkwkkwkwrrrr
rrrrrrrrrrrrrrrr
.rrrrrrrrrrrrrr.
""".split()
R = {'.': (0,0,0,0), 'r': (194,59,59,255), 'w': (245,240,230,255), 'k': (28,20,24,255)}
px = lambda n, x, y: R[G[y*16//n][x*16//n]]
def png(n):
    raw = b''.join(b'\0' + b''.join(bytes(px(n,x,y)) for x in range(n)) for y in range(n))
    c = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t+d))
    return b'\x89PNG\r\n\x1a\n' + c(b'IHDR', struct.pack('>IIBBBBB', n, n, 8, 6, 0, 0, 0)) + c(b'IDAT', zlib.compress(raw, 9)) + c(b'IEND', b'')
def bmp(n):
    b = b''.join(bytes((p[2],p[1],p[0],p[3])) for y in reversed(range(n)) for p in (px(n,x,y) for x in range(n)))
    return struct.pack('<IiiHHIIiiII', 40, n, n*2, 1, 32, 0, 0, 0, 0, 0, 0) + b + bytes(((n+31)//32*4)*n)
S = [16, 32, 48, 256]
D = [png(n) if n == 256 else bmp(n) for n in S]
o = 6 + 16*len(S); out = struct.pack('<HHH', 0, 1, len(S))
for n, d in zip(S, D):
    out += struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(d), o); o += len(d)
open('ikon.ico', 'wb').write(out + b''.join(D))

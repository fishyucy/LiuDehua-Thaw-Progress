"""生成雪花图标 app.ico（纯 Python，无第三方依赖）。

用法：
    python tools/make_icon.py LiuDehuaThaw/app.ico
    python tools/make_icon.py ThawTest/app.ico
"""
import struct
import math
import sys

S = 64
cx = cy = (S - 1) / 2.0


def in_round_rect(x, y, w, h, r):
    if x < 0 or y < 0 or x > w - 1 or y > h - 1:
        return False
    dx = min(x, w - 1 - x)
    dy = min(y, h - 1 - y)
    if dx >= r or dy >= r:
        return True
    return dx * dx + dy * dy <= r * r


def seg_dist(px, py, x1, y1, x2, y2):
    dx, dy = x2 - x1, y2 - y1
    l2 = dx * dx + dy * dy
    if l2 == 0:
        return math.hypot(px - x1, py - y1)
    t = ((px - x1) * dx + (py - y1) * dy) / l2
    t = 0.0 if t < 0 else (1.0 if t > 1 else t)
    return math.hypot(px - (x1 + t * dx), py - (y1 + t * dy))


R = 21.0
segs = []
for k in range(6):
    a = math.radians(k * 60)
    segs.append((cx, cy, cx + R * math.cos(a), cy + R * math.sin(a)))
    for tf in (0.52, 0.76):
        bx, by = cx + R * tf * math.cos(a), cy + R * tf * math.sin(a)
        for da in (-math.radians(42), math.radians(42)):
            bl = 7.0
            segs.append((bx, by, bx + bl * math.cos(a + da), by + bl * math.sin(a + da)))

BG = (168, 38, 38)
FG = (236, 248, 255)
SS = 4

pixels = []
for y in range(S):
    row = []
    for x in range(S):
        bg_hit = 0
        fg_hit = 0
        for sy in range(SS):
            for sx in range(SS):
                px = x + (sx + 0.5) / SS
                py = y + (sy + 0.5) / SS
                if not in_round_rect(px, py, S, S, 13):
                    continue
                bg_hit += 1
                if any(seg_dist(px, py, *s) <= 1.35 for s in segs):
                    fg_hit += 1
        total = SS * SS
        if bg_hit == 0:
            row.append((0, 0, 0, 0))
            continue
        a = int(255 * bg_hit / total)
        f = fg_hit / float(bg_hit)
        r = int(BG[0] * (1 - f) + FG[0] * f)
        g = int(BG[1] * (1 - f) + FG[1] * f)
        b = int(BG[2] * (1 - f) + FG[2] * f)
        row.append((r, g, b, a))
    pixels.append(row)

dib = bytearray()
dib += struct.pack('<IiiHHIIiiII', 40, S, S * 2, 1, 32, 0, 0, 0, 0, 0, 0)
for y in range(S - 1, -1, -1):
    for x in range(S):
        r, g, b, a = pixels[y][x]
        dib += bytes((b, g, r, a))
mask_row = ((S + 31) // 32) * 4
dib += b'\x00' * (mask_row * S)

ico = bytearray()
ico += struct.pack('<HHH', 0, 1, 1)
ico += struct.pack('<BBBBHHII', S, S, 0, 0, 1, 32, len(dib), 22)
ico += dib

out = sys.argv[1] if len(sys.argv) > 1 else 'app.ico'
with open(out, 'wb') as fh:
    fh.write(ico)
print('written', out, len(ico), 'bytes')

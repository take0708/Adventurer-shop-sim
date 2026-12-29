"""ドット絵の素材を描いて PNG に書き出す（標準ライブラリだけで動く）。

使い方: python tools/make_sprites.py [プレビューの出力先.png]
出力先: Assets/_Project/Sprites/{Items,Customers,Fixtures,Characters,View,UI}/<id>.png
1 マス = 32 ドット。画面の倍率が半端でもドットがそろって見えるように、SCALE 倍（1 マス 128px）で書き出す。
UI は画面にそのままの大きさで出し、角を残して伸ばす（9 分割）ので、UI_SCALE 倍で書き出す。
ファイル名はデータの id に合わせる。Unity への取り込みは SpriteImport.cs、登録はメニュー Shop/Assign Sprites。
"""
import math
import struct
import sys
import zlib
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "Assets" / "_Project" / "Sprites"
SCALE = 4
UI_SCALE = 3
INK = (43, 29, 46)


# ---- 色 ----
def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def mix(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def ramp(h):
    """(明, 基本, 暗)。暗い側は紫、明るい側は黄に寄せる。"""
    c = rgb(h)
    return mix(c, (255, 246, 210), .42), c, mix(c, (52, 26, 78), .36)


WOOD, DWOOD, STEEL = ramp("a8693a"), ramp("7a4628"), ramp("a9b6c6")
GOLD, LEATHER, SKIN = ramp("e8b23a"), ramp("9a5a34"), ramp("f6c9a0")
WHITE, RED, BLUE, GREEN = ramp("e9e6ee"), ramp("c8443c"), ramp("4663c8"), ramp("4f9e4c")


# ---- 形（座標の集合） ----
def rect(x0, y0, x1, y1):
    return {(x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1)}


def rows(y0, halves, cx=16):
    """左右対称の形。halves は上の行からの半分の幅。"""
    return {(x, y0 + i) for i, h in enumerate(halves) for x in range(cx - h, cx + h)}


def ell(cx, cy, rx, ry):
    return {(x, y) for x in range(64) for y in range(64)
            if ((x + .5 - cx) / rx) ** 2 + ((y + .5 - cy) / ry) ** 2 <= 1}


def poly(*pts):
    s = set()
    for y in range(64):
        for x in range(64):
            px, py, inside = x + .5, y + .5, False
            for (ax, ay), (bx, by) in zip(pts, pts[1:] + pts[:1]):
                if (ay > py) != (by > py) and px < (bx - ax) * (py - ay) / (by - ay) + ax:
                    inside = not inside
            if inside:
                s.add((x, y))
    return s


def line(x0, y0, x1, y1, w):
    s = set()
    dx, dy = x1 - x0, y1 - y0
    n = dx * dx + dy * dy
    for y in range(64):
        for x in range(64):
            px, py = x + .5, y + .5
            t = max(0, min(1, ((px - x0) * dx + (py - y0) * dy) / n))
            if math.hypot(px - x0 - t * dx, py - y0 - t * dy) <= w / 2:
                s.add((x, y))
    return s


def flip(s, w=32):
    return {(w - 1 - x, y) for x, y in s}


class Sprite:
    def __init__(self, w=32, h=32):
        self.w, self.h, self.p = w, h, {}

    def part(self, mask, r, edge=False):
        """左上から光が当たる塗り。edge で下の絵との境目に線を引く。"""
        if edge:
            for x, y in mask:
                for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if q not in mask and q in self.p:
                        self.p[q] = mix(r[2], INK, .55)
        for x, y in mask:
            if (x + 1, y) not in mask or (x, y + 1) not in mask:
                c = r[2]
            elif (x - 1, y) not in mask or (x, y - 1) not in mask:
                c = r[0]
            else:
                c = r[1]
            self.p[x, y] = c
        return self

    def flat(self, mask, c):
        c = rgb(c) if isinstance(c, str) else c
        for q in mask:
            self.p[q] = c
        return self

    def dots(self, c, *pts):
        return self.flat(set(pts), c)

    def sparkle(self, x, y, c="fff6c0"):
        self.dots(c, (x, y - 1), (x - 1, y), (x + 1, y), (x, y + 1))
        return self.dots("ffffff", (x, y))

    def under(self, mask, r):
        """今ある絵の後ろに描く。"""
        back = Sprite(self.w, self.h).part(mask, r).p
        for (x, y), c in back.items():
            if (x, y) not in self.p:
                near = any(q in self.p for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
                back[x, y] = INK if near else c
        self.p = {**back, **self.p}
        return self

    def outline(self):
        add = set()
        for x, y in self.p:
            for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if q not in self.p:
                    add.add(q)
        return self.flat(add, INK)

    def clipped(self):
        return {(x, y): c for (x, y), c in self.p.items() if 0 <= x < self.w and 0 <= y < self.h}


def write_png(path, w, h, px):
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        for x in range(w):
            c = px.get((x, y))
            raw += bytes((*c, 255)) if c else b"\0\0\0\0"

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">2I5B", w, h, 8, 6, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b""))


# ---- 商品 ----
def flask(liquid):
    """丸いフラスコ（回復薬）。"""
    s = Sprite()
    s.part(ell(16, 20, 9, 9), ramp("cfe3ea"))
    s.part(rect(13, 7, 18, 13), ramp("cfe3ea"))
    s.part({q for q in ell(16, 20, 7.6, 7.6) if q[1] >= 17}, ramp(liquid))
    s.part(rect(12, 7, 19, 8), ramp("cfe3ea"))
    s.part(rect(13, 3, 18, 6), ramp("b98550"))
    s.flat(rect(10, 16, 11, 19), "ffffff").dots("ffffff", (11, 14), (12, 13))
    s.dots(mix(rgb(liquid), (255, 255, 255), .55), (17, 20), (19, 22), (15, 23))
    return s


def potion():
    return flask("e0455a").outline()


def antidote():
    s = Sprite()   # 角ばった緑の瓶
    s.part(rect(9, 12, 22, 28) - {(9, 12), (22, 12), (9, 28), (22, 28)}, ramp("5fae4e"))
    s.part(rect(13, 7, 18, 11), ramp("8fcf7c"))
    s.part(rect(12, 3, 19, 6), ramp("b98550"))
    s.part(rect(10, 16, 21, 24), ramp("f3e7c4"))
    s.part(ell(16, 20, 3.6, 3.2), ramp("7c4aa8"))
    s.dots("f3e7c4", (14, 19), (17, 19), (15, 21), (16, 21))
    s.flat(rect(10, 13, 10, 15), "d8f5c8")
    return s.outline()


def sword(blade, guard, grip, gem=None):
    s = Sprite()
    s.part(line(5.5, 26.5, 10, 22, 3), grip)
    s.part(ell(5, 27, 2.4, 2.4), guard)
    s.part(poly((9, 19), (13, 23), (28, 8), (29, 3), (24, 4)), blade)
    s.flat({(x, 32 - x) for x in range(12, 27)}, blade[0])
    s.flat({(x, 33 - x) for x in range(12, 27)}, blade[2])
    s.part(line(7.5, 16.5, 15.5, 24.5, 3.2), guard, True)
    if gem:
        s.part(ell(11.5, 20.5, 1.8, 1.8), gem)
    return s


def copper_sword():
    return sword(ramp("d0824a"), ramp("8a5a30"), DWOOD).outline()


def iron_sword():
    return sword(ramp("b4c2d4"), GOLD, ramp("3f58a8"), RED).outline()


def wooden_staff():
    s = Sprite()
    s.part(line(6, 28, 20, 11, 3.2), WOOD)
    s.part(ell(22, 9, 6.5, 6.5) - ell(22.5, 9.5, 3.4, 3.4) - rect(24, 11, 31, 16), WOOD)
    s.dots(WOOD[2], (10, 22), (14, 17), (17, 14))
    s.part(ell(22.5, 9.5, 2.4, 2.4), ramp("6cc66a"))
    s.part(line(10.5, 20.5, 13.5, 23, 2.2), RED)
    return s.outline()


def tunic(c, trim, belt, long=False):
    s = Sprite()
    for f in (lambda m: m, flip):
        s.part(f(poly((10, 5), (2, 13), (6, 18), (12, 13))), c)
        s.part(f(poly((2, 13), (6, 18), (7.5, 16.5), (3.5, 11.5))), trim)
    hem = [7, 7, 7, 7, 7, 7, 7, 7, 7, 8, 8, 8, 9, 9, 9, 10, 10, 10, 11, 11, 11, 11, 11] if long else \
          [7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 8, 8, 8, 8, 8, 9, 9, 9, 9, 9, 9, 9]
    s.part(rows(5, hem), c, True)
    s.part(rows(26, [hem[-2], hem[-1]]), trim)
    s.part(rows(5, [4, 3, 2, 1]), ramp("5b4660"))
    s.dots(trim[1], (11, 5), (12, 6), (13, 7), (14, 8), (15, 9), (16, 9), (17, 8), (18, 7), (19, 6), (20, 5))
    s.part(rows(17, [8 if long else 7, 8 if long else 7]), belt)
    return s


def cloth_armor():
    s = tunic(ramp("d9c08c"), ramp("a9824c"), LEATHER)
    s.part(rect(14, 16, 17, 19), GOLD, True)
    s.dots("a9824c", (12, 22), (12, 23), (20, 21), (20, 22), (15, 12), (17, 14), (16, 12), (15, 14))
    return s.outline()


def silver_robe():
    s = tunic(ramp("7f8fd8"), ramp("e4e9f7"), ramp("e4e9f7"), True)
    s.flat(rect(15, 10, 16, 16) | rect(15, 19, 16, 25), "e4e9f7")
    s.part(ell(16, 18, 2.4, 2.4), ramp("5ad0e0"), True)
    for x, y in ((11, 13), (20, 13), (10, 22), (21, 22)):
        s.dots("f6f8ff", (x, y - 1), (x - 1, y), (x + 1, y), (x, y + 1))
    s.sparkle(26, 24).sparkle(5, 6)
    return s.outline()


def leather_shield():
    s = Sprite()
    s.part(ell(16, 16, 13, 13), DWOOD)
    s.part(ell(16, 16, 10.6, 10.6), LEATHER)
    s.flat({q for q in ell(16, 16, 10.6, 10.6) if q[0] in (15, 16) or q[1] in (15, 16)}, LEATHER[2])
    s.part(ell(16, 16, 4.2, 4.2), STEEL, True)
    for x, y in ((15, 4), (15, 26), (4, 15), (26, 15), (7, 7), (23, 7), (7, 23), (23, 23)):
        s.part(rect(x, y, x + 1, y + 1), GOLD)
    return s.outline()


def dragon_shield():
    s = Sprite()
    s.part(rows(3, [5, 11, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 11, 11, 11, 10, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1]), GOLD)
    inner = rows(6, [10, 10, 10, 10, 10, 10, 10, 10, 9, 9, 9, 8, 8, 7, 6, 5, 4, 3, 2, 1])
    s.part(inner, ramp("2f9a78"), True)
    g = ramp("2f9a78")
    for r, y in enumerate(range(6, 27, 4)):      # うろこ
        for x in range(2 + (r % 2) * 3, 31, 6):
            for dx, dy in ((0, 0), (1, 1), (2, 2), (3, 2), (4, 1), (5, 0)):
                if (x + dx, y + dy) in inner:
                    s.p[x + dx, y + dy] = g[2]
            for dx in (2, 3):
                if (x + dx, y + 1) in inner:
                    s.p[x + dx, y + 1] = g[0]
    s.part(ell(16, 14, 4.6, 5.2), GOLD, True)
    s.part(ell(16, 14, 3.2, 3.8), ramp("ee5a3c"))
    s.flat(rect(15, 12, 16, 16), INK)            # 竜の目
    s.dots("ffffff", (14, 12))
    s.sparkle(26, 25)
    return s.outline()


def iron_armor():
    s = Sprite()
    s.part(rows(6, [6, 8, 9, 9, 9, 9, 9, 8, 8, 8, 7, 7, 7, 7]), STEEL)
    s.part(rows(19, [7, 8, 8, 9, 9, 10, 10, 10, 7]), ramp("8c99ac"), True)
    s.flat(rect(15, 20, 16, 26), INK)
    s.part(rows(6, [4, 4, 3, 2]), ramp("5b4660"))
    s.flat(rect(16, 10, 16, 18), STEEL[2]).flat(rect(15, 10, 15, 18), STEEL[0])
    s.part(rows(18, [7, 7]), LEATHER, True).part(rect(14, 17, 17, 20), GOLD, True)
    for f in (lambda m: m, flip):
        s.part(f(ell(6.5, 9.5, 5, 4.4)), STEEL, True)
        s.part(f(rect(3, 12, 8, 13)), GOLD)
        s.flat(f(rect(10, 12, 12, 12)), STEEL[2])
        s.flat(f(rect(8, 23, 12, 23)), STEEL[2])
    return s.outline()


def fairy_salve():
    s = Sprite()                                 # 羽のついた軟膏の壺
    for f in (lambda m: m, flip):
        s.part(f(ell(6.5, 12, 5, 6)), ramp("bfe8f2"))
        s.part(f(ell(7, 20, 3.6, 4)), ramp("d8c8f4"))
    s.part(rows(13, [6, 7, 8, 8, 8, 8, 8, 8, 8, 8, 8, 7, 7, 6]), ramp("f29ab8"), True)
    s.part(rows(9, [6, 7, 7, 7]), ramp("f6ead0"), True)
    s.part(rows(6, [1, 2, 2]), GOLD, True)
    s.dots("fff2c8", (14, 17), (17, 17), (13, 18), (14, 18), (15, 18), (16, 18), (17, 18), (18, 18),
           (13, 19), (14, 19), (15, 19), (16, 19), (17, 19), (18, 19), (14, 20), (15, 20), (16, 20), (17, 20),
           (15, 21), (16, 21))
    s.sparkle(26, 5).sparkle(5, 26)
    return s.outline()


def elixir():
    s = Sprite()                                 # 金の飾りのしずく形の瓶
    s.part(rows(9, [2, 2, 3, 4, 5, 6, 7, 8, 8, 8, 8, 8, 8, 7, 6, 5]), ramp("8a5ae0"))
    s.part(rows(17, [7, 7, 7, 7, 7, 6, 5]), ramp("b48cff"))
    s.part(rows(25, [5, 7, 7, 6]), GOLD, True)
    s.part(rows(8, [3, 3]), GOLD, True)
    s.part(ell(16, 5, 2.8, 2.8), ramp("5ad0e0"), True)
    s.flat(rect(10, 16, 10, 19), "f0e4ff").dots("f0e4ff", (11, 15), (12, 14))
    s.sparkle(17, 19).sparkle(25, 9).sparkle(6, 11)
    return s.outline()


def star(cx, cy, r):
    pts = [(cx + (r if i % 2 == 0 else r * .46) * math.sin(i * math.pi / 5),
            cy - (r if i % 2 == 0 else r * .46) * math.cos(i * math.pi / 5)) for i in range(10)]
    return poly(*pts)


def stardust_staff():
    s = Sprite()
    s.part(line(5, 28, 17, 15, 3), ramp("4a4fa0"))
    s.part(line(7.5, 23, 10, 25.5, 2.4), GOLD).part(line(14, 15, 18, 19, 2.8), GOLD, True)
    s.part(star(20.5, 10.5, 9), ramp("ffd24a"), True)
    s.part(ell(20.5, 11, 2.2, 2.2), ramp("5ad0e0"))
    s.sparkle(6, 10).sparkle(27, 23)
    s.dots("bfe8f2", (10, 6), (22, 26), (12, 12))
    return s.outline()


# ---- 人 ----
def person(hair, eye, top, sleeve, leg, boot, skirt=False, apron=False):
    """正面向き 2.5 頭身の素体。髪・帽子は呼ぶ側で重ねる。"""
    s = Sprite()
    for f in (lambda m: m, flip):
        s.part(f(rect(12, 25, 14, 28)), leg)
        s.part(f(rect(11, 28, 14, 30)), boot)
    s.part(rows(18, [4, 5, 5, 5, 5, 6, 7, 7, 7, 8, 8, 8] if skirt else [4, 5, 5, 5, 5, 5, 5, 5]), top)
    for f in (lambda m: m, flip):
        s.part(f(poly((11, 18), (12, 20), (11, 25), (8, 25), (9, 19))), sleeve, True)
        s.part(f(rect(8, 24, 10, 25)), SKIN)
    s.part(rows(7, [5, 6, 7, 7, 7, 7, 7, 7, 6, 5]) | rows(16, [4]), SKIN, True)
    for x in (12, 18):
        s.flat(rect(x, 11, x + 1, 13), eye).dots("ffffff", (x, 11))
    s.dots("f09a8a", (10, 14), (11, 14), (20, 14), (21, 14))
    s.dots("a8504a", (15, 15), (16, 15))
    return s


def hair_short(s, c):
    s.part(rows(4, [4, 6, 7, 8, 8, 7]) - {(13, 9), (14, 9), (18, 9)}, c)
    for f in (lambda m: m, flip):
        s.part(f(rect(8, 9, 9, 12)), c)
    return s


def hair_long(s, c, to=19):
    for f in (lambda m: m, flip):
        s.part(f(rect(7, 8, 9, to)), c, True)
    s.part(rows(4, [4, 6, 7, 8, 8, 8]) - {(16, 9), (17, 9)}, c)
    return s


def warrior_a():
    s = person(None, "3a2a50", STEEL, ramp("c8443c"), ramp("5a5068"), LEATHER)
    s.part(rows(19, [4, 4, 4]), STEEL).part(rows(23, [5, 5]), LEATHER).part(rect(15, 23, 16, 24), GOLD)
    s.part(rows(3, [4, 6, 7, 8, 8, 8]), STEEL, True)           # 兜
    for f in (lambda m: m, flip):
        s.part(f(rect(8, 9, 9, 14)), STEEL, True)
    s.part(rect(15, 4, 16, 10), GOLD, True)
    s.part(poly((14, 4), (15, 1), (20, 1), (23, 4), (18, 3.6)), RED)
    s.part(line(25.5, 11, 25.5, 22, 2.6), STEEL, True)         # 剣
    s.part(rect(23, 22, 27, 23), GOLD, True).part(rect(25, 24, 25, 27), DWOOD)
    s.part(ell(6.5, 22.5, 4.6, 5), LEATHER, True).part(ell(6.5, 22.5, 1.8, 2), STEEL, True)
    return s.outline()


def warrior_b():
    s = person(None, "2e4a38", LEATHER, SKIN, ramp("6a5a48"), DWOOD)
    s.part(rows(18, [4, 5]), ramp("d8a050")).part(rows(23, [5, 5]), DWOOD).part(rect(15, 23, 16, 24), GOLD)
    s.part(poly((21, 5), (26, 4), (28, 9), (27, 16), (25, 18), (24.5, 10)), ramp("d8663a"))
    hair_short(s, ramp("d8663a"))
    s.part(rows(8, [8]), ramp("3f7ac0")).part(rect(23, 8, 24, 9), ramp("3f7ac0"))
    for f in (lambda m: m, flip):
        s.part(f(ell(9.5, 19.5, 2.8, 2.2)), STEEL, True)
    s.part(line(5.5, 8, 5.5, 29, 2), DWOOD, True)              # 斧
    s.part(poly((5, 8), (1, 6), (1, 15), (5, 13)), STEEL, True)
    return s.outline()


def mage_hat(s, c, band):
    s.part(poly((10, 8), (14, 2.5), (19, 0.8), (22, 2.5), (19, 3.5), (22, 8)), c, True)
    s.part(rows(6, [6]), band)
    s.part(rows(7, [10, 11, 9]), c, True)
    return s


def staff(s, gem, x=25.5):
    s.part(line(x, 13, x, 30, 2), WOOD, True)
    return s.part(ell(x, 11, 2.8, 2.8), gem, True)


def mage_a():
    c = ramp("4456b8")
    s = person(None, "3a2a50", c, c, c, DWOOD, skirt=True)
    s.flat(rect(15, 19, 16, 29), c[2]).part(rows(23, [6]), GOLD)
    s.part(rows(13, [2, 6, 6, 5, 5, 4, 3, 2]) - rect(13, 13, 18, 14), ramp("dcdce6"), True)  # ひげ
    s.dots("a8504a", (15, 15), (16, 15))
    s.part(rect(8, 10, 9, 14), ramp("dcdce6")).part(rect(22, 10, 23, 14), ramp("dcdce6"))
    mage_hat(s, c, GOLD)
    return staff(s, ramp("5ad0e0")).outline()


def mage_b():
    c = ramp("8446a8")
    s = person(None, "7a3a6a", c, c, c, DWOOD, skirt=True)
    s.part(rows(18, [4, 3, 2]), WHITE).part(rows(23, [6]), ramp("f0a0c0"))
    hair_long(s, ramp("e8b860"), 20)
    mage_hat(s, c, ramp("f0a0c0"))
    return staff(s, ramp("f06a8a")).outline()


def cross(s, x, y, c="e8b23a"):
    return s.flat(rect(x, y, x + 1, y + 4) | rect(x - 1, y + 1, x + 2, y + 2), c)


def priest_a():
    s = person(None, "3a2a50", WHITE, WHITE, WHITE, DWOOD, skirt=True)
    for f in (lambda m: m, flip):
        s.part(f(rect(12, 18, 13, 28)), ramp("3f7ac0"))
        s.dots("e8b23a", *f({(12, 27), (13, 27)}))
    s.part(rect(9, 9, 9, 12) | rect(22, 9, 22, 12), ramp("6a4a38"))
    s.part(rows(1, [1, 2, 3, 4, 5, 6, 7, 7, 7]), WHITE, True)  # 司教帽
    s.part(rows(8, [7, 7]), GOLD, True)
    cross(s, 15, 3, "3f7ac0")
    s.part(rect(5, 19, 10, 25), ramp("a83c48"), True)          # 本
    s.dots("f3d070", (7, 20), (8, 20), (7, 21), (8, 21), (6, 21), (9, 21), (7, 22), (8, 22), (7, 23), (8, 23))
    return s.outline()


def priest_b():
    c = ramp("4a5a88")
    s = person(None, "3a4a80", c, c, c, DWOOD, skirt=True)
    s.part(rows(18, [5, 5, 4, 3]), WHITE)
    cross(s, 15, 21)
    for f in (lambda m: m, flip):                              # ベール
        s.part(f(poly((8, 6), (11, 6), (10, 12), (9.5, 20), (5, 21), (6.5, 12))), c, True)
    s.part(rows(3, [4, 6, 7, 8, 8]), c, True)
    s.part(rows(8, [7, 7]), WHITE, True)
    s.dots("c88a50", (10, 10), (11, 10), (20, 10), (21, 10))
    return s.outline()


def shopkeeper():
    s = person(None, "3a2a50", ramp("f0e6d0"), ramp("f0e6d0"), ramp("4a5878"), DWOOD)
    s.part(rows(20, [4, 4, 5, 5, 5, 5, 5, 5, 4]), GREEN)       # 前掛け
    s.flat({(12, 18), (12, 19), (19, 18), (19, 19)}, GREEN[2])
    s.part(rect(14, 23, 17, 25), ramp("3c7c3c"))
    s.part(ell(16, 22, 1.4, 1.4), GOLD)
    hair_short(s, ramp("8a5230"))
    s.part(rows(3, [5, 7, 8, 8, 8]), GREEN, True)              # 頭巾
    s.part(poly((23, 6), (28, 4), (27, 8), (29, 11), (24, 9)), GREEN, True)
    s.dots("f0e6d0", (11, 5), (15, 4), (19, 5), (13, 6), (21, 6), (17, 6))
    s.part(rect(12, 14, 14, 14) | rect(17, 14, 19, 14), ramp("8a5230"))  # 口ひげ
    s.dots("8a5230", (15, 14), (16, 14))
    s.part(ell(25.5, 21.5, 4.2, 4.4), ramp("c89a58"), True)    # 金貨の袋
    s.part(rect(24, 16, 27, 17), ramp("c89a58"), True).part(rect(24, 18, 27, 18), RED)
    s.part(ell(25.5, 22, 1.8, 1.8), GOLD)
    return s.outline()


# ---- 配置物 ----
def table(cloth, w=32):
    """斜め上から見た陳列台。商品は天板（y 4〜21）に並ぶ。"""
    s = Sprite(w)
    s.part(rect(2, 21, w - 3, 29), WOOD)
    for x in range(8, w - 4, 7):
        s.flat(rect(x, 22, x, 28), WOOD[2])
    s.part(rect(2, 28, w - 3, 30), DWOOD)
    s.part(rect(1, 2, w - 2, 21), WOOD, True)
    s.part(rect(3, 4, w - 4, 19), cloth, True)
    s.flat(rect(4, 11, w - 5, 11), cloth[2])
    return s


def plate(s):
    return s.part(rect(11, 20, 20, 29), ramp("f3e2b8"), True)


def shelf_tool():
    s = plate(table(ramp("6fa860")))
    s.part(ell(16, 26, 2.8, 2.8), RED).part(rect(15, 21, 16, 23), ramp("8a6a50"))
    return s.outline()


def shelf_weapon():
    s = plate(table(ramp("b85a50")))
    s.flat(rect(15, 21, 16, 25), STEEL[2]).flat(rect(15, 21, 15, 25), STEEL[1])
    s.flat(rect(13, 26, 18, 26), GOLD[2]).flat(rect(15, 27, 16, 28), DWOOD[1])
    return s.outline()


def shelf_armor():
    s = plate(table(ramp("5a78b8")))
    s.part(rows(22, [3, 3, 3, 3, 2, 1]), BLUE).flat(rect(15, 23, 16, 25), "e9e6ee")
    return s.outline()


def bargain_table():
    s = table(ramp("e8c04a"))
    for i, x in enumerate(range(1, 31, 5)):                    # 紅白の垂れ布
        r = RED if i % 2 == 0 else WHITE
        s.part(rect(x, 20, x + 4, 24) | rect(x + 1, 25, x + 3, 25), r)
    s.part(star(16, 24.5, 5), GOLD, True)
    s.sparkle(5, 6).sparkle(26, 17)
    return s.outline()


def counter():
    s = table(ramp("8a5a38"), 64)
    s.part(rect(3, 4, 60, 19), ramp("b87a48")).flat(rect(4, 9, 59, 9) | rect(4, 14, 59, 14), "a06838")
    s.part(rect(22, 22, 41, 28), ramp("3c7c3c"), True)         # 正面の看板
    for x in (27, 32, 37):
        s.part(ell(x, 25.5, 2, 2), GOLD)
    s.part(rect(42, 4, 57, 16), ramp("8c5a9a"), True)          # レジ
    s.part(rect(44, 1, 55, 5), GOLD, True).flat(rect(46, 2, 53, 3), "2f4a3c")
    s.dots("9af0a0", (47, 3), (49, 2), (50, 3), (52, 2))
    for y in (8, 11):
        for x in (45, 48, 51, 54):
            s.dots("f3e2b8", (x, y), (x + 1, y))
    s.part(rect(44, 14, 55, 15), GOLD)
    s.part(rect(7, 7, 18, 16), ramp("f3e7c4"), True)           # 帳簿
    s.flat(rect(12, 8, 12, 15), "a9824c")
    s.flat(rect(9, 10, 10, 10) | rect(9, 12, 10, 12) | rect(14, 10, 16, 10) | rect(14, 12, 16, 12), "8a7a78")
    s.part(line(17, 15, 22, 6, 1.8), WHITE, True)
    for x, y in ((29, 15), (34, 14), (29, 13), (29, 11)):      # 積んだ金貨
        s.part(ell(x, y, 3, 1.8), GOLD, True)
    return s.outline()


def plant():
    s = Sprite()
    leaf, dark = ramp("4fa650"), ramp("357f48")
    for pts in (((16, 20), (5, 17), (2, 11), (9, 12)), ((16, 20), (27, 17), (30, 11), (23, 12)),
                ((15, 19), (7, 9), (8, 3), (14, 8)), ((17, 19), (25, 9), (24, 3), (18, 8))):
        s.part(poly(*pts), dark, True)
    for pts in (((16, 21), (12, 11), (16, 1), (20, 11)), ((15, 21), (8, 18), (5, 21), (9, 23)),
                ((17, 21), (24, 18), (27, 21), (23, 23)), ((15, 20), (9, 14), (6, 13), (10, 18)),
                ((17, 20), (23, 14), (26, 13), (22, 18))):
        s.part(poly(*pts), leaf, True)
    s.flat(rect(15, 6, 15, 18), leaf[2])
    s.part(rows(23, [6, 6, 6, 5, 5, 5, 4, 4]), ramp("c86a42"), True)
    s.part(rows(21, [7, 7, 7]), ramp("d87c50"), True)
    s.flat(rect(11, 26, 20, 26), "f3e2b8")
    return s.outline()


def armor_stand():
    s = Sprite()
    s.part(rect(15, 18, 16, 28), WOOD)
    s.part(rows(28, [8, 9, 9]), DWOOD, True).part(rect(13, 29, 18, 29), GOLD)
    s.part(rows(13, [5, 7, 7, 7, 6, 6, 5, 5]), STEEL, True)            # 胴
    s.part(rows(21, [6, 7, 7, 8, 8]), ramp("8c99ac"), True)
    s.flat(rect(15, 22, 16, 25), INK)
    s.flat(rect(15, 14, 15, 19), STEEL[0]).flat(rect(16, 14, 16, 19), STEEL[2])
    s.part(rows(20, [6]), GOLD, True)
    for f in (lambda m: m, flip):
        s.part(f(ell(7.5, 15, 3.8, 3.4)), STEEL, True)
        s.part(f(rect(5, 18, 8, 23)), ramp("8c99ac"), True)
        s.part(f(rect(5, 23, 8, 25)), STEEL, True)
    s.part(rows(4, [4, 5, 6, 6, 6, 6, 5, 4]), STEEL, True)             # 兜
    s.flat(rect(11, 8, 20, 8), INK).flat(rect(13, 10, 13, 10) | rect(15, 10, 16, 10) | rect(18, 10, 18, 10), INK)
    s.part(rect(15, 3, 16, 7), GOLD, True)
    s.part(poly((15, 4), (14, 1), (21, 0.8), (25, 5), (24, 9), (21, 4)), RED)
    return s.outline()


def rug():
    s = Sprite(64, 64)
    base, deep, cream = ramp("a83c5c"), ramp("7c2a50"), ramp("f0dcb0")
    for y in range(6, 59, 3):                                          # 左右の房
        s.flat(rect(1, y, 4, y) | rect(59, y, 62, y), cream[1])
    s.part(rect(4, 4, 59, 59), deep)
    s.part(rect(7, 7, 56, 56), GOLD).part(rect(9, 9, 54, 54), base)
    s.part(rect(13, 13, 50, 50), cream).part(rect(14, 14, 49, 49), base)
    s.part(poly((32, 16), (48, 32), (32, 48), (16, 32)), GOLD)
    s.part(poly((32, 18), (46, 32), (32, 46), (18, 32)), deep)
    s.part(poly((32, 23), (41, 32), (32, 41), (23, 32)), cream)
    s.part(poly((32, 26), (38, 32), (32, 38), (26, 32)), RED)
    for cx in (19, 45):
        for cy in (19, 45):
            s.part(poly((cx, cy - 4), (cx + 4, cy), (cx, cy + 4), (cx - 4, cy)), GOLD)
    for k in range(16, 49, 5):
        for x, y in ((k, 11), (k, 52), (11, k), (52, k)):
            s.dots(GOLD[0], (x, y), (x - 1, y), (x, y - 1), (x - 1, y - 1))
    return s


def merchant():
    c = ramp("7a4a9c")
    s = person(None, "3a2a50", c, c, ramp("4a4058"), DWOOD, skirt=True)
    s.part(rows(18, [5, 6, 5, 3]), GOLD)                               # 襟巻き
    s.flat(rect(15, 21, 16, 28), c[2])
    s.part(rows(24, [7]), LEATHER).part(rect(14, 23, 17, 25), GOLD, True)
    s.part(rect(9, 9, 9, 13) | rect(22, 9, 22, 13), ramp("5a4a58"))
    s.part(rows(14, [3, 2]), ramp("5a4a58")).dots("a8504a", (15, 15), (16, 15))
    s.part(rows(2, [4, 7, 8, 9, 9, 8]), ramp("f0dcb0"), True)          # ターバン
    s.flat({(x, y) for x, y in rows(3, [7, 8, 9, 9]) if (x + 2 * y) % 7 == 0}, "c8a878")
    s.part(ell(16, 5.5, 2.2, 2.4), ramp("4ac0b0"), True)
    bag = ramp("c08a52")                                               # 大きな荷物
    s.under(rows(11, [12, 13, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 13, 12]), bag)
    for f in (lambda m: m, flip):
        s.flat({q for q in f(rect(2, 17, 6, 17)) if s.p.get(q) != INK}, LEATHER[2])
        s.part(f(rect(4, 16, 5, 19)), GOLD)
    s.under(rect(2, 6, 8, 10), RED).under(rect(23, 4, 28, 10), ramp("4f9e4c"))
    return s.outline()


# ---- 客の気持ち（16 ドットの吹き出し） ----
EMOTES = {
    # id: (色の表, 8x8 の絵)
    "emote_picked": ({"#": "3f9e4c"}, ["..######", "..######", "..#....#", "..#....#", "..#....#", ".##...##", "###..###", "##...##."]),
    "emote_treasure": ({"#": "e8a020", "o": "ffe070"}, ["...##...", "...##...", "########", "#oooooo#", ".#oooo#.", ".#oooo#.", "#oo##oo#", "###..###"]),
    "emote_tooexpensive": ({"#": "c88a1c", "o": "ffd858", "x": "a86a10"}, ["..####..", ".#oooo#.", "#ooxxoo#", "#oxoooo#", "#oxoxxo#", "#ooxxoo#", ".#oooo#.", "..####.."]),
    "emote_outofstock": ({"#": "6a6478"}, ["........", "........", "........", "##.##.##", "##.##.##", "........", "........", "........"]),
    "emote_notcarried": ({"#": "7c4ab0"}, ["..####..", ".##..##.", ".....##.", "....##..", "...##...", "...##...", "........", "...##..."]),
    "result_full": ({"#": "e8486c", "o": "ffb0c0"}, ["........", ".##..##.", "#oo#####", "#o######", "########", ".######.", "..####..", "...##..."]),
    "result_partial": ({"#": "c88a1c", "o": "ffe070", "x": "4a3020"}, ["..####..", ".#oooo#.", "#oxooxo#", "#oxooxo#", "#oooooo#", "#oxxxxo#", ".#oooo#.", "..####.."]),
    "result_none": ({"#": "3c78c8", "o": "a0d0f8"}, ["...##...", "...##...", "..####..", "..####..", ".######.", ".#o####.", ".##o###.", "..####.."]),
    "mark_merchant": ({"#": "e8702a"}, ["...##...", "...##...", "...##...", "...##...", "...##...", "........", "...##...", "...##..."]),
    "result_queueleft": ({"#": "d83a34"}, ["..#..#..", "..#..#..", "###..###", "........", "........", "###..###", "..#..#..", "..#..#.."]),
}


def emote(name):
    colors, art = EMOTES[name]
    s = Sprite(16, 16)
    s.flat(rect(1, 1, 14, 12) - {(1, 1), (14, 1), (1, 12), (14, 12)}, "ffffff")
    s.flat(rect(2, 12, 13, 12), "d8d4e0").dots("ffffff", (7, 12), (8, 12), (7, 13), (8, 13), (7, 14))
    for y, row in enumerate(art):
        for x, ch in enumerate(row):
            if ch != ".":
                s.dots(colors[ch], (x + 4, y + 3))
    return s.outline()


# ---- 床・道・壁（敷き詰めるので縁取りなし） ----
def floor(base, shift):
    """板張り。商品と客が目立つように、明暗の差は小さくする。"""
    c = rgb(base)
    seam, light, grain = mix(c, (110, 70, 50), .28), mix(c, (255, 248, 225), .25), mix(c, (130, 90, 60), .12)
    s = Sprite().flat(rect(0, 0, 31, 31), c)
    for i, y in enumerate(range(0, 32, 8)):
        s.flat(rect(0, y, 31, y), light).flat(rect(0, y + 7, 31, y + 7), seam)
        x = (shift + i * 13) % 32
        s.flat(rect(x, y, x, y + 6), seam)
        for k in (5, 17):
            gx = (x + k) % 26
            s.flat(rect(gx, y + 3 + (k + i) % 2, gx + 5, y + 3 + (k + i) % 2), grain)
    return s


def floor_a():
    return floor("dcc79e", 6)


def floor_b():
    return floor("d2b98d", 20)


def entrance():
    s = floor_a()                                                      # 玄関マット
    s.flat(rect(2, 5, 29, 28), mix(rgb("dcc79e"), (80, 50, 50), .35))
    s.part(rect(2, 4, 29, 27), ramp("4f8a5a")).part(rect(4, 6, 27, 25), ramp("f0dcb0")).part(rect(5, 7, 26, 24), ramp("5f9e68"))
    s.part(star(16, 16, 7), GOLD, True)
    return s


def road():
    mortar = rgb("8d8a80")
    s = Sprite().flat(rect(0, 0, 31, 31), mortar)
    tones = [ramp("b0aca0"), ramp("a6a298"), ramp("bab5a6")]
    for i, y in enumerate(range(0, 32, 8)):
        for k in range(-1, 3):
            x0 = k * 11 + (5 if i % 2 else 0)
            m = {q for q in rect(x0, y, x0 + 9, y + 6) - {(x0, y), (x0 + 9, y), (x0, y + 6), (x0 + 9, y + 6)} if 0 <= q[0] < 32}
            hi, c, lo = tones[(i * 2 + k) % 3]
            s.part(m, (mix(c, hi, .5), c, mix(c, lo, .4)))
    s.flat(rect(0, 0, 0, 31) | rect(31, 0, 31, 31), mix(mortar, INK, .35))
    return s


def wall_top():
    s = Sprite(32, 16).flat(rect(0, 0, 31, 15), "e8d8b8")              # しっくい壁と梁
    s.flat(rect(0, 4, 31, 4), "c8b490")
    s.part(rect(-1, 0, 32, 3), DWOOD).part(rect(-1, 12, 32, 15), WOOD)
    s.part(rect(14, 4, 17, 11), WOOD).flat(rect(0, 15, 31, 15), INK).flat(rect(0, 0, 31, 0), INK)
    return s


def wall_side():
    s = Sprite(10, 32).flat(rect(0, 0, 9, 31), DWOOD[1])
    s.flat(rect(1, 0, 2, 31), DWOOD[0]).flat(rect(7, 0, 8, 31), DWOOD[2])
    s.flat(rect(1, 15, 8, 15), DWOOD[2]).flat(rect(4, 3, 4, 11) | rect(5, 19, 5, 28), DWOOD[2])
    s.flat(rect(0, 0, 0, 31) | rect(9, 0, 9, 31), INK)
    return s


# ---- UI（16x16。まわり 5 ドットを残して、真ん中を伸ばす。TitleScreen の Border と合わせる） ----
def board(r, light=0.0, down=False):
    """びょうを打った板のボタン。down は押し込んだ形（1 ドット下がって、下の厚みが消える）。"""
    r = tuple(mix(c, (255, 246, 210), light) for c in r)
    top = 2 if down else 1
    s = Sprite(16, 16).part(rect(1, top, 14, 14), r)
    if not down:
        s.flat(rect(1, 13, 14, 14), mix(r[2], INK, .35))              # 板の厚み
        s.flat(rect(1, 12, 14, 12), r[2])
    s.flat(rect(5, top + 3, 10, top + 3), mix(r[1], r[2], .35))        # 木目
    for x in (3, 12):
        for y in (top + 2, 10):
            s.dots(GOLD[1], (x, y))
    return s.outline()


def panel():
    s = Sprite(16, 16).part(rect(1, 1, 14, 14), WOOD).flat(rect(3, 3, 12, 12), INK)
    return s.flat(rect(4, 4, 11, 11), mix(DWOOD[1], INK, .45)).outline()


def paper():
    s = Sprite(16, 16).part(rect(1, 1, 14, 14), ramp("f0dcb0")).outline()
    return s


START, PLANK = ramp("3f7d48"), ramp("8f5630")
UI = {
    "button": lambda: board(PLANK), "button_hover": lambda: board(PLANK, .18), "button_down": lambda: board(PLANK, down=True),
    "start": lambda: board(START), "start_hover": lambda: board(START, .18), "start_down": lambda: board(START, down=True),
    "panel": panel, "paper": paper,
}


def named(name, f):
    f.__name__ = name
    return f


GROUPS = {
    "Items": [potion, antidote, copper_sword, iron_sword, wooden_staff, cloth_armor, leather_shield, iron_armor,
              fairy_salve, elixir, silver_robe, stardust_staff, dragon_shield],
    "Customers": [warrior_a, warrior_b, mage_a, mage_b, priest_a, priest_b],
    "Characters": [shopkeeper, merchant],
    "Fixtures": [shelf_tool, shelf_weapon, shelf_armor, bargain_table, counter, plant, armor_stand, rug],
    "View": [floor_a, floor_b, entrance, road, wall_top, wall_side]
            + [named(n, lambda n=n: emote(n)) for n in EMOTES],
    "UI": [named(n, f) for n, f in UI.items()],
}


def scale(px, k):
    return {(x * k + i, y * k + j): c for (x, y), c in px.items() for i in range(k) for j in range(k)}


def preview(path, sprites):
    """全部を左上から並べた一覧。"""
    w, x, y, row, px = 36 * 8, 2, 2, 0, {}
    for s in sprites:
        if x + s.w + 2 > w:
            x, y, row = 2, y + row + 4, 0
        for (a, b), c in s.clipped().items():
            px[x + a, y + b] = c
        x, row = x + s.w + 4, max(row, s.h)
    h = y + row + 2
    for q in rect(0, 0, w - 1, h - 1):
        px.setdefault(q, (206, 186, 146))
    write_png(Path(path), w * 4, h * 4, scale(px, 4))


def main():
    sprites = []
    for folder, fs in GROUPS.items():
        for f in fs:
            s = f()
            sprites.append(s)
            k = UI_SCALE if folder == "UI" else SCALE
            write_png(OUT / folder / f"{f.__name__}.png", s.w * k, s.h * k, scale(s.clipped(), k))
    if len(sys.argv) > 1:
        preview(sys.argv[1], sprites)
    print(f"{len(sprites)} 枚を {OUT} に書き出しました")


if __name__ == "__main__":
    main()

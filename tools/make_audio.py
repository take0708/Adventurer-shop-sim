"""BGM と効果音を合成して WAV に書き出す（標準ライブラリだけで動く）。

使い方: python tools/make_audio.py
出力先: Assets/_Project/Audio/
  bgm_shop.wav          店の BGM（ヘ長調、4/4、32 小節）
  bgm_title.wav         タイトルとオープニングの BGM（店の曲のメロディを、ゆっくり静かに）
  bgm_ending.wav        エンディングの BGM（3 拍子）
  se_purchase.wav       客が買ってくれたとき
  se_nothing_found.wav  客が欲しいものを見つけられず帰るとき
曲も音色もこのファイルの中の数値だけで作っている（外部の音源や生成 AI は使わない）。

BGM は、曲の 1 周の前に「曲の終わり」、後ろに「曲の頭」を MARGIN 秒ずつ付けて書き出す。ゲームは読み込んだ後に
真ん中の 1 周だけを切り出してループする（SceneMusic.cs の MusicPlayer）。WebGL の圧縮はファイルの前後に短い無音を
付けるので、付け足した部分ごと捨てないと、くり返しの継ぎ目で途切れるため。
"""
import array
import math
import random
import wave
from functools import lru_cache
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "Assets" / "_Project" / "Audio"
RATE = 32000
MARGIN = .1  # 変えるときは MusicPlayer.Margin もそろえる
TAU = math.tau
NAMES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def midi(name):
    """"Bb5" → MIDI 番号。"""
    n = NAMES[name[0]] + 12 * (int(name[-1]) + 1)
    return n + name.count("#") - name[1:].count("b")


def freq(m):
    return 440.0 * 2 ** ((m - 69) / 12)


# ---- 音色 ----
# 減衰する楽器: (倍率, 音量, 半減までの秒数) の重ね合わせ
STRUCK = {
    "guitar": [(n, n ** -1.5, .42 / n ** .7) for n in range(1, 8)],
    "marimba": [(1, 1, .16), (3.93, .22, .05), (9.2, .06, .02)],
    "box": [(1, 1, .38), (2, .28, .25), (3.01, .12, .14), (5.4, .07, .06)],
    "bass": [(1, 1, .32), (2, .4, .2), (3, .12, .1)],
    "coin": [(1, 1, .1), (2.76, .12, .04)],
}


@lru_cache(maxsize=None)
def struck(kind, m, dur):
    """弾く・たたく音。dur 秒を過ぎたら 0.12 秒で消す。"""
    f = freq(m)
    total = int((dur + .12) * RATE)
    out = [0.0] * total
    for ratio, amp, half in STRUCK[kind]:
        if f * ratio > RATE * .45:
            continue
        w, k = TAU * f * ratio / RATE, .5 ** (1 / (half * RATE))
        a = amp
        for i in range(total):
            out[i] += a * math.sin(w * i)
            a *= k
    return shape(out, .003, .12)


@lru_cache(maxsize=None)
def ocarina(m, dur, bend=0.0, soft=False):
    """素朴な笛。伸ばすとゆっくり揺れる。bend は終わりまでに動く半音数。soft は角を取った、ふわっとした音。"""
    total = int((dur + .09) * RATE)
    out, phase = [], 0.0
    second, third, depth = (.05, 0, .05) if soft else (.16, .07, .12)
    for i in range(total):
        t = i / RATE
        vib = depth * min(1, max(0, t - .18) / .3) * math.sin(TAU * 5.1 * t)
        phase += TAU * freq(m + vib + bend * (i / total) ** 1.6) / RATE
        out.append(math.sin(phase) + second * math.sin(2 * phase) + third * math.sin(3 * phase))
    return shape(out, .06 if soft else .035, .2 if soft else .09)


@lru_cache(maxsize=None)
def shaker(variant):
    rnd, prev, out = random.Random(variant), 0.0, []
    for i in range(int(.07 * RATE)):
        n = rnd.uniform(-1, 1)
        out.append((n - prev) * math.exp(-i / RATE * 60))
        prev = n
    return shape(out, .008, .02)


def shape(s, attack, release):
    """出だしと終わりをなめらかにして、プチッという音を防ぐ。"""
    a, r = int(attack * RATE), int(release * RATE)
    for i in range(min(a, len(s))):
        s[i] *= i / a
    for i in range(min(r, len(s))):
        s[-1 - i] *= i / r
    return s


# ---- ミキサー ----
class Mix:
    def __init__(self, seconds, loop):
        self.n, self.loop = round(seconds * RATE), loop
        self.left, self.right, self.send = ([0.0] * self.n for _ in range(3))

    def add(self, s, t, vol, pan=0.0, wet=.2):
        """pan は -1（左）〜 1（右）。ループ曲では、はみ出した余韻を先頭に回す。"""
        gl, gr = vol * math.cos((pan + 1) * math.pi / 4), vol * math.sin((pan + 1) * math.pi / 4)
        gw, start = vol * wet, round(t * RATE)
        for i, v in enumerate(s, start):
            if i >= self.n:
                if not self.loop:
                    break
                i %= self.n
            self.left[i] += v * gl
            self.right[i] += v * gr
            self.send[i] += v * gw

    def reverb(self):
        """小さな木の部屋くらいの残響。ループ曲は 2 周させ、2 周目を使って継ぎ目をなくす。"""
        for out, delays in ((self.left, (.0297, .0371, .0411)), (self.right, (.0313, .0353, .0437))):
            for d in delays:
                size = int(d * RATE)
                buf, low, p = [0.0] * size, 0.0, 0
                for lap in range(2 if self.loop else 1):
                    keep = lap == 1 or not self.loop
                    for i, x in enumerate(self.send):
                        y = buf[p]
                        low = y * .6 + low * .4
                        buf[p] = x + low * .74
                        p = p + 1 if p + 1 < size else 0
                        if keep:
                            out[i] += y * .33

    def write(self, name, peak):
        self.reverb()
        if not self.loop:
            shape(self.left, .001, .08)
            shape(self.right, .001, .08)
        g = peak * 32767 / max(max(map(abs, self.left)), max(map(abs, self.right)))
        left, right = (self.with_margin(s) if self.loop else s for s in (self.left, self.right))
        pcm = array.array("h", (round(v * g) for lr in zip(left, right) for v in lr))
        OUT.mkdir(parents=True, exist_ok=True)
        with wave.open(str(OUT / name), "wb") as w:
            w.setnchannels(2)
            w.setsampwidth(2)
            w.setframerate(RATE)
            w.writeframes(pcm.tobytes())
        print(f"{name}: {len(left) / RATE:.2f} 秒")

    @staticmethod
    def with_margin(s):
        """前に曲の終わり、後ろに曲の頭を付ける。"""
        size = round(MARGIN * RATE)
        return s[-size:] + s + s[:size]


# ---- BGM ----
SWING = .16  # 裏拍を少し遅らせて、のんびり弾ませる

# 和音: (ベース, 伴奏の 4 音)
CHORDS = {
    "F": ("F2", "A3 C4 F4 A4"), "C/E": ("E2", "G3 C4 E4 G4"), "Dm": ("D2", "A3 D4 F4 A4"),
    "Am": ("A2", "A3 C4 E4 A4"), "Bb": ("Bb2", "Bb3 D4 F4 Bb4"), "F/A": ("A2", "A3 C4 F4 A4"),
    "Gm": ("G2", "Bb3 D4 G4 Bb4"), "C7": ("C2", "Bb3 C4 E4 G4"), "C": ("C2", "G3 C4 E4 G4"),
}
# メロディ: 長さは 8 分音符いくつ分か（4 拍子は 1 小節 8、3 拍子は 6）。「音名:長さ」、- は休み
# まとまり = (和音, メロディ, メロディを弾く楽器)
OPEN = ["C5:2 F5:2 A5:3 G5:1", "G5:2 E5:2 C5:4", "D5:2 F5:2 A5:2 F5:2", "E5:3 C5:1 E5:4"]
SHOP = [
    ("F C/E Dm Am Bb F/A Gm C7", OPEN + [
        "D5:2 F5:2 Bb5:3 A5:1", "A5:2 F5:2 C5:4", "Bb5:2 A5:2 G5:2 D5:2", "G5:5 -:3"], ("ocarina",)),
    ("F C/E Dm Am Bb C7 F F", OPEN + [
        "D5:2 F5:2 Bb5:2 D6:2", "C6:3 Bb5:1 G5:2 E5:2", "F5:5 -:3", "-:4 A5:1 C6:1 A5:2"], ("marimba", "box")),
    ("Bb C Am Dm Gm C F C7", [
        "D6:4 Bb5:2 D6:2", "C6:3 G5:1 E5:4", "C6:4 A5:2 C6:2", "A5:3 F5:1 D5:4",
        "G5:2 A5:2 Bb5:2 G5:2", "G5:2 C6:2 E5:4", "F5:2 A5:2 C6:4", "Bb5:2 A5:2 G5:4"], ("ocarina",)),
    ("F C/E Dm Am Bb C7 F C7", OPEN + [
        "D5:2 F5:2 Bb5:2 D6:2", "C6:3 Bb5:1 G5:2 E5:2", "F5:6 -:2", "-:4 G5:2 E5:2"], ("ocarina", "box")),
]


TITLE = [
    ("Bb C7 Am Dm Gm C7 F F", [
        "D5:3 F5:1 Bb5:4", "G5:3 E5:1 C5:4", "C5:2 E5:2 A5:4", "F5:3 A5:1 D5:4",
        "D5:2 G5:2 Bb5:4", "A5:2 G5:2 E5:4", "F5:6 -:2", "-:4 C5:2 F5:2"], ("box",)),
    ("F C/E Dm Am Bb F/A Gm C7", OPEN + [
        "D5:2 F5:2 Bb5:4", "A5:3 F5:1 C5:4", "Bb5:2 A5:2 G5:4", "G5:6 -:2"], ("ocarina", "box")),
]
WALTZ = ["C5:2 F5:2 A5:2", "G5:4 E5:2", "F5:2 A5:2 D6:2", "C6:6"]
ENDING = [
    ("F C/E Dm Am Bb F/A Gm C7", WALTZ + [
        "Bb5:2 D6:2 Bb5:2", "A5:4 F5:2", "G5:2 Bb5:2 A5:2", "G5:6"], ("ocarina",)),
    ("F C/E Dm Am Bb C7 F F", WALTZ + [
        "Bb5:2 D6:2 Bb5:2", "C6:2 Bb5:2 G5:2", "F5:6", "-:2 A5:2 C6:2"], ("ocarina", "box")),
    ("Bb C7 Am Dm Gm C7 F C7", [
        "D6:4 Bb5:2", "C6:4 G5:2", "A5:2 C6:2 E5:2", "F5:6",
        "G5:2 Bb5:2 D6:2", "C6:2 Bb5:2 G5:2", "F5:6", "-:2 G5:2 E5:2"], ("box", "marimba")),
]


def bgm(name, sections, bpm, pattern=(0, 2, 1, 3, 0, 2, 3, 1), swing=SWING, rhythm=False, answer=None):
    """
    pattern は伴奏の弾き順で、長さが 1 小節の 8 分音符の数になる。
    rhythm なら 2 番目のまとまりから軽いリズムを入れる。answer はオルゴールが合いの手を入れるまとまりの番号。
    """
    size = len(pattern)
    bars = sum(len(c.split()) for c, _, _ in sections)
    # 1 周を 0.01 秒単位にそろえる（WebGL のループの終わりは 1000 分の 1 秒単位に切り捨てられる）
    seconds = round(bars * size * 60 / bpm / 2, 2)
    eighth = seconds / (bars * size)

    def at(eighths):
        """曲の先頭から数えた 8 分音符の位置 → 秒。"""
        return (eighths + (swing if eighths % 2 else 0)) * eighth

    mix, rnd, bar = Mix(seconds, True), random.Random(7), 0
    for si, (chords, melody, leads) in enumerate(sections):
        for chord, line in zip(chords.split(), melody, strict=True):
            top = bar * size
            bass, tones = CHORDS[chord]
            root, tones = midi(bass), [midi(x) for x in tones.split()]
            mix.add(struck("bass", root, 1.0), at(top), .34, 0, .05)
            if size == 8:
                fifth = root + 7 if chord not in ("C/E", "F/A") else root + 8
                mix.add(struck("bass", fifth, .8), at(top + 4), .25, 0, .05)
            for step, tone in enumerate(pattern):
                mix.add(struck("guitar", tones[tone], .7), at(top + step),
                        (.15 if step % 4 else .19) * rnd.uniform(.88, 1.08), -.35, .25)
            if rhythm and si:
                for step in range(size):
                    mix.add(shaker(step % 3), at(top + step), .035 if step % 4 == 2 else .015, .45, .1)
            if si == answer:
                for step, tone in ((5, 1), (6, 2), (7, 3)):
                    mix.add(struck("box", tones[tone] + 12, .9), at(top + step), .07, .5, .4)
            pos = 0
            for token in line.split():
                note, length = token.split(":")
                length = int(length)
                if note != "-":
                    m, dur = midi(note), round(length * eighth * .92, 3)
                    if "ocarina" in leads:
                        mix.add(ocarina(m, dur), at(top + pos), .24, .08, .35)
                    if "marimba" in leads:
                        mix.add(struck("marimba", m, .8), at(top + pos), .36, .1, .3)
                    if "box" in leads:
                        # オルゴールだけで弾くときは、伴奏に埋もれないように大きくする
                        mix.add(struck("box", m + 12, 1.2), at(top + pos), .1 if len(leads) > 1 else .2, .35, .4)
                pos += length
            assert pos == size, line
            bar += 1
    mix.write(name, .6)


# ---- 効果音（BGM と同じヘ長調の音だけを使い、重なっても濁らないようにする） ----
def se_purchase():
    """小さなチャリン＋上がっていく鈴。何度も鳴るので、木の音を混ぜて丸くし、BGM になじむ大きさにする。"""
    mix = Mix(1.1, False)
    mix.add(struck("coin", midi("C6"), .3), 0, .16, -.1, .2)
    mix.add(struck("coin", midi("F6"), .4), .07, .16, .1, .2)
    for i, name in enumerate(("F5", "A5", "C6", "F6")):
        mix.add(struck("box", midi(name), .6), .1 + i * .07, .2, -.2 + i * .13, .35)
        mix.add(struck("marimba", midi(name), .5), .1 + i * .07, .16, -.2 + i * .13, .3)
    mix.write("se_purchase.wav", .25)


def se_nothing_found():
    """ぽ、ぽわ〜ん。木の音を主役に、笛はうしろでふわっと添える。しょんぼりするが、責める感じにはしない。"""
    mix = Mix(1.15, False)
    mix.add(ocarina(midi("A4"), .2, soft=True), 0, .11, 0, .3)
    mix.add(struck("marimba", midi("A4"), .4), 0, .32, 0, .25)
    mix.add(ocarina(midi("F4"), .5, -1.0, soft=True), .2, .13, 0, .3)
    mix.add(struck("marimba", midi("F4"), .5), .2, .32, 0, .25)
    mix.write("se_nothing_found.wav", .2)


if __name__ == "__main__":
    se_purchase()
    se_nothing_found()
    bgm("bgm_shop.wav", SHOP, 100, rhythm=True, answer=2)
    bgm("bgm_title.wav", TITLE, 84)
    bgm("bgm_ending.wav", ENDING, 92, pattern=(0, 2, 1, 3, 2, 1), swing=0)

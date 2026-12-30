"""Makes the demo's stand-in pictures: the platform, the train, and Maya and Julian. Flat and plain on purpose: put real
art over the files of the same name and nothing else has to change.   python Tools/make_art.py"""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont
ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets")
W, H = 1920, 1080

def gradient(top, bottom, size=(W, H)):
    strip = Image.new("RGB", (1, size[1]))
    for y in range(size[1]):
        t = y / (size[1] - 1)
        strip.putpixel((0, y), tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)))
    return strip.resize(size)

def glow(img, x, y, r, colour, strength):
    layer = Image.new("RGB", img.size)
    d = ImageDraw.Draw(layer)
    d.ellipse([x - r * .45, y - r * .45, x + r * .45, y + r * .45], fill=tuple(int(c * strength) for c in colour))
    small = layer.resize((img.width // 8, img.height // 8)).filter(ImageFilter.GaussianBlur(r / 28)).resize(img.size, Image.BICUBIC)
    return ImageChops.add(img, small)

def font(size, bold=True):
    return ImageFont.truetype(os.path.join(os.environ.get("WINDIR", "C:/Windows"), "Fonts", "segoeuib.ttf" if bold else "segoeui.ttf"), size)

def rain(img, seed, amount=700, bright=70):
    rnd = random.Random(seed)
    layer = Image.new("RGB", img.size)
    d = ImageDraw.Draw(layer)
    for _ in range(amount):
        x, y, l = rnd.uniform(0, W + 200), rnd.uniform(-60, H), rnd.uniform(24, 80)
        v = int(rnd.uniform(.25, 1) * bright)
        d.line([x, y, x - l * .22, y + l], fill=(v, int(v * 1.08), int(v * 1.25)), width=rnd.choice([1, 1, 2]))
    return ImageChops.add(img, layer.filter(ImageFilter.GaussianBlur(.7)))

def platform(train=False):
    rnd = random.Random(4)
    img = gradient((9, 13, 30), (32, 42, 70))
    d = ImageDraw.Draw(img)
    for i in range(46):  # the city, far off
        x = i * 44 - 20; h = rnd.randint(60, 250)
        d.rectangle([x, 640 - h, x + rnd.randint(34, 60), 640], fill=(17, 23, 44))
        for _ in range(h // 26):
            if rnd.random() < .5:
                wx, wy = x + rnd.randint(4, 32), 640 - rnd.randint(10, h - 6)
                d.rectangle([wx, wy, wx + 4, wy + 6], fill=(150, 125, 70))
    img = img.filter(ImageFilter.GaussianBlur(3))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 640, W, 740], fill=(20, 24, 38))  # the track bed
    for y in (676, 712): d.line([0, y, W, y], fill=(74, 84, 108), width=4)
    if train:
        d.polygon([(0, 250), (1090, 330), (1290, 420), (1330, 700), (0, 780)], fill=(36, 52, 84))
        d.polygon([(0, 640), (1326, 640), (1330, 668), (0, 690)], fill=(196, 146, 62))
        for i in range(7):
            x = 40 + i * 152; t = x / 1200
            d.polygon([(x, 372 + 44 * t), (x + 112, 378 + 44 * t), (x + 112, 560 + 20 * t), (x, 566 + 20 * t)], fill=(250, 222, 150))
        d.polygon([(1130, 420), (1262, 448), (1286, 560), (1150, 560)], fill=(150, 184, 214))
    ground = gradient((46, 52, 72), (22, 25, 38), (W, 340))
    img.paste(ground, (0, 740))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 740, W, 758], fill=(206, 172, 70))
    for i in range(-6, 26): d.line([960 + (i - 10) * 90, 758, 960 + (i - 10) * 230, H], fill=(33, 37, 54), width=2)
    for y in (800, 868, 968): d.line([0, y, W, y], fill=(33, 37, 54), width=2)
    d.polygon([(0, 0), (W, 0), (W, 120), (0, 170)], fill=(15, 18, 30))  # the tin roof
    for x in range(0, W, 40): d.line([x, 0, x - 24, 168 - x * .026], fill=(27, 32, 50), width=3)
    for x in (250, 960, 1670):
        d.rectangle([x - 15, 130, x + 15, 800], fill=(24, 29, 46)); d.rectangle([x - 26, 786, x + 26, 806], fill=(24, 29, 46))
    d.rectangle([1370, 470, 1640, 800], fill=(30, 36, 54)); d.rectangle([1398, 510, 1612, 660], fill=(235, 190, 110)); d.line([1505, 510, 1505, 660], fill=(30, 36, 54), width=7)  # the booth
    d.rectangle([1440, 622, 1462, 660], fill=(74, 48, 32)); d.rectangle([1360, 455, 1650, 474], fill=(18, 21, 34))
    for y in (690, 716, 742): d.rectangle([420, y, 800, y + 13], fill=(92, 62, 42))  # a bench
    for x in (450, 760): d.rectangle([x, 690, x + 11, 812], fill=(20, 23, 34))
    d.rectangle([470, 262, 750, 330], fill=(20, 60, 74), outline=(190, 205, 215), width=4); d.text((610, 295), "PLATFORM 2", font=font(36), fill=(230, 238, 242), anchor="mm")
    for x in (520, 700): d.line([x, 150, x, 262], fill=(60, 68, 88), width=4)
    for x, s in ((600, 1), (1310, .9)):
        img = glow(img, x, 200, 420, (255, 206, 130), .62 * s); img = glow(img, x, 880, 460, (150, 118, 78), .34 * s)
        ImageDraw.Draw(img).ellipse([x - 24, 176, x + 24, 206], fill=(255, 238, 196))
    img = glow(img, 1505, 590, 380, (220, 160, 80), .35)
    if train:
        for x, y in ((1200, 610), (1300, 606)):
            img = glow(img, x, y, 300, (255, 244, 214), .5); ImageDraw.Draw(img).ellipse([x - 24, y - 24, x + 24, y + 24], fill=(255, 255, 250))
        beam = Image.new("RGB", (W, H)); ImageDraw.Draw(beam).polygon([(1240, 590), (W, 480), (W, 1010), (1240, 630)], fill=(120, 116, 100))
        img = ImageChops.add(img, beam.filter(ImageFilter.GaussianBlur(46)))
    shine = img.crop((0, 420, W, 740)).transpose(Image.FLIP_TOP_BOTTOM).resize((W, 322)).filter(ImageFilter.GaussianBlur(11))  # wet concrete
    img.paste(Image.blend(img.crop((0, 758, W, H)), shine, .34), (0, 758))
    return rain(img, 7, 900 if train else 700)

# ---- People: drawn at twice the size and brought down, so edges are smooth.
S = 2
def person(kind, mood):
    w, h = 720, 1440
    img = Image.new("RGBA", (w * S, h * S))
    d = ImageDraw.Draw(img)
    def P(pts): return [(x * S, y * S) for x, y in pts]
    def poly(pts, c): d.polygon(P(pts), fill=c)
    def oval(x, y, rx, ry, c): d.ellipse([(x - rx) * S, (y - ry) * S, (x + rx) * S, (y + ry) * S], fill=c)
    def line(pts, c, t): d.line(P(pts), fill=c, width=int(t * S), joint="curve")
    def arc(x, y, rx, ry, a, b, c, t): d.arc([(x - rx) * S, (y - ry) * S, (x + rx) * S, (y + ry) * S], a, b, fill=c, width=int(t * S))
    maya = kind == "maya"
    skin, shade = ((198, 140, 106), (168, 110, 82)) if maya else ((226, 188, 162), (192, 150, 128))
    hair = (38, 26, 32) if maya else (96, 90, 96)
    coat, dark, trim = ((166, 58, 62), (126, 40, 48), (236, 206, 160)) if maya else ((38, 50, 78), (26, 34, 56), (206, 166, 82))
    cx, wide = 360, 1.0 if maya else 1.14
    if maya: oval(cx, 300, 146, 176, hair); poly([(222, 300), (498, 300), (520, 560), (440, 600), (280, 600), (200, 560)], hair)
    poly([(cx - 40, 400), (cx + 40, 400), (cx + 50, 540), (cx - 50, 540)], shade)
    a = 172 * wide
    poly([(cx - 60, 500), (cx + 60, 500), (cx + a, 572), (cx + a + 34, 1000), (cx + a + 30, 1440), (cx - a - 30, 1440), (cx - a - 34, 1000), (cx - a, 572)], coat)
    poly([(cx - a, 572), (cx - a - 34, 1000), (cx - a - 30, 1440), (cx - a + 40, 1440), (cx - a + 44, 780)], dark)
    poly([(cx + a, 572), (cx + a + 34, 1000), (cx + a + 30, 1440), (cx + a - 40, 1440), (cx + a - 44, 780)], dark)
    if maya:
        poly([(cx - 96, 478), (cx + 96, 478), (cx + 112, 566), (cx, 610), (cx - 112, 566)], trim)  # a scarf
        poly([(cx + 26, 580), (cx + 84, 566), (cx + 96, 830), (cx + 40, 838)], (214, 180, 132))
        line([(cx - 8, 610), (cx - 14, 1440)], dark, 5)
        for y in (720, 860, 1000): oval(cx - 36, y, 11, 11, trim)
        line([(cx - 150, 560), (cx + 130, 1060)], (70, 48, 40), 17)
    else:
        poly([(cx - 58, 500), (cx + 58, 500), (cx, 760)], (222, 226, 232)); poly([(cx - 13, 530), (cx + 13, 530), (cx + 20, 700), (cx, 742), (cx - 20, 700)], (112, 40, 46))
        poly([(cx - 62, 498), (cx - 108, 560), (cx - 30, 790), (cx, 760)], dark); poly([(cx + 62, 498), (cx + 108, 560), (cx + 30, 790), (cx, 760)], dark)
        for y in (840, 960, 1080): oval(cx - 46, y, 12, 12, trim); oval(cx + 46, y, 12, 12, trim)
        d.rounded_rectangle([(cx + 66) * S, 672 * S, (cx + 150) * S, 700 * S], 5 * S, fill=trim)
    oval(cx, 310, 110 if maya else 108, 142, skin)
    oval(cx - 110, 322, 17, 28, shade); oval(cx + 110, 322, 17, 28, shade)
    if maya:
        d.pieslice([(cx - 130) * S, 144 * S, (cx + 130) * S, 420 * S], 180, 360, fill=hair)
        poly([(cx - 130, 280), (cx + 60, 200), (cx - 30, 288), (cx - 112, 330)], hair); poly([(cx + 40, 200), (cx + 130, 280), (cx + 116, 340), (cx + 88, 286)], hair)
    else:
        poly([(cx - 112, 300), (cx - 116, 226), (cx + 116, 226), (cx + 112, 300), (cx + 94, 250), (cx - 94, 250)], hair)
        poly([(cx - 138, 214), (cx - 106, 126), (cx + 106, 126), (cx + 138, 214)], coat); poly([(cx - 130, 208), (cx + 130, 208), (cx + 146, 246), (cx, 262), (cx - 146, 246)], (18, 22, 36))
        line([(cx - 130, 204), (cx + 130, 204)], trim, 10); oval(cx, 168, 20, 20, trim)
    ink, white = (40, 28, 34), (248, 246, 244)
    big = {"surprised": 1.3, "smile": .8, "happy": .8}.get(mood, 1.0)
    for side in (-1, 1):
        ex, ey = cx + side * 45, 326
        if mood == "happy": arc(ex, ey + 8, 21, 17, 200, 340, ink, 6)
        else:
            oval(ex, ey, 21, 14 * big, white); oval(ex + (4 if not maya else 0), ey, 10, 12 * min(big, 1.1), (74, 46, 34) if maya else (74, 104, 126)); oval(ex + (4 if not maya else 0), ey, 5, 6, ink)
            arc(ex, ey + 1, 23, 16 * big, 195, 345, ink, 5)
        inner, outer = {"worried": (-13, 5), "surprised": (-15, -13), "angry": (9, -9)}.get(mood, (0, -1))
        line([(cx + side * 22, 292 + inner), (cx + side * 70, 294 + outer)], hair if maya else (74, 70, 76), 8)
    line([(cx + 2, 340), (cx + 9, 374), (cx - 5, 378)], shade, 5)
    if mood == "surprised": oval(cx, 414, 13, 17, (110, 44, 48))
    elif mood == "worried": arc(cx, 428, 27, 16, 205, 335, (120, 54, 54), 6)
    elif mood == "happy": d.chord([(cx - 32) * S, 386 * S, (cx + 32) * S, 432 * S], 0, 180, fill=(120, 46, 50))
    elif mood == "smile": arc(cx, 396, 32, 20, 18, 150, (130, 66, 62), 6)
    else: line([(cx - 22, 412), (cx + 22, 411)], (130, 66, 62), 6)
    img = img.resize((w, h), Image.LANCZOS)
    # Cool light from the rain, warmer from the lamp side.
    cool = Image.new("RGBA", img.size, (24, 34, 74, 255)); mixed = Image.blend(img.convert("RGB"), cool.convert("RGB"), .2)
    out = mixed.convert("RGBA"); out.putalpha(img.getchannel("A"))
    return out

def thermos():
    img = Image.new("RGBA", (1024, 1024)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([370, 300, 654, 930], 46, fill=(52, 92, 88)); d.rounded_rectangle([370, 300, 440, 930], 40, fill=(76, 124, 118))
    d.rectangle([370, 420, 654, 446], fill=(196, 202, 206)); d.rectangle([370, 820, 654, 846], fill=(196, 202, 206)); d.rounded_rectangle([392, 130, 632, 310], 34, fill=(186, 192, 198)); d.rounded_rectangle([392, 130, 452, 310], 30, fill=(222, 226, 230))
    return img.resize((512, 512), Image.LANCZOS)

if __name__ == "__main__":
    def save(img, name):
        path = os.path.join(ROOT, name); os.makedirs(os.path.dirname(path), exist_ok=True); img.save(path, optimize=False); print(name)
    save(platform(), "Pictures/Rainy Platform.png"); save(platform(True), "Pictures/The 11.48.png"); save(thermos(), "Pictures/Thermos.png")
    for who, moods in {"maya": ["calm", "worried", "surprised", "happy"], "julian": ["calm", "smile"]}.items():
        for m in moods: save(person(who, m), f"Characters/{who}_{m}.png")

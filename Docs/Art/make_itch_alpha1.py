"""Arte da pagina do itch.io para o ALPHA 1, na identidade cassette futurism (logo novo, ambar e creme).

Gera em Docs/Itch/Alpha1:
  banner.png      960x240, fundo transparente, logo do jogo (cabecalho do tema)
  background.png  1920x1080, espaco escuro e quente com linhas de varredura (fundo do tema)
  cover.png       630x500, capa das listagens (logo sobre uma foto do jogo, selo ALPHA 1)

    python Docs/Art/make_itch_alpha1.py
"""
import os
import random

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LOGO = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources", "PulseFactor_Logo_Cassette.png")
FONTS = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources", "Fonts")
SHOT = os.path.join(ROOT, "Logs", "Snapshots", "40_planet_aster.png")  # foto sem HUD
OUT = os.path.join(ROOT, "Docs", "Itch", "Alpha1")

CREAM, YELLOW, ORANGE, RED = (239, 227, 200), (242, 182, 50), (236, 111, 30), (217, 64, 43)
AMBER, BG = (255, 176, 64), (10, 7, 4)


def logo(width):
    img = Image.open(LOGO).convert("RGBA")
    return img.resize((width, int(img.height * width / img.width)), Image.LANCZOS)


def space(w, h, seed, nebula=True):
    rng = random.Random(seed)
    img = Image.new("RGB", (w, h), BG)
    if nebula:
        neb = Image.new("RGB", (w, h), BG)
        d = ImageDraw.Draw(neb)
        for _ in range(16):
            x, y = rng.uniform(0, w), rng.uniform(0, h)
            r = rng.uniform(0.12, 0.35) * w
            d.ellipse((x - r, y - r, x + r, y + r), fill=rng.choice([(34, 18, 8), (26, 14, 6), (40, 22, 10), (18, 12, 14)]))
        img = Image.blend(img, neb.filter(ImageFilter.GaussianBlur(w / 14)), 0.9)
    d = ImageDraw.Draw(img)
    for _ in range(int(w * h / 2600)):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        b = rng.choice([90, 120, 160, 210])
        d.point((x, y), fill=(b, int(b * 0.92), int(b * 0.8)))
    for _ in range(int(w * h / 90000)):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        d.ellipse((x - 1, y - 1, x + 1, y + 1), fill=(245, 235, 215))
    for y in range(0, h, 3):  # linhas de varredura bem leves
        d.line((0, y, w, y), fill=(0, 0, 0), width=1)
    return Image.blend(img, Image.new("RGB", (w, h), BG), 0.0)


def stripes(d, x, y, width, h=4, gap=7):
    for i, c in enumerate((CREAM, YELLOW, ORANGE, RED)):
        d.rectangle((x, y + i * gap, x + int(width * (1 - i * 0.06)), y + i * gap + h - 1), fill=c)


def banner():
    img = Image.new("RGBA", (960, 240), (0, 0, 0, 0))
    lg = logo(820)
    img.paste(lg, ((960 - lg.width) // 2, (240 - lg.height) // 2), lg)
    img.save(os.path.join(OUT, "banner.png"))


def background():
    """Fundo que emenda sozinho (o itch repete na horizontal e na vertical): nebulosa desenhada com copias nas
    bordas e desfocada sobre o ladrilho 3x3; estrelas e linhas de varredura com periodo que divide o tamanho."""
    w, h = 1920, 1080
    rng = random.Random(41)
    neb = Image.new("RGB", (w, h), BG)
    d = ImageDraw.Draw(neb)
    for _ in range(18):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        r = rng.uniform(0.10, 0.30) * w
        c = rng.choice([(30, 16, 7), (24, 13, 6), (36, 20, 9), (17, 11, 12)])
        for dx in (-w, 0, w):
            for dy in (-h, 0, h):
                d.ellipse((x + dx - r, y + dy - r, x + dx + r, y + dy + r), fill=c)
    big = Image.new("RGB", (w * 3, h * 3))
    for i in range(3):
        for j in range(3):
            big.paste(neb, (i * w, j * h))
    big = big.filter(ImageFilter.GaussianBlur(w / 14))
    img = Image.blend(Image.new("RGB", (w, h), BG), big.crop((w, h, 2 * w, 2 * h)), 0.85)
    d = ImageDraw.Draw(img)
    for _ in range(int(w * h / 2600)):
        x, y = rng.randrange(w), rng.randrange(h)
        b = rng.choice([80, 110, 150, 200])
        d.point((x, y), fill=(b, int(b * 0.92), int(b * 0.8)))
    for _ in range(int(w * h / 90000)):
        x, y = rng.randrange(2, w - 2), rng.randrange(2, h - 2)
        d.ellipse((x - 1, y - 1, x + 1, y + 1), fill=(245, 235, 215))
    for y in range(0, h, 3):  # 1080 / 3: as linhas continuam certinhas no proximo ladrilho
        d.line((0, y, w, y), fill=(0, 0, 0))
    img.save(os.path.join(OUT, "background.png"))


def cover():
    w, h = 630, 500
    if os.path.exists(SHOT):
        shot = Image.open(SHOT).convert("RGB")
        s = max(w / shot.width, h / shot.height)
        shot = shot.resize((int(shot.width * s), int(shot.height * s)), Image.LANCZOS)
        x0, y0 = (shot.width - w) // 2, (shot.height - h) // 2
        img = shot.crop((x0, y0, x0 + w, y0 + h))
        img = Image.blend(img, Image.new("RGB", (w, h), BG), 0.45)
    else:
        img = space(w, h, 7)
    # faixa escura atras do logo
    grad = Image.new("L", (w, h), 0)
    gd = ImageDraw.Draw(grad)
    for y in range(h):
        gd.line((0, y, w, y), fill=int(210 * max(0, 1 - abs(y - 190) / 170)))
    img = Image.composite(Image.new("RGB", (w, h), BG), img, grad)
    lg = logo(560)
    img.paste(lg, ((w - lg.width) // 2, 110), lg)
    d = ImageDraw.Draw(img)
    mono = ImageFont.truetype(os.path.join(FONTS, "ShareTechMono-Regular.ttf"), 22)
    title = ImageFont.truetype(os.path.join(FONTS, "ChakraPetch-BoldItalic.ttf"), 34)
    # selo ALPHA 1 no canto
    d.rectangle((22, h - 74, 206, h - 26), fill=BG, outline=AMBER, width=2)
    d.text((38, h - 70), "ALPHA 1", font=title, fill=CREAM)
    d.text((w - 24, h - 52), "> TAU CETI // FRONTEIRA", font=mono, fill=AMBER, anchor="ra")
    stripes(d, 22, h - 18, w - 44, h=3, gap=5)
    d.rectangle((0, 0, w - 1, h - 1), outline=(150, 96, 34))
    img.save(os.path.join(OUT, "cover.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    banner()
    background()
    cover()
    print("ok", OUT)

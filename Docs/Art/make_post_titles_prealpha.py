"""Titulos do post do Pre-Alpha na identidade ANTIGA do jogo (logo ciano com brilho e linha de pulso laranja).

Gera em Docs/Posts/Titulos/PreAlpha: <id>.png (parado) e <id>.gif (o pulso corre pela linha laranja).

    python Docs/Art/make_post_titles_prealpha.py
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Docs", "Posts", "Titulos", "PreAlpha")
FONT = r"C:\Windows\Fonts\bahnschrift.ttf"  # angular, a mais parecida com as letras do logo antigo

W, H = 960, 140
BG = (3, 8, 15)
CYAN_TOP, CYAN_BOT, GLOW = (170, 240, 255), (70, 205, 255), (40, 170, 255)
ORANGE, ORANGE_GLOW = (255, 140, 30), (255, 110, 10)

TITLES = {
    "prealpha": "PRÉ-ALPHA 0.0.1",
    "voo": "VOO E DOBRA",
    "exploracao": "EXPLORAÇÃO",
    "estacoes": "ESTAÇÕES",
    "comercio": "COMÉRCIO E CONTRATOS",
    "naves": "NAVES E ESTALEIRO",
    "mundo": "MUNDO VIVO",
    "controles": "CONTROLES",
}


def font(size):
    f = ImageFont.truetype(FONT, size)
    try:
        f.set_variation_by_name("Bold")
    except Exception:
        pass
    return f


TITLE_FONT = font(64)


def stars(seed):
    rng = random.Random(seed)
    img = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(img)
    for _ in range(90):
        x, y, b = rng.uniform(0, W), rng.uniform(0, H), rng.choice([70, 110, 160, 220])
        d.point((x, y), fill=(int(b * 0.85), int(b * 0.95), b))
    return img


def gradient_text(text):
    """Texto ciano em degrade com brilho, como o logo antigo."""
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).text((28, 14), text, font=TITLE_FONT, fill=255)
    grad = Image.new("RGB", (W, H))
    gd = ImageDraw.Draw(grad)
    for y in range(H):
        t = min(1.0, max(0.0, (y - 20) / 60))
        gd.line((0, y, W, y), fill=tuple(int(a + (b - a) * t) for a, b in zip(CYAN_TOP, CYAN_BOT)))
    return mask, grad


def pulse_line(d, y, x0, x1, spike_x):
    """Linha laranja com o batimento (pico) na posicao spike_x."""
    pts = [(x0, y)]
    for dx, dy in ((-34, 0), (-22, -14), (-10, 22), (2, -30), (14, 8), (24, 0)):
        pts.append((spike_x + dx, y + dy))
    pts.append((x1, y))
    pts = sorted(pts, key=lambda p: p[0])
    d.line(pts, fill=255, width=4, joint="curve")  # mascara (L)


def frame(text, spike_x):
    img = stars(len(text))
    mask, grad = gradient_text(text)
    glow = Image.new("RGB", (W, H), GLOW)
    img = Image.composite(glow, img, mask.filter(ImageFilter.GaussianBlur(9)).point(lambda v: int(v * 0.75)))
    img = Image.composite(grad, img, mask)
    tw = ImageDraw.Draw(img).textlength(text, font=TITLE_FONT)
    line = Image.new("L", (W, H), 0)
    pulse_line(ImageDraw.Draw(line), H - 26, 28, max(28 + tw, 320), spike_x)
    img = Image.composite(Image.new("RGB", (W, H), ORANGE_GLOW), img, line.filter(ImageFilter.GaussianBlur(5)).point(lambda v: int(v * 0.7)))
    img = Image.composite(Image.new("RGB", (W, H), ORANGE), img, line)
    return img


def make(key, text):
    tw = ImageDraw.Draw(Image.new("RGB", (1, 1))).textlength(text, font=TITLE_FONT)
    end = max(28 + tw, 320)
    rest = 28 + (end - 28) * 0.42
    frame(text, rest).save(os.path.join(OUT, key + ".png"))
    frames, durations = [], []
    steps = 24
    for i in range(steps + 1):  # o pulso corre da esquerda para a direita
        x = 28 + 40 + (end - 28 - 80) * i / steps
        frames.append(frame(text, x)); durations.append(45)
    frames.append(frame(text, rest)); durations.append(1400)  # descansa no meio, como no logo
    pal = [f.convert("P", palette=Image.ADAPTIVE, colors=96) for f in frames]
    pal[0].save(os.path.join(OUT, key + ".gif"), save_all=True, append_images=pal[1:], duration=durations, loop=0, optimize=True)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for k, t in TITLES.items():
        make(k, t)
    print("ok", len(TITLES), OUT)

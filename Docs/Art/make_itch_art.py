# Capa (630x500) e banner (960x240) da pagina do itch.io, a partir do logo do jogo.
import os
import random
from PIL import Image, ImageDraw, ImageFilter

ROOT = r"E:\UNITY_PROJECTS\PulseFactor"
LOGO = os.path.join(ROOT, r"Assets\_Project\UI\Resources\PulseFactor_Logo.png")
OUT = os.path.join(ROOT, r"Docs\Itch")


def space(w, h, seed):
    rng = random.Random(seed)
    img = Image.new("RGB", (w, h), (3, 8, 15))
    nebula = Image.new("RGB", (w, h), (3, 8, 15))
    d = ImageDraw.Draw(nebula)
    for _ in range(14):
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        r = rng.uniform(0.15, 0.4) * w
        c = rng.choice([(10, 42, 68), (6, 30, 52), (34, 22, 46)])
        d.ellipse((x - r, y - r, x + r, y + r), fill=c)
    img = Image.blend(img, nebula.filter(ImageFilter.GaussianBlur(w * 0.09)), 0.75)
    d = ImageDraw.Draw(img)
    for _ in range(int(w * h / 900)):
        x, y = rng.randrange(w), rng.randrange(h)
        v = rng.randint(90, 255)
        tint = rng.choice([(v, v, v), (int(v * 0.8), int(v * 0.9), v), (v, int(v * 0.9), int(v * 0.75))])
        d.point((x, y), fill=tint)
    for _ in range(int(w * h / 22000)):
        x, y = rng.randrange(w), rng.randrange(h)
        d.ellipse((x - 1, y - 1, x + 1, y + 1), fill=(235, 245, 255))
    return img


def compose(w, h, logo_width, seed, name):
    img = space(w, h, seed).convert("RGBA")
    logo = Image.open(LOGO).convert("RGBA")
    logo = logo.crop(logo.getbbox())
    logo = logo.resize((logo_width, int(logo.height * logo_width / logo.width)), Image.LANCZOS)
    img.alpha_composite(logo, ((w - logo.width) // 2, (h - logo.height) // 2))
    img.convert("RGB").save(os.path.join(OUT, name))


os.makedirs(OUT, exist_ok=True)
compose(630, 500, 560, 7, "capa_630x500.png")


def transparent_banner(w, h, logo_width, name):
    # Banner so com o logo: fundo transparente, para o fundo da pagina aparecer atras.
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    logo = Image.open(LOGO).convert("RGBA")
    logo = logo.crop(logo.getbbox())
    logo = logo.resize((logo_width, int(logo.height * logo_width / logo.width)), Image.LANCZOS)
    img.alpha_composite(logo, ((w - logo.width) // 2, (h - logo.height) // 2))
    img.save(os.path.join(OUT, name))


transparent_banner(960, 240, 860, "banner_960x240.png")
print("ok")

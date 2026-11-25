"""Imagem de perfil (redes sociais): monograma "PF" grande, legivel mesmo pequeno, no estilo do logo
(Chakra Petch inclinada, sombra vermelha, as quatro listras da marca e a linha de pulso), com "PULSE FACTOR"
embaixo. Tudo fica dentro do circulo central (muitas redes cortam a foto em circulo).

    python Docs/Art/make_profile.py
Saida: Docs/Art/Profile/PulseFactor_Profile.png (1024), _400.png e _circle.png (previa em circulo).
"""
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FONT = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources", "Fonts", "ChakraPetch-BoldItalic.ttf")
OUT = os.path.join(ROOT, "Docs", "Art", "Profile")
S = 2048  # desenha em 2x e reduz

BG = (11, 7, 5)
CREAM = (239, 227, 200)
STRIPES = [(239, 227, 200), (242, 182, 50), (236, 111, 30), (217, 64, 43)]
ORANGE, RED = (236, 111, 30), (217, 64, 43)


def background():
    img = Image.new("RGB", (S, S), BG)
    glow = Image.new("L", (S, S), 0)
    ImageDraw.Draw(glow).ellipse((S * 0.1, S * 0.08, S * 0.9, S * 0.88), fill=90)
    glow = glow.filter(ImageFilter.GaussianBlur(S * 0.13))
    img = Image.composite(Image.new("RGB", (S, S), (78, 40, 12)), img, glow)
    d = ImageDraw.Draw(img)
    for y in range(0, S, 8):  # linhas de varredura leves (tela CRT)
        d.line([(0, y), (S, y)], fill=(14, 9, 6), width=2)
    return img


def main():
    img = background()
    d = ImageDraw.Draw(img)

    # Monograma "PF" + quatro listras inclinadas, centrados como um bloco.
    # O bloco (letras + listras) cabe em 66% da largura, para nao sair do circulo.
    size = 0.46
    while True:
        font = ImageFont.truetype(FONT, int(S * size))
        l, t, r, b = d.textbbox((0, 0), "PF", font=font)
        tw, th = r - l, b - t
        sw, sg = int(th * 0.12), int(th * 0.06)       # largura e vao das listras
        slant = int(th * 0.28)                        # inclinacao das listras (como no logo)
        block = tw + int(th * 0.1) + 4 * sw + 3 * sg + slant
        if block <= S * 0.66: break
        size -= 0.01
    x0 = (S - block) // 2 - l
    y0 = int(S * 0.42) - th // 2 - t
    sh = int(S * 0.012)
    d.text((x0 + sh, y0 + sh), "PF", font=font, fill=RED)       # sombra vermelha deslocada
    d.text((x0, y0), "PF", font=font, fill=CREAM)
    sx = x0 + l + tw + int(th * 0.1)
    top, bottom = y0 + t, y0 + t + th
    for i, c in enumerate(STRIPES):
        x = sx + i * (sw + sg)
        d.polygon([(x + slant, top), (x + slant + sw, top), (x + sw, bottom), (x, bottom)], fill=c)

    # Linha de pulso.
    ly = bottom + int(S * 0.065)
    lx0, lx1 = int(S * 0.22), int(S * 0.78)
    mid = (lx0 + lx1) // 2
    w = int(S * 0.012)
    pts = [(lx0, ly), (mid - 90, ly), (mid - 40, ly - 110), (mid + 20, ly + 70), (mid + 70, ly), (lx1, ly)]
    d.line(pts, fill=ORANGE, width=w, joint="curve")

    # "PULSE FACTOR" embaixo.
    small = ImageFont.truetype(FONT, int(S * 0.075))
    text = "PULSE FACTOR"
    l2, t2, r2, b2 = d.textbbox((0, 0), text, font=small)
    tx = (S - (r2 - l2)) // 2 - l2
    ty = ly + int(S * 0.06) - t2
    d.text((tx + 6, ty + 6), text, font=small, fill=RED)
    d.text((tx, ty), text, font=small, fill=CREAM)

    os.makedirs(OUT, exist_ok=True)
    out = img.resize((1024, 1024), Image.LANCZOS)
    out.save(os.path.join(OUT, "PulseFactor_Profile.png"), optimize=True)
    out.resize((400, 400), Image.LANCZOS).save(os.path.join(OUT, "PulseFactor_Profile_400.png"), optimize=True)
    mask = Image.new("L", (1024, 1024), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, 1023, 1023), fill=255)
    circle = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    circle.paste(out, (0, 0), mask)
    circle.save(os.path.join(OUT, "PulseFactor_Profile_circle.png"), optimize=True)
    print("ok")


if __name__ == "__main__":
    main()

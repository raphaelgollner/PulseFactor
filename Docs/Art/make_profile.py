"""Imagem de perfil (redes sociais) no estilo cassette futurism: fundo escuro quente, as quatro listras da marca
atravessando o centro e o logo por cima. Tudo importante fica dentro do circulo central (muitas redes cortam
a foto em circulo).

    python Docs/Art/make_profile.py
Saida: Docs/Art/Profile/PulseFactor_Profile.png (1024) e PulseFactor_Profile_400.png
"""
import os

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LOGO = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources", "PulseFactor_Logo_Cassette.png")
OUT = os.path.join(ROOT, "Docs", "Art", "Profile")
S = 2048  # desenha em 2x e reduz

STRIPES = [(239, 227, 200), (242, 182, 50), (236, 111, 30), (217, 64, 43)]


def main():
    img = Image.new("RGB", (S, S), (11, 7, 5))
    d = ImageDraw.Draw(img)

    # Brilho ambar suave no centro.
    glow = Image.new("L", (S, S), 0)
    ImageDraw.Draw(glow).ellipse((S * 0.12, S * 0.12, S * 0.88, S * 0.88), fill=70)
    glow = glow.filter(ImageFilter.GaussianBlur(S * 0.12))
    img = Image.composite(Image.new("RGB", (S, S), (70, 36, 12)), img, glow)
    d = ImageDraw.Draw(img)

    # Linhas de varredura leves (tela CRT).
    for y in range(0, S, 8):
        d.line([(0, y), (S, y)], fill=(16, 10, 7), width=2)

    # Listras da marca atravessando o centro.
    h, gap = int(S * 0.026), int(S * 0.016)
    total = len(STRIPES) * h + (len(STRIPES) - 1) * gap
    y0 = S // 2 + int(S * 0.06) - total // 2
    for i, c in enumerate(STRIPES):
        y = y0 + i * (h + gap)
        d.rectangle((0, y, S, y + h), fill=c)

    # Placa escura atras do logo (as listras passam por tras).
    logo = Image.open(LOGO).convert("RGBA")
    lw = int(S * 0.78)
    lh = int(logo.height * lw / logo.width)
    logo = logo.resize((lw, lh), Image.LANCZOS)
    pad = int(S * 0.035)
    lx, ly = (S - lw) // 2, S // 2 - lh // 2 - int(S * 0.02)
    d.rectangle((lx - pad, ly - pad, lx + lw + pad, ly + lh + pad), fill=(11, 7, 5), outline=(138, 84, 23), width=4)
    img.paste(logo, (lx, ly), logo)

    os.makedirs(OUT, exist_ok=True)
    out = img.resize((1024, 1024), Image.LANCZOS)
    out.save(os.path.join(OUT, "PulseFactor_Profile.png"), optimize=True)
    out.resize((400, 400), Image.LANCZOS).save(os.path.join(OUT, "PulseFactor_Profile_400.png"), optimize=True)
    # Previa em circulo (como as redes mostram).
    mask = Image.new("L", (1024, 1024), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, 1023, 1023), fill=255)
    circle = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    circle.paste(out, (0, 0), mask)
    circle.save(os.path.join(OUT, "PulseFactor_Profile_circle.png"), optimize=True)
    print("ok")


if __name__ == "__main__":
    main()

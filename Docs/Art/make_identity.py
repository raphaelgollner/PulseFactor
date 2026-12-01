"""Identidade visual cassette futurism do PulseFactor.

Gera:
  Assets/_Project/UI/Resources/PulseFactor_Logo_Cassette.png   logo do jogo (fundo transparente)
  Assets/_Project/UI/Resources/Corps/corp_<id>.png              logo colorido da corporacao (com aberracao cromatica)
  Assets/_Project/UI/Resources/Corps/corp_<id>_mono.png         logo branco (o jogo tinge com o fosforo)
  Docs/Art/Logos/corp_<id>.svg                                  vetorial, para uso fora do jogo

    python Docs/Art/make_identity.py
"""
import math
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RES = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources")
FONTS = os.path.join(RES, "Fonts")
SVG_OUT = os.path.join(ROOT, "Docs", "Art", "Logos")

CREAM, YELLOW, ORANGE, RED = (239, 227, 200), (242, 182, 50), (236, 111, 30), (217, 64, 43)
AB_RED, AB_BLUE = (217, 64, 43), (90, 170, 255)


# ---------- logos das corporacoes (espaco 100 x 100, mesmo desenho do mockup aprovado) ----------

def quad(p0, p1, p2, n=24):
    return [((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0],
             (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]) for t in (i / n for i in range(n + 1))]


def ellipse_pts(cx, cy, rx, ry, rot_deg, n=96):
    r = math.radians(rot_deg)
    pts = []
    for i in range(n + 1):
        a = 2 * math.pi * i / n
        x, y = rx * math.cos(a), ry * math.sin(a)
        pts.append((cx + x * math.cos(r) - y * math.sin(r), cy + x * math.sin(r) + y * math.cos(r)))
    return pts


def circle_pts(cx, cy, r, n=128):
    return ellipse_pts(cx, cy, r, r, 0, n)


def star_pts(cx, cy, ro, ri, n=5):
    pts = []
    for i in range(n * 2):
        r = ro if i % 2 == 0 else ri
        a = -math.pi / 2 + i * math.pi / n
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


# Cada desenho: lista de (tipo, pontos, largura/alfa). "line" = traco; "fill" = preenchido; "cut" = recorte.
def shapes(corp):
    s = []
    if corp == "nova":
        s.append(("line", circle_pts(50, 50, 44), 5))
        s.append(("line", ellipse_pts(50, 44, 30, 11, -28), 3.5))
        s.append(("line", ellipse_pts(50, 44, 30, 11, 28), 3.5))
        s.append(("fill", circle_pts(50, 44, 7, 32), 1.0))
        s.append(("fill", [(16, 66), (84, 66), (84, 70), (16, 70)], 0.95))
        s.append(("fill", [(20, 73), (80, 73), (80, 77), (20, 77)], 0.75))
        s.append(("fill", [(26, 80), (74, 80), (74, 84), (26, 84)], 0.55))
    elif corp == "magna":
        s.append(("line", [(50, 6), (88, 28), (88, 72), (50, 94), (12, 72), (12, 28), (50, 6)], 5))
        s.append(("fill", [(28, 30), (72, 30), (72, 44), (28, 44)], 1.0))
        s.append(("fill", [(28, 48), (48, 48), (48, 62), (28, 62)], 1.0))
        s.append(("fill", [(52, 48), (72, 48), (72, 62), (52, 62)], 1.0))
        s.append(("fill", [(30, 70), (40, 70), (46, 78), (40, 86), (30, 86), (36, 78)], 1.0))
        s.append(("fill", [(48, 70), (58, 70), (64, 78), (58, 86), (48, 86), (54, 78)], 1.0))
    elif corp == "federation":
        shield = [(50, 5), (88, 18), (84, 60)] + quad((84, 60), (78, 82), (50, 95))[1:] + quad((50, 95), (22, 82), (16, 60))[1:] + [(12, 18), (50, 5)]
        s.append(("line", shield, 5))
        s.append(("fill", [(26, 46), (50, 62), (74, 46), (74, 56), (50, 72), (26, 56)], 1.0))
        s.append(("fill", star_pts(50, 34, 16, 7), 1.0))
    elif corp == "atlas":
        s.append(("line", circle_pts(50, 50, 42), 5))
        for y in (30, 50, 70):
            x = 36 if y == 50 else 28
            s.append(("line", [(50 - x, y), (50 + x, y)], 3))
        s.append(("line", quad((50, 8), (30, 50), (50, 92)), 3))
        s.append(("line", quad((50, 8), (70, 50), (50, 92)), 3))
        s.append(("fill", [(50, 34), (66, 50), (50, 92), (34, 50)], 1.0))
        for y, half in ((50, 6), (60, 4), (70, 2)):
            s.append(("cut", [(50 - half, y), (50 + half, y)], 3))
    return s


CORPS = {
    "nova": ((127, 224, 240), "NOVA BIOTECHNOLOGY"),
    "magna": ((242, 182, 50), "MAGNA HAULING CO."),
    "federation": ((239, 227, 200), "FEDERACAO"),
    "atlas": ((226, 96, 58), "ATLAS UNIVERSAL"),
}


def render_symbol(corp, size, color, offset=(0, 0)):
    """Desenha em 4x e reduz (bordas suaves)."""
    ss = 4
    w = size * ss
    k = w / 100.0
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for kind, pts, val in shapes(corp):
        p = [((x + offset[0]) * k, (y + offset[1]) * k) for x, y in pts]
        if kind == "line":
            d.line(p, fill=color + (255,), width=int(val * k), joint="curve")
            r = val * k / 2
            for x, y in (p[0], p[-1]):
                d.ellipse([x - r, y - r, x + r, y + r], fill=color + (255,))
        elif kind == "fill":
            d.polygon(p, fill=color + (int(255 * val),))
        elif kind == "cut":
            cut = Image.new("L", img.size, 0)
            ImageDraw.Draw(cut).line(p, fill=255, width=int(val * k))
            img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), cut))
            d = ImageDraw.Draw(img)
    return img.resize((size, size), Image.LANCZOS)


def corp_logos():
    out = os.path.join(RES, "Corps")
    os.makedirs(out, exist_ok=True)
    os.makedirs(SVG_OUT, exist_ok=True)
    for corp, (color, _) in CORPS.items():
        size = 512
        base = render_symbol(corp, size, color)
        red = render_symbol(corp, size, AB_RED, (-1.6, 0))
        blue = render_symbol(corp, size, AB_BLUE, (1.6, 0))
        canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
        for layer, alpha in ((red, 0.55), (blue, 0.45)):
            a = layer.getchannel("A").point(lambda v, f=alpha: int(v * f))
            layer.putalpha(a)
            canvas = Image.alpha_composite(canvas, layer)
        glow = base.filter(ImageFilter.GaussianBlur(10))
        glow.putalpha(glow.getchannel("A").point(lambda v: int(v * 0.45)))
        canvas = Image.alpha_composite(glow, canvas)
        canvas = Image.alpha_composite(canvas, base)
        canvas.save(os.path.join(out, f"corp_{corp}.png"), optimize=True)
        render_symbol(corp, 256, (255, 255, 255)).save(os.path.join(out, f"corp_{corp}_mono.png"), optimize=True)
        write_svg(corp, color)
        print("ok", corp)


def write_svg(corp, color):
    hexc = "#%02x%02x%02x" % color
    parts = []
    for kind, pts, val in shapes(corp):
        d = " ".join(f"{x:.2f},{y:.2f}" for x, y in pts)
        if kind == "line":
            parts.append(f'<polyline points="{d}" fill="none" stroke="{hexc}" stroke-width="{val}" stroke-linecap="round" stroke-linejoin="round"/>')
        elif kind == "fill":
            parts.append(f'<polygon points="{d}" fill="{hexc}" fill-opacity="{val}"/>')
        elif kind == "cut":
            parts.append(f'<polyline points="{d}" fill="none" stroke="#0a0806" stroke-width="{val}"/>')
    svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">' + "".join(parts) + "</svg>\n"
    open(os.path.join(SVG_OUT, f"corp_{corp}.svg"), "w", encoding="utf-8").write(svg)


# ---------- logo do jogo ----------

def game_logo():
    W, H = 2000, 560
    title_font = ImageFont.truetype(os.path.join(FONTS, "ChakraPetch-BoldItalic.ttf"), 210)
    sub_font = ImageFont.truetype(os.path.join(FONTS, "ChakraPetch-Medium.ttf"), 44)
    text = "PULSE FACTOR"

    def text_layer(color, dx):
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(layer).text((70 + dx, 120), text, font=title_font, fill=color + (255,))
        return layer

    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    main = text_layer(CREAM, 0)
    glow = main.filter(ImageFilter.GaussianBlur(18))
    glow.putalpha(glow.getchannel("A").point(lambda v: int(v * 0.55)))
    canvas = Image.alpha_composite(canvas, glow)
    for color, dx, alpha in ((AB_RED, -7, 0.75), (AB_BLUE, 7, 0.6)):
        layer = text_layer(color, dx)
        layer.putalpha(layer.getchannel("A").point(lambda v, f=alpha: int(v * f)))
        canvas = Image.alpha_composite(canvas, layer)
    canvas = Image.alpha_composite(canvas, main)

    d = ImageDraw.Draw(canvas)
    # Subtitulo espacado.
    sub = "  ".join("TAU CETI  ·  FRONTEIRA")
    d.text((80, 50), sub, font=sub_font, fill=CREAM + (230,))
    # Linha de pulso + faixas.
    y = 430
    pts = [(70, y), (820, y), (860, y - 46), (905, y + 52), (950, y - 30), (980, y), (1700, y)]
    d.line(pts, fill=ORANGE + (255,), width=12, joint="curve")
    for i, col in enumerate((CREAM, YELLOW, ORANGE, RED)):
        yy = 470 + i * 18
        d.polygon([(70, yy), (1700 - i * 120, yy), (1690 - i * 120, yy + 10), (60, yy + 10)], fill=col + (255,))
    # Faixas inclinadas a direita do titulo (depois da ultima letra).
    right = ImageDraw.Draw(Image.new("RGBA", (1, 1))).textbbox((70, 120), text, font=title_font)[2]
    for i, col in enumerate((CREAM, YELLOW, ORANGE, RED)):
        x = right + 30 + i * 52
        d.polygon([(x + 70, 120), (x + 110, 120), (x + 40, 380), (x, 380)], fill=col + (255,))
    # Linhas de varredura (a cada 4 px tira um pouco de alfa).
    a = canvas.getchannel("A")
    px = a.load()
    for yy in range(0, H, 4):
        for xx in range(W):
            if px[xx, yy]:
                px[xx, yy] = int(px[xx, yy] * 0.45)
    canvas.putalpha(a)
    canvas.save(os.path.join(RES, "PulseFactor_Logo_Cassette.png"), optimize=True)
    print("ok logo")


if __name__ == "__main__":
    corp_logos()
    game_logo()

"""Logos das faccoes piratas de Tau Ceti (lore do autor, 2026-11-28), no mesmo estilo dos logos das corporacoes
(make_identity.py: tracos grossos, aberracao cromatica e brilho; versao mono branca que o jogo tinge).

  Rogue$       : lucro e roubo de carga  -> caixa de carga em losango com um cifrao cortando, verde-dinheiro.
  Marauders    : mercenarios sanguinarios -> cabeca de lobo geometrica com tres marcas de garra, vermelho-sangue.
  TechnoKrak3n : hackers ativistas        -> kraken com tentaculos de circuito impresso, magenta.

Gera Assets/_Project/UI/Resources/Corps/corp_<id>.png e corp_<id>_mono.png (o terminal e a tela de boas-vindas
mostram o logo pelo id da faccao) e Docs/Art/Logos/corp_<id>.svg.
    python Docs/Art/make_faction_logos.py
"""
import math
import os

from PIL import Image, ImageFilter

import make_identity as I
from make_identity import quad, circle_pts, ellipse_pts


def arc_pts(cx, cy, r, a0, a1, n=48):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def faction_shapes(fid):
    s = []
    if fid == "rogues":
        # Caixa de carga em losango (aberta embaixo, "arrombada") e o cifrao por cima.
        s.append(("line", [(50, 6), (92, 50), (66, 76)], 5))
        s.append(("line", [(34, 76), (8, 50), (50, 6)], 5))
        s.append(("line", [(26, 50), (50, 26), (74, 50)], 3))           # tampa da caixa
        S = quad((66, 34), (50, 22), (36, 36)) + quad((36, 36), (30, 48), (50, 52))[1:] + \
            quad((50, 52), (70, 56), (64, 70))[1:] + quad((64, 70), (50, 82), (34, 70))[1:]
        s.append(("line", S, 6))
        s.append(("line", [(50, 14), (50, 94)], 5))                    # traco do cifrao atravessando a caixa
    elif fid == "marauders":
        # Circulo quebrado, cabeca de lobo (orelhas, testa, focinho) e tres garras na diagonal.
        s.append(("line", arc_pts(50, 50, 44, -60, 200), 5))
        head = [(26, 30), (34, 12), (42, 28), (58, 28), (66, 12), (74, 30), (72, 52), (58, 66), (50, 80), (42, 66), (28, 52), (26, 30)]
        s.append(("fill", head, 1.0))
        s.append(("cut", [(36, 42), (45, 47)], 4))                     # olhos em fenda
        s.append(("cut", [(64, 42), (55, 47)], 4))
        s.append(("cut", [(50, 58), (50, 70)], 3))                     # focinho
        for k in range(3):                                             # garras
            x = 62 + k * 9
            s.append(("line", [(x, 70), (x + 12, 92 - k * 4)], 3.5))
    elif fid == "technokraken":
        # Cabeca do kraken (cupula com olho de "pixel") e tentaculos virando trilhas de circuito com terminais.
        dome = arc_pts(50, 40, 26, 180, 360) + [(76, 40), (70, 54), (30, 54), (24, 40)]
        s.append(("fill", dome, 1.0))
        s.append(("cut", [(40, 38), (46, 38)], 6))                     # olhos
        s.append(("cut", [(54, 38), (60, 38)], 6))
        trails = [
            [(32, 54), (24, 66), (12, 66)],
            [(40, 54), (36, 74), (22, 86)],
            [(50, 54), (50, 92)],
            [(60, 54), (64, 74), (78, 86)],
            [(68, 54), (76, 66), (88, 66)],
        ]
        for t in trails:
            s.append(("line", t, 4))
            x, y = t[-1]
            s.append(("fill", circle_pts(x, y, 4.5, 24), 1.0))
        s.append(("line", arc_pts(50, 40, 34, 200, 340), 2.5))         # "onda" de sinal sobre a cabeca
    return s


FACTIONS = {
    "rogues": ((120, 214, 110), "ROGUE$"),
    "marauders": ((206, 38, 36), "MARAUDERS"),
    "technokraken": ((226, 80, 210), "TECHNOKRAK3N"),
}


def main():
    I.shapes = faction_shapes            # o renderizador do make_identity desenha a partir de shapes()
    out = os.path.join(I.RES, "Corps")
    os.makedirs(I.SVG_OUT, exist_ok=True)
    for fid, (color, _) in FACTIONS.items():
        size = 512
        base = I.render_symbol(fid, size, color)
        red = I.render_symbol(fid, size, I.AB_RED, (-1.6, 0))
        blue = I.render_symbol(fid, size, I.AB_BLUE, (1.6, 0))
        canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
        for layer, alpha in ((red, 0.55), (blue, 0.45)):
            layer.putalpha(layer.getchannel("A").point(lambda v, f=alpha: int(v * f)))
            canvas = Image.alpha_composite(canvas, layer)
        glow = base.filter(ImageFilter.GaussianBlur(10))
        glow.putalpha(glow.getchannel("A").point(lambda v: int(v * 0.45)))
        canvas = Image.alpha_composite(glow, canvas)
        canvas = Image.alpha_composite(canvas, base)
        canvas.save(os.path.join(out, f"corp_{fid}.png"), optimize=True)
        I.render_symbol(fid, 256, (255, 255, 255)).save(os.path.join(out, f"corp_{fid}_mono.png"), optimize=True)
        try:
            I.write_svg(fid, color)
        except Exception as e:  # o svg e so referencia
            print("svg", fid, e)
        print("ok", fid)
    # Folha para conferir.
    sheet = Image.new("RGBA", (3 * 340, 360), (18, 14, 12, 255))
    for i, fid in enumerate(FACTIONS):
        im = Image.open(os.path.join(out, f"corp_{fid}.png")).resize((300, 300), Image.LANCZOS)
        sheet.alpha_composite(im, (20 + i * 340, 30))
    sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "Ads", "faction_logos.png"))


if __name__ == "__main__":
    main()

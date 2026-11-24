"""Icones das funcoes da interface (estilo cassette futurism: traco grosso, cantos retos).

Saida: Assets/_Project/UI/Resources/Icons/<nome>.png (brancos, 128 px; o jogo tinge com as cores da marca).
    python Docs/Art/make_icons.py
"""
import math
import os

from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources", "Icons")
SIZE, SS = 128, 4


def circle(cx, cy, r, n=64, a0=0, a1=360):
    return [(cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a))) for a in [a0 + (a1 - a0) * i / n for i in range(n + 1)]]


# Cada icone: lista de ("l", pontos, largura) traco | ("f", pontos) preenchido. Espaco 100 x 100.
ICONS = {
    # Terminal da estacao
    "market": [("l", [(14, 84), (86, 84)], 6), ("f", [(20, 80), (32, 80), (32, 56), (20, 56)]), ("f", [(40, 80), (52, 80), (52, 40), (40, 40)]),
               ("f", [(60, 80), (72, 80), (72, 26), (60, 26)]), ("l", [(18, 46), (44, 26), (58, 34), (84, 12)], 6), ("f", [(84, 12), (70, 12), (84, 26)])],
    "contracts": [("l", [(24, 10), (66, 10), (80, 24), (80, 90), (24, 90), (24, 10)], 6), ("l", [(34, 34), (66, 34)], 5), ("l", [(34, 48), (66, 48)], 5),
                  ("l", [(36, 70), (46, 80), (66, 60)], 7)],
    "services": [("l", [(30, 72), (70, 32)], 10), ("l", circle(76, 26, 14, 24, 150, 420), 7), ("l", circle(24, 76, 14, 24, -30, 240), 7)],
    "shipyard": [("l", [(50, 8), (72, 56), (92, 70), (62, 74), (50, 92), (38, 74), (8, 70), (28, 56), (50, 8)], 6), ("l", [(50, 26), (50, 70)], 5)],
    "storage": [("l", [(10, 52), (46, 52), (46, 88), (10, 88), (10, 52)], 6), ("l", [(54, 52), (90, 52), (90, 88), (54, 88), (54, 52)], 6),
                ("l", [(32, 14), (68, 14), (68, 46), (32, 46), (32, 14)], 6)],
    "launch": [("l", [(50, 10), (50, 70)], 8), ("l", [(28, 32), (50, 10), (72, 32)], 8), ("l", [(16, 88), (84, 88)], 6)],
    # Menus
    "resume": [("f", [(28, 14), (82, 50), (28, 86)])],
    "newgame": [("l", [(50, 16), (50, 84)], 9), ("l", [(16, 50), (84, 50)], 9)],
    "settings": [("l", circle(50, 50, 18), 8)] + [("l", [(50 + 30 * math.cos(math.radians(a)), 50 + 30 * math.sin(math.radians(a))),
                                                           (50 + 42 * math.cos(math.radians(a)), 50 + 42 * math.sin(math.radians(a)))], 10) for a in range(0, 360, 45)],
    "manual": [("l", [(50, 22), (50, 86)], 5), ("l", [(50, 22), (14, 14), (14, 78), (50, 86), (86, 78), (86, 14), (50, 22)], 6),
               ("l", [(24, 34), (40, 37)], 4), ("l", [(24, 48), (40, 51)], 4), ("l", [(60, 37), (76, 34)], 4), ("l", [(60, 51), (76, 48)], 4)],
    "controls": [("l", [(8, 30), (92, 30), (92, 76), (8, 76), (8, 30)], 6)] + [("f", [(x, y), (x + 10, y), (x + 10, y + 9), (x, y + 9)]) for x in (18, 34, 50, 66) for y in (40,)]
                + [("f", [(26, 58), (74, 58), (74, 66), (26, 66)])],
    "map": [("l", [(10, 22), (36, 12), (64, 24), (90, 14), (90, 78), (64, 88), (36, 76), (10, 86), (10, 22)], 6), ("l", [(36, 12), (36, 76)], 5), ("l", [(64, 24), (64, 88)], 5)],
    "menu": [("l", [(14, 50), (50, 16), (86, 50)], 8), ("l", [(24, 42), (24, 86), (76, 86), (76, 42)], 7), ("f", [(42, 86), (58, 86), (58, 62), (42, 62)])],
    "quit": [("l", circle(50, 54, 32, 48, -60, 240), 8), ("l", [(50, 8), (50, 48)], 9)],
    "language": [("l", circle(50, 50, 38), 6), ("l", [(12, 50), (88, 50)], 5), ("l", circle(50, 50, 16, 48, -90, 270), 5)],
    "back": [("l", [(40, 22), (12, 50), (40, 78)], 9), ("l", [(14, 50), (86, 50)], 9)],
    # Paineis da nave
    "feed": [("l", circle(30, 70, 10, 24, -90, 0), 7), ("l", circle(30, 70, 32, 32, -90, 0), 7), ("l", circle(30, 70, 54, 40, -90, 0), 7), ("f", circle(30, 70, 7))],
    "contacts": [("l", circle(50, 50, 40), 5), ("l", circle(50, 50, 22), 4), ("l", [(50, 50), (82, 26)], 6), ("f", circle(70, 64, 7)), ("f", circle(34, 36, 6))],
    "reputation": [("f", [(50, 8), (61, 37), (92, 38), (68, 57), (77, 88), (50, 70), (23, 88), (32, 57), (8, 38), (39, 37)])],
    "status": [("l", [(6, 54), (30, 54), (40, 30), (56, 78), (66, 54), (94, 54)], 8)],
    "weapons": [("l", circle(50, 50, 30), 6), ("l", [(50, 6), (50, 32)], 6), ("l", [(50, 68), (50, 94)], 6), ("l", [(6, 50), (32, 50)], 6), ("l", [(68, 50), (94, 50)], 6),
                ("f", circle(50, 50, 6))],
    "inventory": [("l", [(14, 30), (50, 12), (86, 30), (86, 72), (50, 90), (14, 72), (14, 30)], 6), ("l", [(14, 30), (50, 48), (86, 30)], 5), ("l", [(50, 48), (50, 90)], 5)],
    "systems": [("l", [(24, 24), (76, 24), (76, 76), (24, 76), (24, 24)], 6), ("f", [(38, 38), (62, 38), (62, 62), (38, 62)])]
               + [("l", [(x, 8), (x, 24)], 5) for x in (38, 50, 62)] + [("l", [(x, 76), (x, 92)], 5) for x in (38, 50, 62)]
               + [("l", [(8, y), (24, y)], 5) for y in (38, 50, 62)] + [("l", [(76, y), (92, y)], 5) for y in (38, 50, 62)],
}


def draw(shapes):
    w = SIZE * SS
    k = w / 100.0
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for s in shapes:
        pts = [(x * k, y * k) for x, y in s[1]]
        if s[0] == "l":
            d.line(pts, fill=(255, 255, 255, 255), width=int(s[2] * k), joint="curve")
            r = s[2] * k / 2
            for x, y in (pts[0], pts[-1]):
                d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, 255))
        else:
            d.polygon(pts, fill=(255, 255, 255, 255))
    return img.resize((SIZE, SIZE), Image.LANCZOS)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, shapes in ICONS.items():
        draw(shapes).save(os.path.join(OUT, name + ".png"), optimize=True)
    print(len(ICONS), "icones")

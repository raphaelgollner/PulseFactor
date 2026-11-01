from PIL import Image, ImageDraw, ImageFilter, ImageChops

# Letras angulares no mesmo estilo do icone "PF": caixa 100 x 140, traco 28, chanfros de 18.
GLYPHS = {
    "P": ([(0, 0), (82, 0), (100, 18), (100, 62), (82, 80), (28, 80), (28, 140), (0, 140)],
          [[(28, 26), (72, 26), (72, 54), (28, 54)]]),
    "U": ([(0, 0), (28, 0), (28, 112), (72, 112), (72, 0), (100, 0), (100, 122), (82, 140), (18, 140), (0, 122)], []),
    "L": ([(0, 0), (28, 0), (28, 112), (100, 112), (100, 140), (0, 140)], []),
    "S": ([(18, 0), (100, 0), (100, 26), (28, 26), (28, 56), (82, 56), (100, 74), (100, 122), (82, 140), (0, 140),
           (0, 114), (72, 114), (72, 84), (18, 84), (0, 66), (0, 18)], []),
    "E": ([(0, 0), (100, 0), (100, 26), (28, 26), (28, 56), (80, 56), (80, 84), (28, 84), (28, 114), (100, 114), (100, 140), (0, 140)], []),
    "F": ([(0, 0), (100, 0), (90, 26), (28, 26), (28, 56), (78, 56), (68, 84), (28, 84), (28, 140), (0, 140)], []),
    "A": ([(18, 0), (82, 0), (100, 18), (100, 140), (72, 140), (72, 84), (28, 84), (28, 140), (0, 140), (0, 18)],
          [[(28, 26), (72, 26), (72, 58), (28, 58)]]),
    "C": ([(18, 0), (100, 0), (100, 26), (28, 26), (28, 114), (100, 114), (100, 140), (18, 140), (0, 122), (0, 18)], []),
    "T": ([(0, 0), (100, 0), (100, 26), (64, 26), (64, 140), (36, 140), (36, 26), (0, 26)], []),
    "O": ([(18, 0), (82, 0), (100, 18), (100, 122), (82, 140), (18, 140), (0, 122), (0, 18)],
          [[(28, 26), (72, 26), (72, 114), (28, 114)]]),
    "R": ([(0, 0), (82, 0), (100, 18), (100, 62), (86, 76), (100, 90), (100, 140), (72, 140), (72, 96), (60, 84), (28, 84), (28, 140), (0, 140)],
          [[(28, 26), (72, 26), (72, 58), (28, 58)]]),
}

TEXT = "PULSE FACTOR"
ADV, GAP, SPACE = 100, 24, 100
W, H = 2048, 512
SS = 4

text_w = sum(ADV for c in TEXT if c != " ") + GAP * (len(TEXT) - 1 - TEXT.count(" ")) + SPACE * TEXT.count(" ")
scale = (W * 0.9) / text_w
x0 = (W - text_w * scale) / 2
y0 = 90

S = SS
letters = Image.new("L", (W * S, H * S), 0)
ld = ImageDraw.Draw(letters)
x = x0
for ch in TEXT:
    if ch == " ":
        x += (SPACE - GAP) * scale
        continue
    outer, holes = GLYPHS[ch]
    tr = lambda pts: [((x + px * scale) * S, (y0 + py * scale) * S) for px, py in pts]
    ld.polygon(tr(outer), fill=255)
    for h in holes:
        ld.polygon(tr(h), fill=0)
    x += (ADV + GAP) * scale

base = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
cyan = (95, 225, 255)
glow = Image.new("RGBA", base.size, cyan + (0,))
glow.putalpha(letters.filter(ImageFilter.GaussianBlur(14 * S)).point(lambda v: int(v * 0.8)))
base = Image.alpha_composite(base, glow)
face = Image.new("RGBA", base.size, cyan + (0,))
face.putalpha(letters)
base = Image.alpha_composite(base, face)
# brilho claro no topo das letras
shade = Image.new("L", base.size, 0)
sd = ImageDraw.Draw(shade)
top, bottom = y0 * S, (y0 + 140 * scale) * S
for yy in range(int(top), int(bottom), 4):
    t = (yy - top) / (bottom - top)
    sd.rectangle((0, yy, base.size[0], yy + 4), fill=int(max(0, 1 - t * 1.6) * 150))
white = Image.new("RGBA", base.size, (240, 253, 255, 0))
white.putalpha(ImageChops.multiply(letters, shade))
base = Image.alpha_composite(base, white)

# linha de pulso laranja embaixo do nome
ly = (y0 + 140 * scale + 70)
cxm = W / 2
pulse = [(x0, ly), (cxm - 120, ly), (cxm - 80, ly - 45), (cxm - 35, ly + 50), (cxm + 15, ly - 70), (cxm + 55, ly), (W - x0, ly)]
pl = Image.new("L", base.size, 0)
ImageDraw.Draw(pl).line([(px * S, py * S) for px, py in pulse], fill=255, width=int(9 * S), joint="curve")
orange = (255, 150, 45)
pg = Image.new("RGBA", base.size, orange + (0,))
pg.putalpha(pl.filter(ImageFilter.GaussianBlur(8 * S)))
base = Image.alpha_composite(base, pg)
po = Image.new("RGBA", base.size, orange + (0,))
po.putalpha(pl)
base = Image.alpha_composite(base, po)

out = base.resize((W, H), Image.LANCZOS)
out.save(r"E:\UNITY_PROJECTS\PulseFactor\Assets\_Project\UI\Resources\PulseFactor_Logo.png")
prev = Image.new("RGBA", (W, H), (4, 10, 18, 255))
prev = Image.alpha_composite(prev, out).resize((1024, 256), Image.LANCZOS)
prev.save(r"C:\Users\rapha\AppData\Local\Temp\claude\E--UNITY-PROJECTS-PulseFactor\7e837625-1c1a-434d-88b1-1ab9f5dbe5cd\scratchpad\logo_preview.png")
print("ok", round(scale, 2))

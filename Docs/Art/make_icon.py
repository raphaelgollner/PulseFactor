import os
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S = 4096          # supersampling (saida 1024)
OUT = 1024
k = S / 1024.0

def P(pts, dx=0, dy=0):
    return [((x + dx) * k, (y + dy) * k) for x, y in pts]

# ---------- Fundo: quadrado arredondado azul escuro com gradiente radial ----------
bg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
grad = Image.new("RGBA", (S, S))
cx, cy = S * 0.5, S * 0.42
gd = ImageDraw.Draw(grad)
steps = 200
for i in range(steps, 0, -1):
    t = i / steps
    r = int(S * 0.85 * t)
    c0, c1 = (14, 48, 70), (3, 10, 18)
    col = tuple(int(c0[j] * (1 - t) + c1[j] * t) for j in range(3)) + (255,)
    gd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=col)
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle((40 * k, 40 * k, 984 * k, 984 * k), radius=190 * k, fill=255)
bg.paste(grad, (0, 0), mask)
d = ImageDraw.Draw(bg)
d.rounded_rectangle((70 * k, 70 * k, 954 * k, 954 * k), radius=165 * k, outline=(60, 170, 210, 160), width=int(10 * k))

# ---------- Letras "PF" angulares (desenho proprio, sem fonte) ----------
dx = -23
letters = Image.new("L", (S, S), 0)
ld = ImageDraw.Draw(letters)
# P: haste + barriga com cantos chanfrados, furo retangular
ld.polygon(P([(210, 250), (480, 250), (545, 315), (545, 470), (480, 535), (305, 535), (305, 735), (210, 735)], dx), fill=255)
ld.polygon(P([(305, 342), (452, 342), (452, 443), (305, 443)], dx), fill=0)
# F: haste, barra de cima longa com ponta em diagonal, barra do meio menor
ld.polygon(P([(600, 250), (870, 250), (835, 345), (695, 345), (695, 445), (805, 445), (770, 538), (695, 538), (695, 735), (600, 735)], dx), fill=255)
# Cortes de "velocidade" nas hastes (finos, diagonais)
ld.polygon(P([(210, 655), (305, 622), (305, 640), (210, 673)], dx), fill=0)
ld.polygon(P([(600, 655), (695, 622), (695, 640), (600, 673)], dx), fill=0)

cyan = (95, 225, 255)
glow = letters.filter(ImageFilter.GaussianBlur(28 * k))
glow_layer = Image.new("RGBA", (S, S), cyan + (0,))
glow_layer.putalpha(glow.point(lambda v: int(v * 0.85)))
bg = Image.alpha_composite(bg, glow_layer)

face = Image.new("RGBA", (S, S), cyan + (0,))
face.putalpha(letters)
# leve gradiente vertical nas letras (mais claro em cima)
shade = Image.new("L", (S, S), 0)
sd = ImageDraw.Draw(shade)
for y in range(0, S, 8):
    t = y / S
    sd.rectangle((0, y, S, y + 8), fill=int(255 - 70 * t))
white = Image.new("RGBA", (S, S), (235, 252, 255, 0))
white.putalpha(ImageChops.multiply(letters, shade.point(lambda v: max(0, v - 160) * 2)))
bg = Image.alpha_composite(bg, face)
bg = Image.alpha_composite(bg, white)

# ---------- Linha de pulso laranja embaixo ----------
pulse = [(150, 850), (420, 850), (460, 800), (500, 905), (545, 770), (585, 850), (874, 850)]
pl = Image.new("L", (S, S), 0)
ImageDraw.Draw(pl).line(P(pulse), fill=255, width=int(16 * k), joint="curve")
orange = (255, 150, 45)
pg = Image.new("RGBA", (S, S), orange + (0,))
pg.putalpha(pl.filter(ImageFilter.GaussianBlur(14 * k)))
bg = Image.alpha_composite(bg, pg)
po = Image.new("RGBA", (S, S), orange + (0,))
po.putalpha(pl)
bg = Image.alpha_composite(bg, po)

# recorta pelo quadrado arredondado
alpha = ImageChops.multiply(bg.getchannel("A"), mask)
bg.putalpha(alpha)

out = bg.resize((OUT, OUT), Image.LANCZOS)
dst = r"E:\UNITY_PROJECTS\PulseFactor\Assets\_Project\Art\Icon"
os.makedirs(dst, exist_ok=True)
out.save(os.path.join(dst, "PulseFactor_Icon.png"))
out.resize((256, 256), Image.LANCZOS).save(r"C:\Users\rapha\AppData\Local\Temp\claude\E--UNITY-PROJECTS-PulseFactor\7e837625-1c1a-434d-88b1-1ab9f5dbe5cd\scratchpad\icon_preview.png")
print("ok")

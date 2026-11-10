# Fundo da pagina do itch.io (1920x1080): mesmas cores da capa e do banner, bem escuro para nao brigar
# com a coluna de texto, e sem emenda nas bordas (pode repetir na vertical em paginas longas).
import os
import random
from PIL import Image, ImageDraw, ImageFilter

W, H = 1920, 1080
OUT = r"E:\UNITY_PROJECTS\PulseFactor\Docs\Itch"
rng = random.Random(23)
BASE = (3, 8, 15)


def wrapped(x, y, r):
    # Copias do desenho nos 8 vizinhos: o que sai por uma borda entra pela oposta.
    for dx in (-W, 0, W):
        for dy in (-H, 0, H):
            yield x + dx, y + dy, r


# Nebulosa: azul petroleo do banner e um toque de roxo; desfocada em 3x3 para nao criar emenda.
big = Image.new("RGB", (W * 3, H * 3), BASE)
d = ImageDraw.Draw(big)
for _ in range(26):
    x, y = rng.uniform(0, W), rng.uniform(0, H)
    r = rng.uniform(0.1, 0.26) * W
    c = rng.choice([(10, 42, 68), (7, 32, 54), (9, 36, 60), (32, 20, 44)])
    for cx, cy, cr in wrapped(x, y, r):
        d.ellipse((cx + W - cr, cy + H - cr, cx + W + cr, cy + H + cr), fill=c)
big = big.filter(ImageFilter.GaussianBlur(W * 0.07))
nebula = big.crop((W, H, W * 2, H * 2))
img = Image.blend(Image.new("RGB", (W, H), BASE), nebula, 0.8)

# Estrelas pequenas e discretas; umas poucas maiores com brilho.
d = ImageDraw.Draw(img)
for _ in range(2600):
    x, y = rng.randrange(W), rng.randrange(H)
    v = int(rng.uniform(50, 190))
    tint = rng.choice([(v, v, v), (int(v * 0.8), int(v * 0.9), v), (v, int(v * 0.9), int(v * 0.75))])
    d.point((x, y), fill=tint)

glow = Image.new("RGB", (W, H), (0, 0, 0))
gd = ImageDraw.Draw(glow)
for _ in range(70):
    x, y = rng.randrange(W), rng.randrange(H)
    c = rng.choice([(150, 215, 255), (225, 240, 255), (255, 205, 150)])
    for cx, cy, r in wrapped(x, y, 1.3):
        gd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=c)
halo = glow.filter(ImageFilter.GaussianBlur(3))
px, gx, hx = img.load(), glow.load(), halo.load()
for y in range(H):
    for x in range(W):
        if hx[x, y] != (0, 0, 0) or gx[x, y] != (0, 0, 0):
            px[x, y] = tuple(min(255, px[x, y][i] + hx[x, y][i] * 2 + gx[x, y][i]) for i in range(3))

os.makedirs(OUT, exist_ok=True)
img.save(os.path.join(OUT, "fundo_1920x1080.jpg"), quality=92, subsampling=0)

# Conferencia da emenda: a imagem repetida 2x2, reduzida.
check = Image.new("RGB", (W * 2, H * 2))
for ox in (0, W):
    for oy in (0, H):
        check.paste(img, (ox, oy))
check.resize((1280, 720), Image.LANCZOS).save(
    r"C:\Users\rapha\AppData\Local\Temp\claude\E--UNITY-PROJECTS-PulseFactor\7e837625-1c1a-434d-88b1-1ab9f5dbe5cd\scratchpad\fundo_check.png")
print("ok", os.path.getsize(os.path.join(OUT, "fundo_1920x1080.jpg")) // 1024, "KB")

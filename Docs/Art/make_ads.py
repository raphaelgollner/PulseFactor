# Mockups de anuncios para as telas e placas das estacoes (pedido do autor, 2026-11-27).
# Estetica Cassette Futurism do jogo: listras creme/amarelo/laranja/vermelho, grade, papel envelhecido, fontes
# Chakra Petch e Share Tech Mono. Renders das naves/estacoes/portal: Docs/Art/Ads/renders (AdRenders.cs).
# Saida: Docs/Art/Ads/*.png e Docs/Art/Ads/ads_sheet.png (todos juntos).
#   python Docs/Art/make_ads.py
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops, ImageEnhance

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.abspath(os.path.join(ROOT, '..', '..'))
OUT = os.path.join(ROOT, 'Ads')
REN = os.path.join(OUT, 'renders')
FONTS = os.path.join(PROJ, 'Assets', '_Project', 'UI', 'Resources', 'Fonts')
LOGOS = os.path.join(PROJ, 'Assets', '_Project', 'UI', 'Resources', 'Corps')

CREAM, YELLOW, ORANGE, RED = (239, 227, 200), (242, 182, 50), (236, 111, 30), (217, 64, 43)
NAVY, INK, TEAL = (14, 20, 32), (24, 22, 20), (70, 200, 220)
W, H = 1600, 900


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


TITLE = lambda s: font('ChakraPetch-BoldItalic.ttf', s)
BODY = lambda s: font('ChakraPetch-Medium.ttf', s)
MONO = lambda s: font('ShareTechMono-Regular.ttf', s)


def render(name):
    im = Image.open(os.path.join(REN, name + '.png')).convert('RGBA')
    bb = im.getbbox()
    return im.crop(bb) if bb else im


def logo(corp, size, color=None):
    im = Image.open(os.path.join(LOGOS, f'corp_{corp}.png')).convert('RGBA')
    im = im.resize((size, size), Image.LANCZOS)
    if color:
        solid = Image.new('RGBA', im.size, color + (255,))
        solid.putalpha(im.getchannel('A'))
        return solid
    return im


def grid(img, color, step=48, width=1, alpha=40):
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for x in range(0, img.width, step):
        d.line([(x, 0), (x, img.height)], fill=color + (alpha,), width=width)
    for y in range(0, img.height, step):
        d.line([(0, y), (img.width, y)], fill=color + (alpha,), width=width)
    img.alpha_composite(layer)


def stripes_h(d, x, y, length, h=14, gap=6, colors=(CREAM, YELLOW, ORANGE, RED)):
    for i, c in enumerate(colors):
        d.rectangle([x, y + i * (h + gap), x + length, y + i * (h + gap) + h], fill=c)


def swoosh(img, x0, y0, radius, h=16, gap=8, colors=(CREAM, YELLOW, ORANGE, RED)):
    """Listras que descem retas e fazem a curva para a direita (canto arredondado da referencia)."""
    d = ImageDraw.Draw(img)
    for i, c in enumerate(colors):
        off = i * (h + gap)
        r = radius - off
        cx, cy = x0 + radius, y0
        d.arc([cx - r - h, cy - r - h, cx + r, cy + r], 90, 180, fill=c, width=h)
        d.rectangle([x0 + off - h // 2 + h // 2 - h // 2, 0, x0 + off + h // 2, cy], fill=c)
        d.rectangle([cx, cy + r, img.width, cy + r + h - 1], fill=c)


def sunburst(img, cx, cy, rays, color, alpha=60, r=2000):
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for i in range(rays):
        a0 = 2 * math.pi * i / rays
        a1 = a0 + math.pi / rays
        d.polygon([(cx, cy), (cx + r * math.cos(a0), cy + r * math.sin(a0)), (cx + r * math.cos(a1), cy + r * math.sin(a1))], fill=color + (alpha,))
    img.alpha_composite(layer)


def glow_paste(img, sprite, pos, color=TEAL, blur=28, strength=1.0):
    halo = Image.new('RGBA', sprite.size, color + (0,))
    halo.putalpha(sprite.getchannel('A').point(lambda v: int(v * 0.8 * strength)))
    pad = blur * 3
    big = Image.new('RGBA', (sprite.width + pad * 2, sprite.height + pad * 2), (0, 0, 0, 0))
    big.paste(halo, (pad, pad))
    big = big.filter(ImageFilter.GaussianBlur(blur))
    img.alpha_composite(big, (pos[0] - pad, pos[1] - pad))
    img.alpha_composite(sprite, pos)


def fit(sprite, w, h):
    s = min(w / sprite.width, h / sprite.height)
    return sprite.resize((int(sprite.width * s), int(sprite.height * s)), Image.LANCZOS)


def text(d, xy, s, f, fill, anchor='la', shadow=None, spacing=0):
    if shadow:
        d.text((xy[0] + 3, xy[1] + 4), s, font=f, fill=shadow, anchor=anchor)
    d.text(xy, s, font=f, fill=fill, anchor=anchor)


def aged(img, seed=1, warmth=0.0):
    """Papel/print envelhecido: grao, vinheta e linhas de varredura leves."""
    rnd = random.Random(seed)
    noise = Image.effect_noise(img.size, 22).convert('L')
    noise = noise.point(lambda v: 128 + (v - 128) * 0.35)
    base = img.convert('RGB')
    grain = Image.merge('RGB', (noise, noise, noise))
    base = ImageChops.overlay(base, grain)
    vig = Image.new('L', img.size, 0)
    vd = ImageDraw.Draw(vig)
    for i in range(60):
        t = i / 60
        vd.rectangle([int(t * 90), int(t * 60), img.width - int(t * 90), img.height - int(t * 60)], outline=int(255 * t))
    vig = vig.filter(ImageFilter.GaussianBlur(60))
    dark = Image.new('RGB', img.size, (10, 8, 6))
    base = Image.composite(base, dark, vig.point(lambda v: 200 + v * 55 // 255))
    lines = Image.new('RGBA', img.size, (0, 0, 0, 0))
    ld = ImageDraw.Draw(lines)
    for y in range(0, img.height, 4):
        ld.line([(0, y), (img.width, y)], fill=(0, 0, 0, 18))
    out = base.convert('RGBA')
    out.alpha_composite(lines)
    # dobras e arranhoes
    sd = ImageDraw.Draw(out)
    for _ in range(10):
        x, y = rnd.randint(0, img.width), rnd.randint(0, img.height)
        sd.line([(x, y), (x + rnd.randint(-12, 12), y + rnd.randint(20, 70))], fill=(255, 245, 220, 10), width=1)
    if warmth:
        out = Image.blend(out, Image.new('RGBA', out.size, (255, 200, 140, 255)), warmth)
    return out


def frame(img, color=CREAM, inset=18, width=4):
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([inset, inset, img.width - inset, img.height - inset], radius=26, outline=color, width=width)


def badge(img, cx, cy, r, lines, fill=ORANGE, ink=INK):
    d = ImageDraw.Draw(img)
    pts = []
    for i in range(36):
        rr = r if i % 2 == 0 else r * 0.86
        a = math.pi * 2 * i / 36
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=fill)
    d.ellipse([cx - r * 0.74, cy - r * 0.74, cx + r * 0.74, cy + r * 0.74], outline=ink, width=3)
    y = cy - (len(lines) - 1) * 0.5 * r * 0.32
    for i, (s, size) in enumerate(lines):
        d.text((cx, y + i * r * 0.32), s, font=TITLE(size), fill=ink, anchor='mm')


def star(img, cx, cy, r, color):
    d = ImageDraw.Draw(img)
    pts = []
    for i in range(10):
        rr = r if i % 2 == 0 else r * 0.42
        a = -math.pi / 2 + math.pi * i / 5
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=color)


def spec_box(d, x, y, rows, w=360):
    rh = 38
    d.rounded_rectangle([x, y, x + w, y + rh * len(rows) + 12], radius=10, fill=CREAM, outline=INK, width=3)
    for i, (k, v) in enumerate(rows):
        yy = y + 6 + i * rh
        d.text((x + 16, yy + rh / 2), k, font=MONO(22), fill=INK, anchor='lm')
        d.text((x + w - 16, yy + rh / 2), v, font=MONO(22), fill=RED, anchor='rm')
        if i < len(rows) - 1:
            d.line([(x + 10, yy + rh), (x + w - 10, yy + rh)], fill=(150, 140, 120), width=1)


# ---------------------------------------------------------------- anuncios

def ad_ship(file, corp, corp_name, ship_render, ship_name, tagline, specs, seed, bg=NAVY):
    img = Image.new('RGBA', (W, H), bg + (255,))
    grid(img, TEAL, 56, alpha=26)
    d = ImageDraw.Draw(img)
    # Faixa creme do topo com a corporacao
    d.rectangle([0, 0, W, 132], fill=CREAM)
    img.alpha_composite(logo(corp, 92), (40, 20))
    text(d, (150, 40), corp_name.upper() + '  PRESENTS', BODY(34), INK)
    text(d, (150, 84), 'OFFICIAL SHIPYARD RELEASE  ·  TAU CETI', MONO(24), (110, 90, 70))
    stripes_h(d, 0, 140, W, h=10, gap=4)
    # Nave
    ship = fit(render(ship_render), 1000, 520)
    sunburst(img, 1050, 470, 28, ORANGE, alpha=22)
    glow_paste(img, ship, (1080 - ship.width // 2, 470 - ship.height // 2), color=(255, 170, 90), blur=34, strength=0.6)
    d = ImageDraw.Draw(img)
    # Titulo
    text(d, (60, 210), 'MEET THE NEW', BODY(44), CREAM)
    text(d, (52, 258), ship_name.upper(), TITLE(132), YELLOW, shadow=(0, 0, 0))
    text(d, (60, 410), tagline.upper(), BODY(32), CREAM)
    spec_box(d, 60, 480, specs)
    # Chamada
    d.rectangle([0, H - 150, W, H], fill=RED)
    stripes_h(d, 0, H - 168, W, h=6, gap=3, colors=(CREAM, YELLOW, ORANGE))
    text(d, (60, H - 75), 'BUY YOURS NOW!', TITLE(84), CREAM, anchor='lm', shadow=(90, 20, 10))
    text(d, (W - 60, H - 95), 'AT ANY ' + corp_name.upper() + ' SHIPYARD', BODY(30), CREAM, anchor='rm')
    text(d, (W - 60, H - 55), 'FINANCING FOR PILOTS IN GOOD STANDING', MONO(22), (255, 220, 200), anchor='rm')
    badge(img, W - 170, 300, 118, [('LAUNCH', 30), ('OFFER!', 40), ('-10% CR', 26)])
    out = aged(img, seed)
    frame(out)
    out.save(os.path.join(OUT, file))
    return out


def ad_federation(file):
    img = Image.new('RGBA', (W, H), (150, 28, 22, 255))
    sunburst(img, W // 2, 380, 36, (255, 200, 120), alpha=40)
    d = ImageDraw.Draw(img)
    d.ellipse([W // 2 - 250, 130, W // 2 + 250, 630], fill=CREAM)
    d.ellipse([W // 2 - 230, 150, W // 2 + 230, 610], outline=RED, width=8)
    img.alpha_composite(logo('federation', 380, color=(30, 34, 52)), (W // 2 - 190, 190))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, W, 90], fill=INK)
    text(d, (W // 2, 45), 'FEDERATION OF TAU CETI  ·  MINISTRY OF ORDER', MONO(30), YELLOW, anchor='mm')
    d.rectangle([0, 660, W, 800], fill=CREAM)
    stripes_h(d, 0, 644, W, h=8, gap=0, colors=(YELLOW,))
    text(d, (W // 2, 712), 'ENSURING YOUR SAFETY', TITLE(86), INK, anchor='mm')
    text(d, (W // 2, 772), 'IN TAU CETI', TITLE(52), RED, anchor='mm')
    d.rectangle([0, 800, W, H], fill=INK)
    text(d, (W // 2, 850), 'PATROLS · ARMISTICE ZONES · KILL PERMITS · JUMP NETWORK', MONO(28), CREAM, anchor='mm')
    for x in (130, W - 130):
        badge(img, x, 380, 90, [('', 46), ('SAFE', 30)], fill=YELLOW)
        star(img, x, 352, 26, INK)
    out = aged(img, 7, warmth=0.04)
    frame(out, CREAM)
    out.save(os.path.join(OUT, file))
    return out


def ad_contraband(file):
    img = Image.new('RGBA', (W, H), CREAM + (255,))
    grid(img, (120, 100, 80), 60, alpha=30)
    d = ImageDraw.Draw(img)
    for i in range(0, W + H, 90):
        d.polygon([(i, 0), (i + 45, 0), (i - H + 45, H), (i - H, H)], fill=(242, 182, 50, 255) if (i // 90) % 2 == 0 else (30, 28, 26, 255))
    d.rectangle([90, 90, W - 90, H - 90], fill=CREAM)
    img.alpha_composite(logo('federation', 200, color=(30, 34, 52)), (130, 130))
    d = ImageDraw.Draw(img)
    text(d, (360, 140), 'FEDERATION NOTICE  Nº 0447', MONO(30), RED)
    text(d, (356, 180), 'SMOOSH KILLS', TITLE(120), INK)
    text(d, (360, 330), 'CARRYING CONTRABAND IS A CRIME IN ALL CONTROLLED SECTORS.', BODY(32), INK)
    text(d, (360, 380), 'PATROLS SCAN CARGO WITHIN 1.5 KM. SEIZURE + FINES.', BODY(32), INK)
    d.rectangle([130, 470, W - 130, 640], fill=RED)
    text(d, (W // 2, 520), 'REPORT TRAFFICKERS', TITLE(70), CREAM, anchor='mm')
    text(d, (W // 2, 595), 'CHANNEL 7 · ANY FEDERATION POST · REWARDS PAID', MONO(30), CREAM, anchor='mm')
    text(d, (W // 2, 720), 'A CLEAN FRONTIER IS A SAFE FRONTIER.', BODY(38), INK, anchor='mm')
    out = aged(img, 11, warmth=0.03)
    out.save(os.path.join(OUT, file))
    return out


def ad_gate(file):
    img = Image.new('RGBA', (W, H), (8, 12, 24, 255))
    rnd = random.Random(3)
    d = ImageDraw.Draw(img)
    for _ in range(260):
        x, y = rnd.randint(0, W), rnd.randint(0, H)
        v = rnd.randint(120, 255)
        d.point((x, y), fill=(v, v, v, 255))
    gate = fit(render('warpgate'), 760, 760)
    gx, gy = W - 80 - gate.width, (H - gate.height) // 2 + 20
    # brilho do anel interno
    ring = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ring)
    cx, cy = gx + gate.width // 2, gy + int(gate.height * 0.47)
    rd.ellipse([cx - 230, cy - 230, cx + 230, cy + 230], outline=(90, 230, 255, 255), width=70)
    ring = ring.filter(ImageFilter.GaussianBlur(40))
    img.alpha_composite(ring)
    glow_paste(img, gate, (gx, gy), color=(80, 200, 255), blur=30, strength=0.5)
    d = ImageDraw.Draw(img)
    swoosh(img, 50, H - 190, 110, h=12, gap=6)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('federation', 110), (230, 60))
    text(d, (360, 80), 'FEDERATION JUMP NETWORK', MONO(30), YELLOW)
    text(d, (360, 118), 'TAU CETI · 7 SECTORS · 12 GATES', MONO(24), CREAM)
    text(d, (226, 210), 'TRAVEL FAR.', TITLE(104), CREAM, shadow=(0, 0, 0))
    text(d, (226, 320), 'TRAVEL SAFE.', TITLE(104), YELLOW, shadow=(0, 0, 0))
    text(d, (232, 460), 'NEW-GENERATION RINGS NOW ONLINE', BODY(34), CREAM)
    d.rounded_rectangle([232, 520, 760, 690], radius=12, outline=CREAM, width=3)
    for i, (k, v) in enumerate([('TOLL · P SHIPS', '150 CR'), ('TOLL · M SHIPS', '300 CR'), ('TOLL · G SHIPS', '600 CR')]):
        text(d, (252, 548 + i * 50), k, MONO(26), CREAM)
        text(d, (740, 548 + i * 50), v, MONO(26), YELLOW, anchor='ra')
    text(d, (232, 706), 'KEEP ARMS LOCKED IN THE APPROACH CORRIDOR.', MONO(24), (200, 210, 220))
    out = aged(img, 5)
    frame(out, YELLOW)
    out.save(os.path.join(OUT, file))
    return out


def ad_station(file, render_name, corp, corp_name, station_name, line1, services, seed):
    img = Image.new('RGBA', (W, H), (20, 26, 36, 255))
    d = ImageDraw.Draw(img)
    # Ceu de por do sol com o planeta
    for y in range(H):
        t = y / H
        c = (int(30 + 200 * t * t), int(26 + 90 * t * t), int(40 + 20 * t))
        d.line([(0, y), (W, y)], fill=c)
    d.ellipse([-300, 560, 900, 1500], fill=(120, 70, 50))
    d.ellipse([-260, 590, 860, 1460], fill=(160, 96, 64))
    st = fit(render(render_name), 900, 600)
    glow_paste(img, st, (W - st.width - 80, 170), color=(255, 190, 120), blur=30, strength=0.45)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 760, H], fill=(14, 18, 26, 210))
    stripes_h(d, 760, 0, 0, h=0)
    for i, c in enumerate((CREAM, YELLOW, ORANGE, RED)):
        d.rectangle([760 + i * 14, 0, 770 + i * 14, H], fill=c)
    img.alpha_composite(logo(corp, 120), (60, 60))
    d = ImageDraw.Draw(img)
    text(d, (200, 82), corp_name.upper(), BODY(36), CREAM)
    text(d, (200, 130), 'WELCOMES YOU', MONO(26), YELLOW)
    text(d, (60, 240), 'VISIT', BODY(48), CREAM)
    for i, w in enumerate(station_name.upper().split(' ', 1)):
        text(d, (54, 290 + i * 104), w, TITLE(100), YELLOW, shadow=(0, 0, 0))
    text(d, (60, 520), line1.upper(), BODY(30), CREAM)
    for i, s in enumerate(services):
        d.rounded_rectangle([60, 580 + i * 62, 520, 628 + i * 62], radius=8, fill=CREAM)
        text(d, (80, 604 + i * 62), '> ' + s.upper(), MONO(28), INK, anchor='lm')
    out = aged(img, seed, warmth=0.03)
    frame(out)
    out.save(os.path.join(OUT, file))
    return out


def corp_plate(file, corp, name, motto, color):
    w, h = 1600, 360
    img = Image.new('RGBA', (w, h), (18, 22, 30, 255))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([20, 20, w - 20, h - 20], radius=30, fill=color, outline=CREAM, width=6)
    d.rounded_rectangle([44, 44, 312, h - 44], radius=20, fill=CREAM)
    img.alpha_composite(logo(corp, 230), (61, 65))
    d = ImageDraw.Draw(img)
    text(d, (360, 110), name.upper(), TITLE(96), CREAM, shadow=(0, 0, 0))
    text(d, (366, 230), motto.upper(), MONO(34), CREAM)
    for i, c in enumerate((CREAM, YELLOW, ORANGE, RED)):
        d.rectangle([w - 300 + i * 50, 60, w - 270 + i * 50, h - 60], fill=c)
    out = aged(img, hash(corp) % 100)
    out.save(os.path.join(OUT, file))
    return out



# ---------------------------------------------------------------- verticais (900 x 1600)
VW, VH = 900, 1600


def vad_ship(file, corp, corp_name, ship_render, ship_name, tagline, specs, seed):
    img = Image.new('RGBA', (VW, VH), NAVY + (255,))
    grid(img, TEAL, 50, alpha=26)
    sunburst(img, VW // 2, 760, 26, ORANGE, alpha=24)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, VW, 170], fill=CREAM)
    img.alpha_composite(logo(corp, 120), (30, 25))
    text(d, (170, 52), corp_name.upper(), BODY(40), INK)
    text(d, (170, 104), 'PRESENTS', MONO(28), (110, 90, 70))
    stripes_h(d, 0, 178, VW, h=10, gap=4)
    text(d, (VW // 2, 300), 'MEET THE NEW', BODY(46), CREAM, anchor='mm')
    text(d, (VW // 2, 400), ship_name.upper(), TITLE(132), YELLOW, anchor='mm', shadow=(0, 0, 0))
    ship = fit(render(ship_render), 820, 520)
    glow_paste(img, ship, (VW // 2 - ship.width // 2, 760 - ship.height // 2), color=(255, 170, 90), blur=32, strength=0.6)
    d = ImageDraw.Draw(img)
    text(d, (VW // 2, 1060), tagline.upper(), BODY(34), CREAM, anchor='mm')
    spec_box(d, VW // 2 - 220, 1110, specs, w=440)
    d.rectangle([0, VH - 250, VW, VH], fill=RED)
    stripes_h(d, 0, VH - 268, VW, h=6, gap=3, colors=(CREAM, YELLOW, ORANGE))
    text(d, (VW // 2, VH - 170), 'BUY YOURS', TITLE(92), CREAM, anchor='mm', shadow=(90, 20, 10))
    text(d, (VW // 2, VH - 80), 'NOW!', TITLE(92), YELLOW, anchor='mm', shadow=(90, 20, 10))
    badge(img, VW - 120, 560, 100, [('LAUNCH', 26), ('OFFER!', 34), ('-10% CR', 22)])
    out = aged(img, seed)
    frame(out)
    out.save(os.path.join(OUT, file))
    return out


def vad_federation(file):
    img = Image.new('RGBA', (VW, VH), (150, 28, 22, 255))
    sunburst(img, VW // 2, 600, 30, (255, 200, 120), alpha=40)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, VW, 110], fill=INK)
    text(d, (VW // 2, 40), 'FEDERATION OF TAU CETI', MONO(32), YELLOW, anchor='mm')
    text(d, (VW // 2, 80), 'MINISTRY OF ORDER', MONO(26), CREAM, anchor='mm')
    d.ellipse([VW // 2 - 300, 300, VW // 2 + 300, 900], fill=CREAM)
    d.ellipse([VW // 2 - 278, 322, VW // 2 + 278, 878], outline=RED, width=8)
    img.alpha_composite(logo('federation', 440, color=(30, 34, 52)), (VW // 2 - 220, 380))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 1000, VW, 1330], fill=CREAM)
    stripes_h(d, 0, 984, VW, h=8, gap=0, colors=(YELLOW,))
    text(d, (VW // 2, 1080), 'ENSURING', TITLE(96), INK, anchor='mm')
    text(d, (VW // 2, 1175), 'YOUR SAFETY', TITLE(96), INK, anchor='mm')
    text(d, (VW // 2, 1270), 'IN TAU CETI', TITLE(64), RED, anchor='mm')
    d.rectangle([0, 1330, VW, VH], fill=INK)
    for i, line in enumerate(['PATROLS · ARMISTICE ZONES', 'KILL PERMITS · JUMP NETWORK']):
        text(d, (VW // 2, 1420 + i * 60), line, MONO(30), CREAM, anchor='mm')
    out = aged(img, 8, warmth=0.04)
    frame(out, CREAM)
    out.save(os.path.join(OUT, file))
    return out


def vad_gate(file):
    img = Image.new('RGBA', (VW, VH), (8, 12, 24, 255))
    rnd = random.Random(4)
    d = ImageDraw.Draw(img)
    for _ in range(220):
        v = rnd.randint(120, 255)
        d.point((rnd.randint(0, VW), rnd.randint(0, VH)), fill=(v, v, v, 255))
    gate = fit(render('warpgate'), 760, 760)
    gx, gy = (VW - gate.width) // 2, 470
    ring = Image.new('RGBA', (VW, VH), (0, 0, 0, 0))
    rd = ImageDraw.Draw(ring)
    cx, cy = gx + gate.width // 2, gy + int(gate.height * 0.47)
    rd.ellipse([cx - 220, cy - 220, cx + 220, cy + 220], outline=(90, 230, 255, 255), width=70)
    img.alpha_composite(ring.filter(ImageFilter.GaussianBlur(40)))
    glow_paste(img, gate, (gx, gy), color=(80, 200, 255), blur=30, strength=0.5)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('federation', 100), (VW // 2 - 50, 50))
    text(d, (VW // 2, 185), 'FEDERATION JUMP NETWORK', MONO(30), YELLOW, anchor='mm')
    text(d, (VW // 2, 300), 'TRAVEL FAR.', TITLE(100), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 400), 'TRAVEL SAFE.', TITLE(100), YELLOW, anchor='mm', shadow=(0, 0, 0))
    for i, c in enumerate((CREAM, YELLOW, ORANGE, RED)):
        d.rectangle([0, 1270 + i * 18, VW, 1281 + i * 18], fill=c)
    text(d, (VW // 2, 1400), 'TOLL FROM 150 CR', TITLE(64), CREAM, anchor='mm')
    text(d, (VW // 2, 1470), 'P 150 · M 300 · G 600', MONO(32), YELLOW, anchor='mm')
    text(d, (VW // 2, 1530), 'KEEP ARMS LOCKED IN THE CORRIDOR', MONO(24), (200, 210, 220), anchor='mm')
    out = aged(img, 6)
    frame(out, YELLOW)
    out.save(os.path.join(OUT, file))
    return out


def vad_contraband(file):
    img = Image.new('RGBA', (VW, VH), CREAM + (255,))
    d = ImageDraw.Draw(img)
    for i in range(0, VW + VH, 90):
        d.polygon([(i, 0), (i + 45, 0), (i - VH + 45, VH), (i - VH, VH)], fill=YELLOW if (i // 90) % 2 == 0 else (30, 28, 26))
    d.rectangle([70, 70, VW - 70, VH - 70], fill=CREAM)
    img.alpha_composite(logo('federation', 260, color=(30, 34, 52)), (VW // 2 - 130, 120))
    d = ImageDraw.Draw(img)
    text(d, (VW // 2, 440), 'FEDERATION NOTICE  Nº 0447', MONO(30), RED, anchor='mm')
    text(d, (VW // 2, 560), 'SMOOSH', TITLE(150), INK, anchor='mm')
    text(d, (VW // 2, 700), 'KILLS', TITLE(150), RED, anchor='mm')
    for i, line in enumerate(['CONTRABAND IS A CRIME IN', 'ALL CONTROLLED SECTORS.', 'PATROLS SCAN CARGO WITHIN 1.5 KM.']):
        text(d, (VW // 2, 840 + i * 52), line, BODY(34), INK, anchor='mm')
    d.rectangle([110, 1040, VW - 110, 1300], fill=RED)
    text(d, (VW // 2, 1120), 'REPORT', TITLE(84), CREAM, anchor='mm')
    text(d, (VW // 2, 1210), 'TRAFFICKERS', TITLE(70), CREAM, anchor='mm')
    text(d, (VW // 2, 1270), 'CHANNEL 7 · REWARDS PAID', MONO(26), CREAM, anchor='mm')
    text(d, (VW // 2, 1420), 'A CLEAN FRONTIER', BODY(42), INK, anchor='mm')
    text(d, (VW // 2, 1475), 'IS A SAFE FRONTIER.', BODY(42), INK, anchor='mm')
    out = aged(img, 12, warmth=0.03)
    out.save(os.path.join(OUT, file))
    return out


def vad_station(file, render_name, corp, corp_name, station_name, services, seed):
    img = Image.new('RGBA', (VW, VH), (20, 26, 36, 255))
    d = ImageDraw.Draw(img)
    for y in range(VH):
        t = y / VH
        d.line([(0, y), (VW, y)], fill=(int(24 + 200 * t * t), int(22 + 90 * t * t), int(40 + 20 * t)))
    d.ellipse([-500, 1150, 1400, 2600], fill=(150, 90, 60))
    st = fit(render(render_name), 820, 640)
    glow_paste(img, st, (VW // 2 - st.width // 2, 470), color=(255, 190, 120), blur=30, strength=0.45)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo(corp, 110), (40, 40))
    text(d, (170, 62), corp_name.upper(), BODY(36), CREAM)
    text(d, (170, 110), 'WELCOMES YOU', MONO(26), YELLOW)
    text(d, (VW // 2, 250), 'VISIT', BODY(50), CREAM, anchor='mm')
    for i, w in enumerate(station_name.upper().split(' ', 1)):
        text(d, (VW // 2, 340 + i * 100), w, TITLE(104), YELLOW, anchor='mm', shadow=(0, 0, 0))
    for i, s in enumerate(services):
        d.rounded_rectangle([130, 1200 + i * 72, VW - 130, 1254 + i * 72], radius=8, fill=CREAM)
        text(d, (VW // 2, 1227 + i * 72), '> ' + s.upper(), MONO(30), INK, anchor='mm')
    out = aged(img, seed, warmth=0.03)
    frame(out)
    out.save(os.path.join(OUT, file))
    return out


# ---------------------------------------------------------------- como fica na tela (CRT acesa)

def crt_screen(ad, file, bezel=40):
    """Anuncio numa tela acesa: luz de fundo (o branco mais aceso, preto levantado), mascara RGB, linhas de
    varredura, faixa clara rolando, brilho que vaza (bloom) e moldura escura com cantos arredondados."""
    a = ad.convert('RGB')
    w, h = a.size
    lifted = Image.eval(a, lambda v: int(22 + v * 0.93))               # tela emissiva: preto nunca e 0
    bright = ImageEnhance.Brightness(lifted).enhance(0.92)
    bloom = bright.filter(ImageFilter.GaussianBlur(16)).point(lambda v: int(max(0, v - 175) * 0.9))
    out = ImageChops.add(bright, bloom)
    mask = Image.new('RGB', (3, 1))
    mask.putdata([(255, 190, 190), (190, 255, 190), (190, 190, 255)])  # mascara de fosforo RGB
    mask = mask.resize((w, h // 3 + 1), Image.NEAREST) if False else Image.new('RGB', (w, h))
    md = ImageDraw.Draw(mask)
    for x in range(w):
        c = ((255, 200, 200), (200, 255, 200), (200, 200, 255))[x % 3]
        md.line([(x, 0), (x, h)], fill=c)
    out = ImageChops.multiply(out, mask)
    lines = Image.new('RGB', (w, h), (255, 255, 255))
    ld = ImageDraw.Draw(lines)
    for y in range(0, h, 3):
        ld.line([(0, y), (w, y)], fill=(170, 170, 170))
    out = ImageChops.multiply(out, lines)
    band = Image.new('L', (w, h), 0)
    bd = ImageDraw.Draw(band)
    y0 = int(h * 0.62)
    for i in range(90):
        bd.line([(0, y0 + i), (w, y0 + i)], fill=int(36 * math.sin(math.pi * i / 90)))
    out = Image.composite(Image.new('RGB', (w, h), (255, 255, 255)), out, band)
    out = ImageEnhance.Brightness(out).enhance(1.12)
    # moldura e cantos
    W2, H2 = w + bezel * 2, h + bezel * 2
    frame_img = Image.new('RGB', (W2, H2), (22, 22, 26))
    fd = ImageDraw.Draw(frame_img)
    fd.rounded_rectangle([6, 6, W2 - 6, H2 - 6], radius=36, outline=(60, 60, 66), width=6)
    glow = Image.new('RGB', (W2, H2), (0, 0, 0))
    glow.paste(out, (bezel, bezel))
    glow = glow.filter(ImageFilter.GaussianBlur(24))
    frame_img = ImageChops.add(frame_img, ImageEnhance.Brightness(glow).enhance(0.45))
    m = Image.new('L', (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, w, h], radius=30, fill=255)
    frame_img.paste(out, (bezel, bezel), m)
    frame_img.save(os.path.join(OUT, file))
    return frame_img


def main():
    os.makedirs(OUT, exist_ok=True)
    ads = [
        ad_ship('ad_pioneer.png', 'nova', 'Nova Biotechnology', 'pioneer', 'Pioneer',
                'The explorer that started it all', [('CLASS', 'SCOUT'), ('HARDPOINTS', '4'), ('CARGO', '60 T'), ('COCKPIT', 'FULL VIEW')], 21),
        ad_ship('ad_hauler.png', 'magna', 'Magna Hauling Co.', 'SM_Ship_Transport_01', 'Longhaul',
                'Move more. Earn more.', [('CLASS', 'CARGO'), ('HARDPOINTS', '2'), ('CARGO', '600 T'), ('DOCK', 'M')], 22),
        ad_ship('ad_striker.png', 'atlas', 'Atlas Universal', 'SM_Ship_Fighter_Heavy_01', 'Striker',
                'Built for the frontier', [('CLASS', 'ASSAULT'), ('HARDPOINTS', '5'), ('SHIELD', 'HEAVY'), ('DOCK', 'P')], 23),
        ad_federation('ad_federation.png'),
        ad_gate('ad_jumpgate.png'),
        ad_station('ad_apollo.png', 'apollo', 'nova', 'Nova Biotechnology', 'Apollo Outpost', 'Your last stop before the Belt',
                   ['Fuel & repairs', 'Ice and water market', 'Contracts board'], 31),
        ad_contraband('ad_contraband.png'),
    ]
    plates = [
        corp_plate('plate_nova.png', 'nova', 'Nova Biotechnology', 'Life science for the frontier', (24, 92, 110)),
        corp_plate('plate_magna.png', 'magna', 'Magna Hauling Co.', 'Heavy loads. Light prices.', (120, 52, 30)),
        corp_plate('plate_atlas.png', 'atlas', 'Atlas Universal', 'Building Tau Ceti, block by block', (110, 84, 40)),
        corp_plate('plate_federation.png', 'federation', 'Federation', 'Order · Safety · Progress', (40, 48, 80)),
    ]
    verticals = [
        vad_ship('vad_pioneer.png', 'nova', 'Nova Biotechnology', 'pioneer', 'Pioneer', 'The explorer that started it all',
                 [('CLASS', 'SCOUT'), ('HARDPOINTS', '4'), ('CARGO', '60 T')], 41),
        vad_ship('vad_striker.png', 'atlas', 'Atlas Universal', 'SM_Ship_Fighter_Heavy_01', 'Striker', 'Built for the frontier',
                 [('CLASS', 'ASSAULT'), ('HARDPOINTS', '5'), ('SHIELD', 'HEAVY')], 42),
        vad_federation('vad_federation.png'),
        vad_gate('vad_jumpgate.png'),
        vad_station('vad_apollo.png', 'apollo', 'nova', 'Nova Biotechnology', 'Apollo Outpost', ['Fuel & repairs', 'Ice and water market', 'Contracts board'], 43),
        vad_contraband('vad_contraband.png'),
    ]
    vs = Image.new('RGB', (450 * 6, 800), (30, 30, 34))
    for i, v in enumerate(verticals):
        vs.paste(v.convert('RGB').resize((450, 800)), (i * 450, 0))
    vs.save(os.path.join(OUT, 'ads_vertical_sheet.png'))
    # Previa na tela acesa (CRT): um horizontal e um vertical.
    crt_screen(ads[0], 'screen_preview_pioneer.png')
    crt_screen(verticals[2], 'screen_preview_federation_vertical.png')
    # Folha com tudo (miniaturas)
    tw, th = 800, 450
    sheet = Image.new('RGB', (tw * 2, th * 4 + 180 * 2), (30, 30, 34))
    for i, a in enumerate(ads):
        sheet.paste(a.convert('RGB').resize((tw, th)), ((i % 2) * tw, (i // 2) * th))
    for i, p in enumerate(plates):
        sheet.paste(p.convert('RGB').resize((tw, 180)), ((i % 2) * tw, th * 4 + (i // 2) * 180))
    sheet.save(os.path.join(OUT, 'ads_sheet.png'))
    print('ok', len(ads), 'anuncios,', len(plates), 'placas')


if __name__ == '__main__':
    main()

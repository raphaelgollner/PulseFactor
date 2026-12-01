# Um estilo de anuncio por corporacao (pedido do autor, 2026-11-27). Usa as pecas de make_ads.py.
#   Nova Biotechnology   : ciencia e exploracao. Azul profundo, carta estelar, orbitas, planta tecnica em ciano,
#                       paineis creme limpos de laboratorio.
#   Magna Hauling Co. : industria e carga. Chapa de aco com rebites, faixas de perigo amarelo/preto, ferrugem,
#                       etiqueta de conteiner com codigo de barras, carimbos "HEAVY DUTY".
#   Atlas Universal   : seguranca. Verde-oliva e grafite, chevrons, mira, escudo, estencil militar, vermelho de alerta.
#   Federacao         : sobria e oficial. Azul-marinho, creme e dourado fosco, filetes finos, selo, texto centrado,
#                       sem raios nem selos de oferta.
#   python Docs/Art/ad_styles.py   (depois de make_ads.py ter os renders)
import math, os, random
from PIL import Image, ImageDraw, ImageFilter
import make_ads as M
from make_ads import (CREAM, YELLOW, ORANGE, RED, INK, TITLE, BODY, MONO, render, logo, fit, glow_paste, text, aged,
                      frame, badge, star, stripes_h, grid, OUT)

W, H = 1600, 900
VW, VH = 900, 1600

# ---------------------------------------------------------------- elementos


def rivets(d, x0, y0, x1, y1, step=60, r=5, color=(150, 140, 130)):
    for x in range(x0, x1 + 1, step):
        for y in (y0, y1):
            d.ellipse([x - r, y - r, x + r, y + r], fill=color, outline=(60, 55, 50))


def hazard(d, x0, y0, x1, y1, w=40, c1=YELLOW, c2=(28, 26, 24)):
    d.rectangle([x0, y0, x1, y1], fill=c2)
    for i in range(x0 - (y1 - y0), x1 + w, w * 2):
        d.polygon([(i, y1), (i + w, y1), (i + w + (y1 - y0), y0), (i + (y1 - y0), y0)], fill=c1)


def steel(img, seed=1, base=(92, 96, 100)):
    rnd = random.Random(seed)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, img.width, img.height], fill=base)
    for y in range(0, img.height, 2):                        # aco escovado
        v = rnd.randint(-8, 8)
        d.line([(0, y), (img.width, y)], fill=tuple(max(0, min(255, c + v)) for c in base))
    for _ in range(40):                                      # manchas de ferrugem
        x, y, r = rnd.randint(0, img.width), rnd.randint(0, img.height), rnd.randint(10, 60)
        blob = Image.new('RGBA', img.size, (0, 0, 0, 0))
        ImageDraw.Draw(blob).ellipse([x - r, y - r, x + r, y + r], fill=(140, 70, 30, 60))
        img.alpha_composite(blob.filter(ImageFilter.GaussianBlur(r * 0.5)))


def barcode(d, x, y, w, h, seed=3, color=INK):
    rnd = random.Random(seed)
    cx = x
    while cx < x + w:
        bw = rnd.choice((2, 2, 3, 5))
        d.rectangle([cx, y, cx + bw - 1, y + h], fill=color)
        cx += bw + rnd.choice((2, 3, 4))


def stamp(img, cx, cy, s, color=RED, angle=-12, size=46):
    layer = Image.new('RGBA', (900, 240), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ld.rounded_rectangle([10, 10, 890, 230], radius=16, outline=color + (230,), width=8)
    ld.text((450, 120), s, font=TITLE(size * 2), fill=color + (230,), anchor='mm')
    layer = layer.resize((450, 120), Image.LANCZOS).rotate(angle, expand=True, resample=Image.BICUBIC)
    img.alpha_composite(layer, (int(cx - layer.width / 2), int(cy - layer.height / 2)))


def starchart(img, seed=5, color=(120, 200, 230)):
    rnd = random.Random(seed)
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for _ in range(300):
        v = rnd.randint(140, 255)
        x, y = rnd.randint(0, img.width), rnd.randint(0, img.height)
        d.point((x, y), fill=(v, v, v, 255))
    pts = [(rnd.randint(0, img.width), rnd.randint(0, img.height)) for _ in range(14)]
    for a, b in zip(pts, pts[1:]):
        if math.dist(a, b) < 380:
            d.line([a, b], fill=color + (70,), width=2)
            for p in (a, b):
                d.ellipse([p[0] - 4, p[1] - 4, p[0] + 4, p[1] + 4], outline=color + (160,), width=2)
    img.alpha_composite(layer)


def orbits(img, cx, cy, radii, color=(120, 200, 230), alpha=80):
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for i, r in enumerate(radii):
        d.ellipse([cx - r, cy - r * 0.42, cx + r, cy + r * 0.42], outline=color + (alpha,), width=2)
        a = 0.9 + i * 1.7
        px, py = cx + r * math.cos(a), cy + r * 0.42 * math.sin(a)
        d.ellipse([px - 7, py - 7, px + 7, py + 7], fill=color + (200,))
    img.alpha_composite(layer)


def chevrons(d, x, y, n, size, color, gap=14):
    for i in range(n):
        xx = x + i * (size // 2 + gap)
        d.polygon([(xx, y), (xx + size // 2, y + size // 2), (xx, y + size), (xx + size // 3, y + size), (xx + size // 2 + size // 3, y + size // 2), (xx + size // 3, y)], fill=color)


def reticle(img, cx, cy, r, color=(220, 70, 50), alpha=150):
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    c = color + (alpha,)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=c, width=3)
    d.ellipse([cx - r * 0.55, cy - r * 0.55, cx + r * 0.55, cy + r * 0.55], outline=c, width=2)
    for a in range(0, 360, 90):
        x0, y0 = cx + r * 0.7 * math.cos(math.radians(a)), cy + r * 0.7 * math.sin(math.radians(a))
        x1, y1 = cx + r * 1.15 * math.cos(math.radians(a)), cy + r * 1.15 * math.sin(math.radians(a))
        d.line([(x0, y0), (x1, y1)], fill=c, width=4)
    for a in range(0, 360, 15):
        x0, y0 = cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a))
        x1, y1 = cx + r * 0.94 * math.cos(math.radians(a)), cy + r * 0.94 * math.sin(math.radians(a))
        d.line([(x0, y0), (x1, y1)], fill=c, width=2)
    img.alpha_composite(layer)


def fine_rules(d, y, w, color, x0=60):
    d.line([(x0, y), (w - x0, y)], fill=color, width=2)
    d.line([(x0, y + 8), (w - x0, y + 8)], fill=color, width=1)


def kv(d, x, y, rows, w, fg, accent, line):
    for i, (k, v) in enumerate(rows):
        yy = y + i * 44
        text(d, (x, yy), k, MONO(24), fg)
        text(d, (x + w, yy), v, MONO(24), accent, anchor='ra')
        d.line([(x, yy + 36), (x + w, yy + 36)], fill=line, width=1)


# ---------------------------------------------------------------- NOVA (ciencia / exploracao)

NOVA_BG, NOVA_CY = (10, 22, 40), (110, 205, 225)


def nova_base(w, h, seed):
    img = Image.new('RGBA', (w, h), NOVA_BG + (255,))
    grid(img, NOVA_CY, 40, alpha=18)
    starchart(img, seed)
    return img


def nova_ship(file, ship_render, ship_name, tagline, specs, seed=51):
    img = nova_base(W, H, seed)
    orbits(img, 1080, 470, [260, 380, 500])
    d = ImageDraw.Draw(img)
    d.ellipse([1500, -260, 2100, 340], fill=(40, 70, 110))     # planeta no canto
    d.ellipse([1520, -240, 2080, 320], fill=(60, 110, 150))
    ship = fit(render(ship_render), 900, 500)
    glow_paste(img, ship, (1080 - ship.width // 2, 470 - ship.height // 2), color=NOVA_CY, blur=30, strength=0.45)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('nova', 90), (60, 46))
    text(d, (170, 62), 'NOVA BIOTECHNOLOGY', BODY(36), CREAM)
    text(d, (170, 106), 'DEPARTMENT OF EXPLORATION', MONO(24), NOVA_CY)
    text(d, (60, 210), 'DISCOVER WITH THE', BODY(40), CREAM)
    text(d, (52, 256), ship_name.upper(), TITLE(130), CREAM, shadow=(0, 0, 0))
    text(d, (60, 400), tagline.upper(), BODY(30), NOVA_CY)
    d.rounded_rectangle([60, 460, 470, 700], radius=14, fill=(238, 232, 214), outline=NOVA_CY, width=3)
    text(d, (80, 476), 'SPECIFICATION SHEET', MONO(22), (40, 90, 110))
    kv(d, 80, 516, specs, 370, INK, (30, 110, 140), (170, 170, 160))
    d.rectangle([0, H - 140, W, H], fill=(238, 232, 214))
    for i, c in enumerate((NOVA_CY, (60, 140, 180), (30, 80, 120))):
        d.rectangle([0, H - 152 + i * 4, W, H - 150 + i * 4], fill=c)
    text(d, (60, H - 70), 'BUY YOURS NOW!', TITLE(76), (20, 60, 90), anchor='lm')
    text(d, (W - 60, H - 88), 'AT ANY NOVA BIOTECHNOLOGY SHIPYARD', BODY(28), (20, 60, 90), anchor='rm')
    text(d, (W - 60, H - 50), 'EXPLORERS CREDIT PROGRAMME · 0% FOR 6 CYCLES', MONO(22), (60, 110, 130), anchor='rm')
    out = aged(img, seed)
    frame(out, NOVA_CY)
    out.save(os.path.join(OUT, file))
    return out


def nova_station(file, render_name, station_name, services, seed=52):
    img = nova_base(W, H, seed)
    orbits(img, 1100, 480, [300, 430])
    st = fit(render(render_name), 860, 600)
    glow_paste(img, st, (1100 - st.width // 2, 480 - st.height // 2), color=NOVA_CY, blur=30, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('nova', 90), (60, 46))
    text(d, (170, 62), 'NOVA BIOTECHNOLOGY', BODY(36), CREAM)
    text(d, (170, 106), 'RESEARCH OUTPOST NETWORK', MONO(24), NOVA_CY)
    text(d, (60, 220), 'WELCOME TO', BODY(42), CREAM)
    for i, w in enumerate(station_name.upper().split(' ', 1)):
        text(d, (52, 268 + i * 100), w, TITLE(100), CREAM, shadow=(0, 0, 0))
    for i, s in enumerate(services):
        d.rounded_rectangle([60, 520 + i * 64, 520, 568 + i * 64], radius=8, outline=NOVA_CY, width=2, fill=(16, 36, 60))
        text(d, (80, 544 + i * 64), '> ' + s.upper(), MONO(26), CREAM, anchor='lm')
    text(d, (60, H - 70), 'THE FRONTIER STARTS HERE.', TITLE(56), NOVA_CY, anchor='lm')
    out = aged(img, seed)
    frame(out, NOVA_CY)
    out.save(os.path.join(OUT, file))
    return out


def nova_vertical(file, ship_render, ship_name, seed=53):
    img = nova_base(VW, VH, seed)
    orbits(img, VW // 2, 780, [240, 360])
    ship = fit(render(ship_render), 780, 480)
    glow_paste(img, ship, (VW // 2 - ship.width // 2, 780 - ship.height // 2), color=NOVA_CY, blur=30, strength=0.45)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('nova', 120), (VW // 2 - 60, 50))
    text(d, (VW // 2, 205), 'NOVA BIOTECHNOLOGY · EXPLORATION', MONO(26), NOVA_CY, anchor='mm')
    text(d, (VW // 2, 330), 'DISCOVER', TITLE(110), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 440), 'THE UNKNOWN', TITLE(80), NOVA_CY, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 1080), 'WITH THE ' + ship_name.upper(), BODY(46), CREAM, anchor='mm')
    d.rectangle([0, VH - 260, VW, VH], fill=(238, 232, 214))
    text(d, (VW // 2, VH - 170), 'BUY YOURS NOW!', TITLE(84), (20, 60, 90), anchor='mm')
    text(d, (VW // 2, VH - 90), 'AT ANY NOVA SHIPYARD', MONO(30), (60, 110, 130), anchor='mm')
    out = aged(img, seed)
    frame(out, NOVA_CY)
    out.save(os.path.join(OUT, file))
    return out


# ---------------------------------------------------------------- MAGNA (industria / carga)

RUST, STEEL = (176, 74, 30), (92, 96, 100)


def magna_ship(file, ship_render, ship_name, tagline, specs, seed=61):
    img = Image.new('RGBA', (W, H))
    steel(img, seed)
    d = ImageDraw.Draw(img)
    hazard(d, 0, 0, W, 70)
    hazard(d, 0, H - 70, W, H)
    d.rectangle([40, 110, 640, H - 110], fill=(46, 44, 42))
    rivets(d, 60, 130, 620, H - 130, step=56)
    ship = fit(render(ship_render), 860, 520)
    glow_paste(img, ship, (1130 - ship.width // 2, 480 - ship.height // 2), color=(255, 150, 60), blur=26, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('magna', 96), (80, 150))
    text(d, (190, 166), 'MAGNA HAULING CO.', BODY(34), YELLOW)
    text(d, (190, 208), 'HEAVY INDUSTRY DIVISION', MONO(22), (200, 190, 170))
    text(d, (80, 280), ship_name.upper(), TITLE(118), YELLOW, shadow=(0, 0, 0))
    text(d, (84, 410), tagline.upper(), BODY(32), CREAM)
    # Etiqueta de conteiner
    d.rectangle([80, 480, 600, 760], fill=(232, 222, 196))
    d.rectangle([80, 480, 600, 520], fill=RUST)
    text(d, (96, 500), 'CARGO MANIFEST · MHC-07', MONO(24), CREAM, anchor='lm')
    kv(d, 100, 540, specs, 480, INK, RUST, (160, 150, 130))
    barcode(d, 100, 722, 300, 26)
    stamp(img, 1420, 690, 'HEAVY DUTY', RED, -8)
    d = ImageDraw.Draw(img)
    text(d, (1000, 150), 'BUY YOURS NOW!', TITLE(70), CREAM, anchor='mm', shadow=(0, 0, 0))
    out = aged(img, seed, warmth=0.04)
    out.save(os.path.join(OUT, file))
    return out


def magna_vertical(file, ship_render, ship_name, seed=62):
    img = Image.new('RGBA', (VW, VH))
    steel(img, seed)
    d = ImageDraw.Draw(img)
    hazard(d, 0, 0, VW, 80)
    hazard(d, 0, VH - 80, VW, VH)
    img.alpha_composite(logo('magna', 130), (VW // 2 - 65, 120))
    d = ImageDraw.Draw(img)
    text(d, (VW // 2, 300), 'MAGNA HAULING CO.', BODY(40), YELLOW, anchor='mm')
    text(d, (VW // 2, 420), 'MOVE MORE.', TITLE(100), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 520), 'EARN MORE.', TITLE(100), YELLOW, anchor='mm', shadow=(0, 0, 0))
    ship = fit(render(ship_render), 820, 520)
    glow_paste(img, ship, (VW // 2 - ship.width // 2, 870 - ship.height // 2), color=(255, 150, 60), blur=26, strength=0.35)
    d = ImageDraw.Draw(img)
    d.rectangle([90, 1180, VW - 90, 1420], fill=(232, 222, 196))
    d.rectangle([90, 1180, VW - 90, 1224], fill=RUST)
    text(d, (VW // 2, 1202), 'THE NEW ' + ship_name.upper(), MONO(28), CREAM, anchor='mm')
    text(d, (VW // 2, 1290), 'BUY YOURS NOW!', TITLE(64), INK, anchor='mm')
    barcode(d, 260, 1350, 380, 40)
    out = aged(img, seed, warmth=0.04)
    out.save(os.path.join(OUT, file))
    return out


# ---------------------------------------------------------------- ATLAS (seguranca)

OLIVE, GRAPH = (58, 66, 48), (34, 36, 38)


def atlas_ship(file, ship_render, ship_name, tagline, specs, seed=71):
    img = Image.new('RGBA', (W, H), GRAPH + (255,))
    d = ImageDraw.Draw(img)
    d.polygon([(0, 0), (760, 0), (560, H), (0, H)], fill=OLIVE)
    grid(img, (160, 170, 140), 60, alpha=18)
    reticle(img, 1100, 460, 330)
    ship = fit(render(ship_render), 920, 520)
    glow_paste(img, ship, (1100 - ship.width // 2, 460 - ship.height // 2), color=(255, 120, 80), blur=24, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('atlas', 96), (60, 50))
    text(d, (170, 64), 'ATLAS UNIVERSAL', BODY(36), CREAM)
    text(d, (170, 108), 'SECURITY & ESCORT DIVISION', MONO(24), (200, 210, 170))
    chevrons(d, 60, 200, 4, 60, RED)
    text(d, (60, 280), ship_name.upper(), TITLE(130), CREAM, shadow=(0, 0, 0))
    text(d, (64, 420), tagline.upper(), BODY(32), (220, 210, 170))
    d.rectangle([60, 480, 470, 720], outline=(200, 210, 170), width=3)
    text(d, (76, 494), 'THREAT RESPONSE PROFILE', MONO(22), RED)
    kv(d, 76, 532, specs, 378, CREAM, YELLOW, (110, 120, 100))
    d.rectangle([0, H - 130, W, H], fill=(20, 20, 22))
    for i in range(0, W, 44):
        d.polygon([(i, H - 130), (i + 22, H - 130), (i + 22 - 14, H - 116), (i - 14, H - 116)], fill=RED)
    text(d, (60, H - 58), 'PROTECT WHAT YOU CARRY.', TITLE(60), CREAM, anchor='lm')
    text(d, (W - 60, H - 58), 'BUY YOURS NOW!', TITLE(60), YELLOW, anchor='rm')
    out = aged(img, seed)
    frame(out, (200, 210, 170))
    out.save(os.path.join(OUT, file))
    return out


def atlas_vertical(file, ship_render, ship_name, seed=72):
    img = Image.new('RGBA', (VW, VH), GRAPH + (255,))
    d = ImageDraw.Draw(img)
    d.polygon([(0, 0), (VW, 0), (VW, 520), (0, 680)], fill=OLIVE)
    reticle(img, VW // 2, 880, 300)
    ship = fit(render(ship_render), 800, 500)
    glow_paste(img, ship, (VW // 2 - ship.width // 2, 880 - ship.height // 2), color=(255, 120, 80), blur=24, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('atlas', 120), (VW // 2 - 60, 50))
    text(d, (VW // 2, 205), 'ATLAS UNIVERSAL · SECURITY', MONO(28), (200, 210, 170), anchor='mm')
    chevrons(d, VW // 2 - 110, 250, 4, 50, RED)
    text(d, (VW // 2, 390), 'PROTECT', TITLE(110), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 500), 'WHAT YOU CARRY', TITLE(64), YELLOW, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 1220), 'THE NEW ' + ship_name.upper(), BODY(46), CREAM, anchor='mm')
    d.rectangle([0, VH - 240, VW, VH], fill=(20, 20, 22))
    text(d, (VW // 2, VH - 140), 'BUY YOURS NOW!', TITLE(80), YELLOW, anchor='mm')
    out = aged(img, seed)
    frame(out, (200, 210, 170))
    out.save(os.path.join(OUT, file))
    return out


# ---------------------------------------------------------------- FEDERACAO (sobria)

FED_NAVY, FED_GOLD, FED_CREAM = (22, 30, 52), (190, 160, 96), (232, 226, 210)


def fed_seal(img, cx, cy, r):
    d = ImageDraw.Draw(img)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=FED_GOLD, width=4)
    d.ellipse([cx - r + 14, cy - r + 14, cx + r - 14, cy + r - 14], outline=FED_GOLD, width=1)
    for a in range(0, 360, 30):
        star(img, cx + (r - 7) * math.cos(math.radians(a)), cy + (r - 7) * math.sin(math.radians(a)), 6, FED_GOLD)
    size = int(r * 1.15)
    img.alpha_composite(logo('federation', size, color=FED_CREAM), (cx - size // 2, cy - size // 2))


def fed_notice(file, headline, sub, body_lines, footer, seed=81, vertical=False, picture=None):
    w, h = (VW, VH) if vertical else (W, H)
    img = Image.new('RGBA', (w, h), FED_NAVY + (255,))
    d = ImageDraw.Draw(img)
    d.rectangle([28, 28, w - 28, h - 28], outline=FED_GOLD, width=2)
    d.rectangle([40, 40, w - 40, h - 40], outline=FED_GOLD, width=1)
    if vertical:
        fed_seal(img, w // 2, 300, 170)
        d = ImageDraw.Draw(img)
        text(d, (w // 2, 520), 'FEDERATION OF TAU CETI', MONO(30), FED_GOLD, anchor='mm')
        fine_rules(d, 560, w, FED_GOLD, 120)
        y = 680
        for line in headline:
            text(d, (w // 2, y), line, TITLE(82), FED_CREAM, anchor='mm')
            y += 96
        text(d, (w // 2, y + 10), sub, BODY(40), FED_GOLD, anchor='mm')
        y += 120
        if picture:
            pic = fit(render(picture), 560, 300)
            glow_paste(img, pic, (w // 2 - pic.width // 2, y), color=(120, 180, 230), blur=26, strength=0.35)
            d = ImageDraw.Draw(img)
            y += pic.height + 40
        for line in body_lines:
            text(d, (w // 2, y), line, BODY(32), FED_CREAM, anchor='mm')
            y += 50
        fine_rules(d, h - 190, w, FED_GOLD, 120)
        text(d, (w // 2, h - 130), footer, MONO(26), FED_GOLD, anchor='mm')
    else:
        fed_seal(img, 290, h // 2 - 20, 190)
        d = ImageDraw.Draw(img)
        x = 560
        text(d, (x, 120), 'FEDERATION OF TAU CETI  ·  OFFICIAL NOTICE', MONO(28), FED_GOLD)
        fine_rules(d, 170, w, FED_GOLD, x)
        y = 220
        for line in headline:
            text(d, (x, y), line, TITLE(86), FED_CREAM)
            y += 100
        text(d, (x, y + 6), sub, BODY(40), FED_GOLD)
        y += 90
        if picture:
            pic = fit(render(picture), 520, 300)
            glow_paste(img, pic, (w - 80 - pic.width, h - 120 - pic.height), color=(120, 180, 230), blur=26, strength=0.35)
            d = ImageDraw.Draw(img)
        for line in body_lines:
            text(d, (x, y), line, BODY(30), FED_CREAM)
            y += 46
        fine_rules(d, h - 110, w, FED_GOLD, x)
        text(d, (x, h - 80), footer, MONO(24), FED_GOLD)
    out = aged(img, seed)
    out.save(os.path.join(OUT, file))
    return out


# ---------------------------------------------------------------- placas


def plate(file, corp, name, motto, style):
    w, h = 1600, 360
    img = Image.new('RGBA', (w, h), (18, 22, 30, 255))
    d = ImageDraw.Draw(img)
    if style == 'nova':
        img2 = nova_base(w, h, 9)
        img.alpha_composite(img2)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([20, 20, w - 20, h - 20], radius=30, outline=NOVA_CY, width=4)
        img.alpha_composite(logo('nova', 250), (50, 55))
        d = ImageDraw.Draw(img)
        text(d, (340, 100), name.upper(), TITLE(96), CREAM)
        text(d, (346, 225), motto.upper(), MONO(34), NOVA_CY)
    elif style == 'magna':
        steel(img, 4)
        d = ImageDraw.Draw(img)
        hazard(d, 0, 0, w, 36)
        hazard(d, 0, h - 36, w, h)
        rivets(d, 60, 70, w - 60, h - 70, step=120)
        img.alpha_composite(logo('magna', 220), (70, 70))
        d = ImageDraw.Draw(img)
        text(d, (340, 105), name.upper(), TITLE(92), YELLOW, shadow=(0, 0, 0))
        text(d, (346, 222), motto.upper(), MONO(34), CREAM)
    elif style == 'atlas':
        d.rectangle([0, 0, w, h], fill=GRAPH)
        d.polygon([(0, 0), (520, 0), (420, h), (0, h)], fill=OLIVE)
        img.alpha_composite(logo('atlas', 240), (70, 60))
        d = ImageDraw.Draw(img)
        chevrons(d, w - 330, 120, 4, 120, RED)
        text(d, (430, 100), name.upper(), TITLE(96), CREAM, shadow=(0, 0, 0))
        text(d, (436, 225), motto.upper(), MONO(34), (210, 215, 180))
    else:
        d.rectangle([0, 0, w, h], fill=FED_NAVY)
        d.rectangle([18, 18, w - 18, h - 18], outline=FED_GOLD, width=2)
        fed_seal(img, 190, h // 2, 140)
        d = ImageDraw.Draw(img)
        text(d, (380, 110), name.upper(), TITLE(92), FED_CREAM)
        text(d, (386, 225), motto.upper(), MONO(34), FED_GOLD)
    out = aged(img, hash(corp) % 100)
    out.save(os.path.join(OUT, file))
    return out


def main():
    hz = [
        nova_ship('style_nova_pioneer.png', 'pioneer', 'Pioneer', 'The explorer that started it all',
                  [('CLASS', 'SCOUT'), ('SENSOR RANGE', '5 KM'), ('HARDPOINTS', '4'), ('CARGO', '60 T')]),
        nova_station('style_nova_apollo.png', 'apollo', 'Apollo Outpost', ['Fuel & repairs', 'Ice and water market', 'Survey contracts']),
        magna_ship('style_magna_cargox.png', 'cargox_t2', 'Cargox T2', 'Move more. Earn more.',
                   [('CLASS', 'CARGO'), ('HOLD', '750 T'), ('DOCK', 'M'), ('PRICE', '98 000 CR')]),
        atlas_ship('style_atlas_striker.png', 'SM_Ship_Fighter_Heavy_01', 'Striker', 'Built to keep convoys alive',
                   [('CLASS', 'ASSAULT'), ('HARDPOINTS', '5'), ('SHIELD', 'HEAVY'), ('DOCK', 'P')]),
        fed_notice('style_fed_safety.png', ['ENSURING YOUR', 'SAFETY IN TAU CETI'], 'Patrols · Armistice zones · Kill permits',
                   ['The Federation keeps the peace in every controlled sector.', 'Report hostile activity on channel 7.'],
                   'MINISTRY OF ORDER  ·  BULLETIN 112'),
        fed_notice('style_fed_jumpnet.png', ['THE JUMP NETWORK', 'IS NOW ONLINE'], 'New-generation rings in all sectors',
                   ['Toll: P 150 cr · M 300 cr · G 600 cr', 'Keep arms locked in the approach corridor.'],
                   'MINISTRY OF TRANSIT  ·  BULLETIN 118', picture='warpgate'),
        fed_notice('style_fed_contraband.png', ['CONTRABAND IS', 'A CRIME'], 'Smoosh trafficking will be prosecuted',
                   ['Patrols scan cargo within 1.5 km.', 'Seizure and fines apply. Report traffickers on channel 7.'],
                   'MINISTRY OF ORDER  ·  BULLETIN 121'),
    ]
    vt = [
        nova_vertical('style_v_nova.png', 'pioneer', 'Pioneer'),
        magna_vertical('style_v_magna.png', 'cargox_t1', 'Cargox T1'),
        atlas_vertical('style_v_atlas.png', 'SM_Ship_Fighter_Heavy_01', 'Striker'),
        fed_notice('style_v_fed.png', ['ENSURING', 'YOUR SAFETY'], 'in Tau Ceti',
                   ['Patrols · Armistice zones', 'Kill permits · Jump network'], 'MINISTRY OF ORDER', vertical=True),
        fed_notice('style_v_fed_gate.png', ['TRAVEL FAR.', 'TRAVEL SAFE.'], 'The Jump Network',
                   ['Toll from 150 cr', 'Keep arms locked'], 'MINISTRY OF TRANSIT', vertical=True, picture='warpgate'),
    ]
    pl = [
        plate('style_plate_nova.png', 'nova', 'Nova Biotechnology', 'Life science for the frontier', 'nova'),
        plate('style_plate_magna.png', 'magna', 'Magna Hauling Co.', 'Heavy loads. Light prices.', 'magna'),
        plate('style_plate_atlas.png', 'atlas', 'Atlas Universal', 'Your security is our business', 'atlas'),
        plate('style_plate_fed.png', 'federation', 'Federation of Tau Ceti', 'Order · Safety · Progress', 'fed'),
    ]
    tw, th = 800, 450
    sheet = Image.new('RGB', (tw * 2, th * 4), (30, 30, 34))
    for i, a in enumerate(hz):
        sheet.paste(a.convert('RGB').resize((tw, th)), ((i % 2) * tw, (i // 2) * th))
    sheet.save(os.path.join(OUT, 'styles_sheet.png'))
    vs = Image.new('RGB', (360 * 5, 640), (30, 30, 34))
    for i, v in enumerate(vt):
        vs.paste(v.convert('RGB').resize((360, 640)), (i * 360, 0))
    vs.save(os.path.join(OUT, 'styles_vertical_sheet.png'))
    ps = Image.new('RGB', (800 * 2, 180 * 2), (30, 30, 34))
    for i, p in enumerate(pl):
        ps.paste(p.convert('RGB').resize((800, 180)), ((i % 2) * 800, (i // 2) * 180))
    ps.save(os.path.join(OUT, 'styles_plates_sheet.png'))
    print('ok')


if __name__ == '__main__':
    main()

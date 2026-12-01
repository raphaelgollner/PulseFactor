# Paineis pequenos de parede (pedido do autor, 2026-11-28): horizontais (16:9) e verticais (9:16) para povoar as
# estacoes. Menos texto e letras maiores que os anuncios grandes, porque a tela e pequena (3 a 6 m).
#   Corporacoes e Federacao · comida e bebida · motivacionais para cargueiros · compra e venda de minerio ·
#   terminais animados (texto subindo, graficos, informacoes do sistema; varios quadros por tela).
#   python Docs/Art/small_ads.py   ->  Docs/Art/Ads/small/*.png e as folhas small_sheet_*.png (mockup)
import math, os, random
from PIL import Image, ImageDraw, ImageFilter
import make_ads as M
from make_ads import CREAM, YELLOW, ORANGE, RED, INK, TITLE, BODY, MONO, logo, fit, glow_paste, text, aged, stripes_h, grid, render, OUT
import ad_styles as S
from ad_styles import NOVA_BG, NOVA_CY, OLIVE, GRAPH, FED_NAVY, FED_GOLD, FED_CREAM

W, H = 1280, 720
VW, VH = 720, 1280
SMALL = os.path.join(OUT, 'small')
os.makedirs(SMALL, exist_ok=True)

AMBER, AMBER_DIM, AMBER_BG = (255, 179, 71), (150, 96, 34), (12, 8, 3)


def save(img, name, age=True, seed=1):
    out = aged(img, seed) if age else img
    out.save(os.path.join(SMALL, name + '.png'))
    return out


def canvas(vertical, color):
    w, h = (VW, VH) if vertical else (W, H)
    img = Image.new('RGBA', (w, h), color + (255,))
    return img, ImageDraw.Draw(img), w, h


# ---------------------------------------------------------------- corporacoes e Federacao

def corp_nova(v):
    img, d, w, h = canvas(v, NOVA_BG)
    S.starchart(img, 21)
    S.orbits(img, w // 2, h // 2 if v else h // 2, [h * 0.28, h * 0.42] if not v else [w * 0.32, w * 0.48])
    d = ImageDraw.Draw(img)
    size = 300 if v else 280
    img.alpha_composite(logo('nova', size), (w // 2 - size // 2, 170 if v else 90))
    d = ImageDraw.Draw(img)
    y = 560 if v else 420
    text(d, (w // 2, y), 'NOVA', TITLE(130 if v else 120), CREAM, anchor='mm')
    text(d, (w // 2, y + (130 if v else 110)), 'BIOTECHNOLOGY', MONO(52), NOVA_CY, anchor='mm')
    text(d, (w // 2, h - (150 if v else 70)), 'LIFE SCIENCE FOR THE FRONTIER', MONO(30 if v else 34), CREAM, anchor='mm')
    return save(img, f'small_corp_nova_{"v" if v else "h"}', seed=21)


def corp_magna(v):
    img, d, w, h = canvas(v, (90, 94, 98))
    S.steel(img, 22)
    d = ImageDraw.Draw(img)
    S.hazard(d, 0, 0, w, 44)
    S.hazard(d, 0, h - 44, w, h)
    size = 300 if v else 260
    img.alpha_composite(logo('magna', size), (w // 2 - size // 2, 140 if v else 80))
    d = ImageDraw.Draw(img)
    if v:
        for i, line in enumerate(['HEAVY', 'LOADS.', 'LIGHT', 'PRICES.']):
            text(d, (w // 2, 560 + i * 120), line, TITLE(120), YELLOW if i < 2 else CREAM, anchor='mm', shadow=(0, 0, 0))
    else:
        text(d, (w // 2, 420), 'HEAVY LOADS.', TITLE(110), YELLOW, anchor='mm', shadow=(0, 0, 0))
        text(d, (w // 2, 540), 'LIGHT PRICES.', TITLE(110), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (w // 2, h - 90), 'MAGNA HAULING CO.', MONO(40), CREAM, anchor='mm')
    return save(img, f'small_corp_magna_{"v" if v else "h"}', seed=22)


def corp_atlas(v):
    img, d, w, h = canvas(v, GRAPH)
    if v:
        d.polygon([(0, 0), (w, 0), (w, 520), (0, 620)], fill=OLIVE)
    else:
        d.polygon([(0, 0), (520, 0), (420, h), (0, h)], fill=OLIVE)
    S.reticle(img, w - 220 if not v else w // 2, h // 2 + (180 if v else 0), 160)
    d = ImageDraw.Draw(img)
    size = 280 if v else 300
    img.alpha_composite(logo('atlas', size), ((w - size) // 2, 120) if v else (70, (h - size) // 2))
    d = ImageDraw.Draw(img)
    if v:
        for i, line in enumerate(['YOUR', 'SECURITY', 'IS OUR', 'BUSINESS']):
            text(d, (w // 2, 720 + i * 110), line, TITLE(100), CREAM if i % 2 == 0 else (210, 215, 180), anchor='mm', shadow=(0, 0, 0))
        S.chevrons(d, w // 2 - 160, h - 130, 4, 80, RED)
    else:
        text(d, (470, 200), 'YOUR SECURITY', TITLE(96), CREAM, shadow=(0, 0, 0))
        text(d, (470, 320), 'IS OUR BUSINESS', TITLE(96), (210, 215, 180), shadow=(0, 0, 0))
        S.chevrons(d, 480, 500, 4, 90, RED)
        text(d, (480, 620), 'ATLAS UNIVERSAL', MONO(40), CREAM)
    return save(img, f'small_corp_atlas_{"v" if v else "h"}', seed=23)


def corp_fed(v):
    img, d, w, h = canvas(v, FED_NAVY)
    d.rectangle([24, 24, w - 24, h - 24], outline=FED_GOLD, width=3)
    d.rectangle([36, 36, w - 36, h - 36], outline=FED_GOLD, width=1)
    if v:
        S.fed_seal(img, w // 2, 330, 210)
        d = ImageDraw.Draw(img)
        for i, line in enumerate(['ORDER', 'SAFETY', 'PROGRESS']):
            text(d, (w // 2, 680 + i * 140), line, TITLE(116), FED_CREAM, anchor='mm')
        text(d, (w // 2, h - 120), 'FEDERATION OF TAU CETI', MONO(34), FED_GOLD, anchor='mm')
    else:
        S.fed_seal(img, 260, h // 2, 190)
        d = ImageDraw.Draw(img)
        text(d, (520, 170), 'ORDER', TITLE(110), FED_CREAM)
        text(d, (520, 300), 'SAFETY', TITLE(110), FED_CREAM)
        text(d, (520, 430), 'PROGRESS', TITLE(110), FED_CREAM)
        text(d, (520, 600), 'FEDERATION OF TAU CETI', MONO(36), FED_GOLD)
    return save(img, f'small_corp_fed_{"v" if v else "h"}', seed=24)


# ---------------------------------------------------------------- comida e bebida

def can(img, cx, cy, s, body=(200, 40, 36), band=CREAM):
    """Lata retro de refrigerante (desenhada)."""
    d = ImageDraw.Draw(img)
    w2, hh = int(s * 0.42), int(s)
    d.rounded_rectangle([cx - w2, cy - hh, cx + w2, cy + hh], radius=int(s * 0.12), fill=body, outline=INK, width=6)
    d.rectangle([cx - w2 + 6, cy - int(s * 0.25), cx + w2 - 6, cy + int(s * 0.25)], fill=band)
    d.ellipse([cx - w2, cy - hh - 18, cx + w2, cy - hh + 22], fill=(190, 190, 196), outline=INK, width=5)
    text(d, (cx, cy), 'ORBIT', TITLE(int(s * 0.24)), body, anchor='mm')
    for i in range(5):                                         # bolhas
        r = 10 + i * 4
        x, y = cx + w2 + 40 + (i % 2) * 30, cy - hh + i * 70
        d.ellipse([x - r, y - r, x + r, y + r], outline=CREAM, width=4)


def food_cola(v):
    img, d, w, h = canvas(v, (120, 18, 22))
    M.sunburst(img, w // 2, h // 2 if v else h // 2, 24, (255, 120, 90), alpha=50)
    if v:
        can(img, w // 2, 520, 300)
        d = ImageDraw.Draw(img)
        text(d, (w // 2, 960), 'ORBIT COLA', TITLE(108), CREAM, anchor='mm', shadow=(40, 0, 0))
        text(d, (w // 2, 1070), 'ZERO-G FIZZ!', TITLE(70), YELLOW, anchor='mm', shadow=(40, 0, 0))
        text(d, (w // 2, 1170), 'ONLY 3 CR', MONO(46), CREAM, anchor='mm')
    else:
        can(img, 320, h // 2 + 20, 260)
        d = ImageDraw.Draw(img)
        text(d, (600, 180), 'ORBIT COLA', TITLE(100), CREAM, shadow=(40, 0, 0))
        text(d, (624, 330), 'ZERO-G FIZZ!', TITLE(84), YELLOW, shadow=(40, 0, 0))
        text(d, (628, 470), 'Ice-cold at every dock', BODY(46), CREAM)
        text(d, (628, 560), 'ONLY 3 CR', MONO(56), YELLOW)
    return save(img, f'small_food_cola_{"v" if v else "h"}', seed=31, age=True)


def bowl(img, cx, cy, s):
    d = ImageDraw.Draw(img)
    for i in range(3):                                          # vapor
        x = cx - s * 0.4 + i * s * 0.4
        pts = [(x + math.sin(t / 6) * 18, cy - s * 0.55 - t * 6) for t in range(30)]
        d.line(pts, fill=CREAM, width=8, joint='curve')
    d.pieslice([cx - s, cy - s * 0.7, cx + s, cy + s * 1.1], 0, 180, fill=ORANGE, outline=INK, width=8)
    d.rectangle([cx - s, cy + s * 0.18, cx + s, cy + s * 0.22], fill=INK)
    for i in range(7):                                          # macarrao
        y = cy + s * 0.2 - 10 - (i % 3) * 8
        d.arc([cx - s * 0.9 + i * s * 0.25, y - 30, cx - s * 0.6 + i * s * 0.25, y + 10], 180, 360, fill=YELLOW, width=7)
    d.line([(cx + s * 0.2, cy - s * 0.9), (cx + s * 1.1, cy + s * 0.1)], fill=(120, 80, 40), width=12)   # hashis
    d.line([(cx + s * 0.4, cy - s * 0.95), (cx + s * 1.2, cy - s * 0.05)], fill=(120, 80, 40), width=12)


def food_noodles(v):
    img, d, w, h = canvas(v, (24, 20, 18))
    grid(img, ORANGE, step=60, alpha=30)
    d = ImageDraw.Draw(img)
    if v:
        bowl(img, w // 2, 460, 210)
        d = ImageDraw.Draw(img)
        text(d, (w // 2, 820), 'VOID', TITLE(130), ORANGE, anchor='mm')
        text(d, (w // 2, 950), 'NOODLES', TITLE(120), CREAM, anchor='mm')
        text(d, (w // 2, 1080), 'HOT IN 90 SECONDS', MONO(40), YELLOW, anchor='mm')
        text(d, (w // 2, 1160), '4 CR', TITLE(60), CREAM, anchor='mm')
    else:
        bowl(img, 330, h // 2 + 60, 200)
        d = ImageDraw.Draw(img)
        text(d, (600, 150), 'VOID NOODLES', TITLE(92), ORANGE)
        text(d, (644, 290), 'Hot in 90 seconds.', BODY(54), CREAM)
        text(d, (644, 370), 'Spicy · Miso · Synth-beef', BODY(42), (200, 190, 170))
        stripes_h(d, 644, 470, 520, h=12, gap=6)
        text(d, (644, 580), '4 CR', TITLE(80), YELLOW)
    return save(img, f'small_food_noodles_{"v" if v else "h"}', seed=32)


def food_coffee(v):
    img, d, w, h = canvas(v, (36, 22, 16))
    d.ellipse([w // 2 - 260, (h // 2 - 420) if v else 60, w // 2 + 260, (h // 2 + 100) if v else 580], fill=(10, 6, 4))  # buraco negro
    for r in range(270, 380, 12):
        cy = (h // 2 - 160) if v else 320
        d.ellipse([w // 2 - r, cy - r * 0.35, w // 2 + r, cy + r * 0.35], outline=(ORANGE if r % 24 else YELLOW), width=3)
    cy = (h // 2 - 160) if v else 320
    d.rounded_rectangle([w // 2 - 90, cy - 60, w // 2 + 90, cy + 120], radius=18, fill=CREAM, outline=INK, width=6)  # caneca
    d.arc([w // 2 + 60, cy - 20, w // 2 + 150, cy + 80], 270, 90, fill=CREAM, width=18)
    if v:
        text(d, (w // 2, 900), 'BLACK HOLE', TITLE(100), CREAM, anchor='mm')
        text(d, (w // 2, 1010), 'COFFEE', TITLE(120), ORANGE, anchor='mm')
        text(d, (w // 2, 1130), 'STRONGER THAN GRAVITY', MONO(36), YELLOW, anchor='mm')
    else:
        text(d, (w // 2, 600), 'BLACK HOLE COFFEE', TITLE(92), CREAM, anchor='mm')
        text(d, (w // 2, 680), 'STRONGER THAN GRAVITY', MONO(40), YELLOW, anchor='mm')
    return save(img, f'small_food_coffee_{"v" if v else "h"}', seed=33)


# ---------------------------------------------------------------- motivacionais para cargueiros

def container(d, x, y, w, h, color):
    d.rectangle([x, y, x + w, y + h], fill=color, outline=INK, width=6)
    for i in range(1, 8):
        xx = x + i * w // 8
        d.line([(xx, y + 10), (xx, y + h - 10)], fill=tuple(max(0, c - 40) for c in color), width=6)
    S.barcode(d, x + 20, y + 20, 140, 40)


def hauler_tons(v):
    img, d, w, h = canvas(v, (30, 34, 38))
    S.steel(img, 41, base=(56, 60, 64))
    d = ImageDraw.Draw(img)
    if v:
        container(d, 90, 140, 540, 220, ORANGE)
        container(d, 90, 380, 540, 220, YELLOW)
        for i, line in enumerate(['EVERY', 'TON', 'COUNTS.']):
            text(d, (w // 2, 740 + i * 130), line, TITLE(130), CREAM if i != 1 else YELLOW, anchor='mm', shadow=(0, 0, 0))
        text(d, (w // 2, h - 120), 'HAULERS KEEP TAU CETI ALIVE', MONO(32), CREAM, anchor='mm')
    else:
        container(d, 70, 120, 460, 200, ORANGE)
        container(d, 70, 340, 460, 200, YELLOW)
        text(d, (590, 160), 'EVERY TON', TITLE(120), CREAM, shadow=(0, 0, 0))
        text(d, (590, 300), 'COUNTS.', TITLE(120), YELLOW, shadow=(0, 0, 0))
        text(d, (596, 460), 'Haulers keep Tau Ceti alive.', BODY(46), CREAM)
        text(d, (596, 560), 'THANK YOU, PILOT.', MONO(44), ORANGE)
    S.hazard(d, 0, h - 30, w, h)
    return save(img, f'small_hauler_tons_{"v" if v else "h"}', seed=41)


def hauler_sleep(v):
    img, d, w, h = canvas(v, (14, 18, 30))
    S.starchart(img, 42, color=(150, 150, 200))
    d = ImageDraw.Draw(img)
    moon_c = (w // 2, 330) if v else (260, h // 2)
    d.ellipse([moon_c[0] - 150, moon_c[1] - 150, moon_c[0] + 150, moon_c[1] + 150], fill=CREAM)
    d.ellipse([moon_c[0] - 90, moon_c[1] - 190, moon_c[0] + 210, moon_c[1] + 110], fill=(14, 18, 30))
    text(d, (moon_c[0] + 60, moon_c[1] - 40), 'z', TITLE(80), YELLOW, anchor='mm')
    text(d, (moon_c[0] + 110, moon_c[1] - 110), 'z', TITLE(60), YELLOW, anchor='mm')
    if v:
        for i, line in enumerate(['SLEEP IS', 'FOR', 'STATIONS.']):
            text(d, (w // 2, 680 + i * 120), line, TITLE(112), CREAM if i != 1 else ORANGE, anchor='mm')
        text(d, (w // 2, 1080), 'Keep hauling, pilot.', BODY(46), YELLOW, anchor='mm')
        text(d, (w // 2, h - 110), 'MAGNA HAULING CO.', MONO(30), CREAM, anchor='mm')
    else:
        text(d, (520, 190), 'SLEEP IS FOR', TITLE(100), CREAM)
        text(d, (520, 310), 'STATIONS.', TITLE(120), ORANGE)
        text(d, (526, 470), 'Keep hauling, pilot.', BODY(52), YELLOW)
        text(d, (526, 580), 'MAGNA HAULING CO.', MONO(36), CREAM)
    return save(img, f'small_hauler_sleep_{"v" if v else "h"}', seed=42)


def hauler_safe(v):
    img, d, w, h = canvas(v, (40, 30, 20))
    S.hazard(d, 0, 0, w, 50)
    if v:
        S.chevrons(d, w // 2 - 200, 220, 4, 100, YELLOW)
        for i, line in enumerate(['SAFE', 'CARGO.', 'HAPPY', 'HOME.']):
            text(d, (w // 2, 470 + i * 140), line, TITLE(130), CREAM if i < 2 else YELLOW, anchor='mm', shadow=(0, 0, 0))
        text(d, (w // 2, 1080), 'Check your clamps.', BODY(44), CREAM, anchor='mm')
        text(d, (w // 2, 1150), 'Lock your arms at the dock.', BODY(36), (220, 200, 160), anchor='mm')
    else:
        S.chevrons(d, 80, 300, 3, 110, YELLOW)
        text(d, (470, 150), 'SAFE CARGO.', TITLE(110), CREAM, shadow=(0, 0, 0))
        text(d, (470, 280), 'HAPPY HOME.', TITLE(110), YELLOW, shadow=(0, 0, 0))
        text(d, (476, 430), 'Check your clamps.', BODY(48), CREAM)
        text(d, (476, 500), 'Lock your arms at the dock.', BODY(40), (220, 200, 160))
    S.hazard(d, 0, h - 50, w, h)
    return save(img, f'small_hauler_safe_{"v" if v else "h"}', seed=43)


# ---------------------------------------------------------------- compra e venda de minerio

ORES = [('IRON', 14, '+2'), ('COPPER', 22, '-1'), ('TITANIUM', 41, '+5'), ('COBALT', 58, '+3'), ('ICE', 9, '0')]


def rock(img, cx, cy, s, color=(120, 110, 100), seed=1):
    rnd = random.Random(seed)
    d = ImageDraw.Draw(img)
    pts = [(cx + math.cos(a) * s * rnd.uniform(0.7, 1.0), cy + math.sin(a) * s * rnd.uniform(0.6, 0.9)) for a in [i * math.tau / 11 for i in range(11)]]
    d.polygon(pts, fill=color, outline=INK)
    for _ in range(9):
        x, y = cx + rnd.uniform(-s * 0.5, s * 0.5), cy + rnd.uniform(-s * 0.4, s * 0.4)
        r = rnd.uniform(s * 0.05, s * 0.12)
        d.ellipse([x - r, y - r, x + r, y + r], fill=rnd.choice([(80, 200, 230), (230, 170, 60), (190, 100, 60)]))


def ore_buy(v):
    img, d, w, h = canvas(v, (22, 24, 26))
    grid(img, YELLOW, step=56, alpha=25)
    d = ImageDraw.Draw(img)
    if v:
        rock(img, w // 2, 300, 200, seed=5)
        d = ImageDraw.Draw(img)
        text(d, (w // 2, 600), 'WE BUY', TITLE(120), YELLOW, anchor='mm', shadow=(0, 0, 0))
        text(d, (w // 2, 720), 'ORE', TITLE(150), CREAM, anchor='mm', shadow=(0, 0, 0))
        y = 840
        for name, price, delta in ORES[:4]:
            text(d, (120, y), name, MONO(44), CREAM)
            text(d, (w - 120, y), f'{price} CR', MONO(44), YELLOW, anchor='ra')
            y += 70
        text(d, (w // 2, h - 90), 'SELL AT THE MARKET TAB', MONO(30), ORANGE, anchor='mm')
    else:
        rock(img, 230, h // 2, 170, seed=5)
        d = ImageDraw.Draw(img)
        text(d, (450, 70), 'WE BUY ORE', TITLE(110), YELLOW, shadow=(0, 0, 0))
        y = 230
        for name, price, delta in ORES:
            text(d, (460, y), name, MONO(48), CREAM)
            text(d, (880, y), f'{price} CR', MONO(48), YELLOW)
            col = (120, 220, 120) if delta.startswith('+') else RED if delta.startswith('-') else (180, 180, 180)
            ax, ay = 1100, y + 26
            if delta.startswith('+'): d.polygon([(ax, ay + 12), (ax + 24, ay + 12), (ax + 12, ay - 10)], fill=col)
            elif delta.startswith('-'): d.polygon([(ax, ay - 10), (ax + 24, ay - 10), (ax + 12, ay + 12)], fill=col)
            else: d.rectangle([ax + 4, ay - 6, ax + 20, ay + 10], fill=col)
            text(d, (1136, y), delta, MONO(42), col)
            y += 82
    return save(img, f'small_ore_buy_{"v" if v else "h"}', seed=51)


def ore_sell(v):
    img, d, w, h = canvas(v, (46, 38, 30))
    S.steel(img, 52, base=(70, 62, 54))
    d = ImageDraw.Draw(img)
    if v:
        for i, (x, y) in enumerate([(200, 300), (470, 360), (330, 520)]):
            rock(img, x, y, 130, seed=10 + i)
        d = ImageDraw.Draw(img)
        for i, line in enumerate(['MINERS:', 'SELL', 'HERE.']):
            text(d, (w // 2, 780 + i * 125), line, TITLE(120), CREAM if i == 0 else YELLOW, anchor='mm', shadow=(0, 0, 0))
        text(d, (w // 2, h - 110), 'BEST PRICES IN THE SECTOR', MONO(32), CREAM, anchor='mm')
    else:
        for i, (x, y) in enumerate([(170, 260), (370, 330), (230, 480)]):
            rock(img, x, y, 120, seed=10 + i)
        d = ImageDraw.Draw(img)
        text(d, (560, 150), 'MINERS:', TITLE(100), CREAM, shadow=(0, 0, 0))
        text(d, (560, 270), 'SELL HERE.', TITLE(120), YELLOW, shadow=(0, 0, 0))
        text(d, (566, 430), 'Best prices in the sector.', BODY(48), CREAM)
        text(d, (566, 520), 'Cash on docking · No questions', MONO(36), ORANGE)
    return save(img, f'small_ore_sell_{"v" if v else "h"}', seed=52)


# ---------------------------------------------------------------- terminais animados (quadros)

LOG = [
    '> DOCK 03 CLEARANCE ......... OK', '> CARGO SCAN P-114 .......... CLEAN', '> FUEL FLOW 2 ................ 98%',
    '> TRAFFIC CTRL: 4 IN / 2 OUT', '> SHIELD GRID ................ NOMINAL', '> RELAY 7 HANDSHAKE ......... OK',
    '> ORE INTAKE: 1 240 T TODAY', '> WARNING: DEBRIS NEAR PAD 2', '> CREW ROTATION B ........... DONE',
    '> MARKET SYNC ................ OK', '> JUMPNET PING 44 MS', '> HULL SENSOR 12 ............ CHECK',
    '> AIRLOCK C CYCLE ............ OK', '> PATROL WING EX-3 DEPARTED', '> COOLANT LOOP ............... 71%',
]


def term_base(w, h, title):
    img = Image.new('RGBA', (w, h), AMBER_BG + (255,))
    d = ImageDraw.Draw(img)
    d.rectangle([14, 14, w - 14, h - 14], outline=AMBER_DIM, width=3)
    d.rectangle([14, 14, w - 14, 70], fill=AMBER_DIM)
    text(d, (34, 42), title, MONO(34), AMBER_BG, anchor='lm')
    return img, d


def phosphor(img):
    glow = img.filter(ImageFilter.GaussianBlur(6))
    out = Image.blend(img, glow, 0.35)
    lines = Image.new('RGBA', img.size, (0, 0, 0, 0))
    ld = ImageDraw.Draw(lines)
    for y in range(0, img.height, 3):
        ld.line([(0, y), (img.width, y)], fill=(0, 0, 0, 50))
    out.alpha_composite(lines)
    return out


def term_log(v, frames=6):
    w, h = (VW, VH) if v else (W, H)
    out = []
    rows = 22 if v else 12
    f = MONO(30 if v else 36)
    for k in range(frames):
        img, d = term_base(w, h, 'STATION LOG  //  LIVE')
        y = 100
        for i in range(rows):
            line = LOG[(k + i) % len(LOG)]
            if v:
                line = line.replace(' ........ ', ' .. ').replace('...........', '..').replace('..........', '..')
            last = i == rows - 1
            shown = line[: int(len(line) * (0.35 + 0.13 * k)) % (len(line) + 1)] if last else line
            col = RED if 'WARNING' in line else AMBER
            text(d, (40, y), shown, f, col)
            if last:                                   # cursor de bloco (a fonte nao tem o glifo)
                cx = 40 + d.textlength(shown, font=f) + 4
                d.rectangle([cx, y + 4, cx + f.size * 0.55, y + f.size], fill=AMBER)
            y += 50 if v else 48
        out.append(phosphor(img))
    for k, im in enumerate(out):
        im.save(os.path.join(SMALL, f'small_term_log_{"v" if v else "h"}_{k}.png'))
    return out


def term_graph(v, frames=6):
    w, h = (VW, VH) if v else (W, H)
    out = []
    rnd = random.Random(7)
    series = [50 + 25 * math.sin(i / 3) + rnd.uniform(-8, 8) for i in range(60)]
    for k in range(frames):
        img, d = term_base(w, h, 'ORE INDEX  //  TAU CETI')
        gx0, gy0, gx1, gy1 = 50, 130, w - 50, (h // 2 if v else int(h * 0.48))
        for i in range(6):
            y = gy0 + i * (gy1 - gy0) // 5
            d.line([(gx0, y), (gx1, y)], fill=AMBER_DIM, width=1)
        pts = []
        n = 30
        for i in range(n):
            val = series[(i + k * 2) % len(series)]
            x = gx0 + i * (gx1 - gx0) / (n - 1)
            y = gy1 - (val / 100) * (gy1 - gy0)
            pts.append((x, y))
        d.line(pts, fill=AMBER, width=5)
        d.ellipse([pts[-1][0] - 10, pts[-1][1] - 10, pts[-1][0] + 10, pts[-1][1] + 10], fill=AMBER)
        # barras por minerio
        by0 = gy1 + 60
        bars = [('FE', 0.4), ('CU', 0.55), ('TI', 0.8), ('CO', 0.65)]
        bw = (gx1 - gx0) // (len(bars) * 2)
        for i, (name, base) in enumerate(bars):
            val = min(1.0, base + 0.08 * math.sin((k + i) * 1.3))
            x = gx0 + i * bw * 2 + bw // 2
            top = h - 120 - int(val * max(40, h - 120 - by0 - 20))
            d.rectangle([x, top, x + bw, h - 120], fill=AMBER if i != 2 else (255, 220, 140))
            text(d, (x + bw // 2, h - 80), name, MONO(34), AMBER, anchor='mm')
        text(d, (gx1, gy0 - 30), f'{series[(n - 1 + k * 2) % len(series)]:.1f}', MONO(40), (255, 220, 140), anchor='ra')
        out.append(phosphor(img))
    for k, im in enumerate(out):
        im.save(os.path.join(SMALL, f'small_term_graph_{"v" if v else "h"}_{k}.png'))
    return out


def term_sys(v, frames=6):
    w, h = (VW, VH) if v else (W, H)
    out = []
    for k in range(frames):
        img, d = term_base(w, h, 'SYSTEM INFO')
        rows = [
            ('SECTOR', 'ASTER'), ('STATION', 'GOLLNER YARD'), ('LOCAL TIME', f'14:{32 + k:02d}:{(k * 7) % 60:02d}'),
            ('DOCKS FREE', f'{3 - k % 2} / 6'), ('TRAFFIC', f'{12 + k} SHIPS'), ('POWER', f'{91 + k % 3}%'),
            ('JUMPNET', 'ONLINE'), ('THREAT', 'LOW'),
        ]
        f, fv = MONO(40 if v else 44), MONO(40 if v else 44)
        y = 110 if v else 110
        for i, (key, val) in enumerate(rows):
            if v:
                text(d, (50, y), key, f, AMBER_DIM)
                text(d, (50, y + 50), val, MONO(56), AMBER)
                y += 130
            else:
                col = i // 4
                text(d, (50 + col * 600, y + (i % 4) * 130), key, f, AMBER_DIM)
                text(d, (50 + col * 600, y + (i % 4) * 130 + 50), val, MONO(54), AMBER)
        # radar no canto
        cx, cy, r = (w - 150, h - 160, 110) if v else (w - 160, h - 150, 100)
        if not v:
            cx, cy = w - 170, 180
        d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=AMBER_DIM, width=3)
        d.ellipse([cx - r // 2, cy - r // 2, cx + r // 2, cy + r // 2], outline=AMBER_DIM, width=2)
        a = k * math.tau / frames
        d.line([(cx, cy), (cx + math.cos(a) * r, cy + math.sin(a) * r)], fill=AMBER, width=4)
        for j in range(4):
            bx, by = cx + math.cos(j * 1.7) * r * 0.6, cy + math.sin(j * 2.3) * r * 0.5
            d.ellipse([bx - 6, by - 6, bx + 6, by + 6], fill=AMBER)
        out.append(phosphor(img))
    for k, im in enumerate(out):
        im.save(os.path.join(SMALL, f'small_term_sys_{"v" if v else "h"}_{k}.png'))
    return out


# ---------------------------------------------------------------- folhas do mockup

def sheet(items, cols, cell, file):
    rows = (len(items) + cols - 1) // cols
    cw, ch = cell
    out = Image.new('RGB', (cols * (cw + 20) + 20, rows * (ch + 20) + 20), (30, 30, 34))
    for i, im in enumerate(items):
        out.paste(im.convert('RGB').resize((cw, ch)), (20 + (i % cols) * (cw + 20), 20 + (i // cols) * (ch + 20)))
    out.save(os.path.join(OUT, file))


def gif(frames, file, ms=450):
    small = [f.convert('RGB').resize((f.width // 2, f.height // 2)) for f in frames]
    small[0].save(os.path.join(OUT, file), save_all=True, append_images=small[1:], duration=ms, loop=0)


def main():
    corp_h = [corp_nova(False), corp_magna(False), corp_atlas(False), corp_fed(False)]
    corp_v = [corp_nova(True), corp_magna(True), corp_atlas(True), corp_fed(True)]
    life_h = [food_cola(False), food_noodles(False), food_coffee(False), hauler_tons(False), hauler_sleep(False), hauler_safe(False), ore_buy(False), ore_sell(False)]
    life_v = [food_cola(True), food_noodles(True), food_coffee(True), hauler_tons(True), hauler_sleep(True), hauler_safe(True), ore_buy(True), ore_sell(True)]
    sheet(corp_h, 2, (640, 360), 'small_sheet_corps_h.png')
    sheet(corp_v, 4, (270, 480), 'small_sheet_corps_v.png')
    sheet(life_h, 2, (640, 360), 'small_sheet_life_h.png')
    sheet(life_v, 4, (270, 480), 'small_sheet_life_v.png')
    th, tv = [term_log(False), term_graph(False), term_sys(False)], [term_log(True), term_graph(True), term_sys(True)]
    sheet([fr for t in th for fr in (t[0], t[3])], 2, (640, 360), 'small_sheet_terminals_h.png')
    sheet([fr for t in tv for fr in (t[0], t[3])], 6, (270, 480), 'small_sheet_terminals_v.png')
    for name, t in zip(('log', 'graph', 'sys'), th):
        gif(t, f'small_term_{name}_h.gif')
    print('ok')


if __name__ == '__main__':
    main()

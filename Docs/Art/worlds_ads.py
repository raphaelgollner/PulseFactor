# Anuncios novos para as molduras do Sci-Fi Worlds (pedido do autor, 2026-11-28): comida e bebida em tamanho grande,
# avisos de seguranca e recrutamento da Federacao, mais um da Nova (medico) e as naves novas (Heavy Duty Daddy da
# Magna, Duval Light da Atlas). Horizontal 1600x900 e vertical 900x1600, no estilo de cada corporacao (ad_styles.py).
# Naves: renders de AdRenders.BuiltShips (Docs/Art/Ads/renders/<prefab em minusculas>.png).
# Nave nova: render (AdRenders.BuiltShips), uma linha em SHIPS abaixo e o nome nos ciclos (AdBoards.Cycles).
#   python Docs/Art/worlds_ads.py   ->  Docs/Art/Ads/life_*.png, style_*.png e a folha worlds_ads_sheet.png
import math, os, random
from PIL import Image, ImageDraw, ImageFilter
import make_ads as M
from make_ads import CREAM, YELLOW, ORANGE, RED, INK, TITLE, BODY, MONO, render, logo, fit, glow_paste, text, aged, frame, badge, stripes_h, grid, OUT
import ad_styles as S
from ad_styles import NOVA_BG, NOVA_CY, OLIVE, GRAPH, FED_NAVY, FED_GOLD, FED_CREAM, RUST

W, H = 1600, 900
VW, VH = 900, 1600
GREEN, NEON = (70, 170, 80), (120, 255, 170)


def save(img, name, seed=1, warmth=0.0, border=None):
    out = aged(img, seed, warmth)
    if border:
        frame(out, border)
    out.save(os.path.join(OUT, name + '.png'))
    return out


def canvas(v, color):
    w, h = (VW, VH) if v else (W, H)
    img = Image.new('RGBA', (w, h), color + (255,))
    return img, ImageDraw.Draw(img), w, h


def lines(d, x, y, items, f, fill, step, anchor='la'):
    for i, s in enumerate(items):
        text(d, (x, y + i * step), s, f, fill, anchor=anchor, shadow=(0, 0, 0))


# ---------------------------------------------------------------- comida e bebida

def burger(img, cx, cy, s):
    d = ImageDraw.Draw(img)
    bun, dark = (222, 150, 70), INK
    d.chord([cx - s, cy - s * 0.95, cx + s, cy + s * 0.15], 180, 360, fill=bun, outline=dark, width=7)          # pao de cima
    rnd = random.Random(4)
    for _ in range(16):                                                                                         # gergelim
        a = rnd.uniform(math.pi * 1.1, math.pi * 1.9)
        r = rnd.uniform(0.25, 0.8)
        x, y = cx + math.cos(a) * s * r, cy - s * 0.4 + math.sin(a) * s * 0.5 * r
        d.ellipse([x - 9, y - 5, x + 9, y + 5], fill=CREAM)
    y = cy - s * 0.38
    pts = [(cx - s * 1.05 + i * s * 0.15, y + (14 if i % 2 else -4)) for i in range(15)]                     # alface
    d.polygon(pts + [(cx + s * 1.05, y + 26), (cx - s * 1.05, y + 26)], fill=GREEN, outline=dark)
    for i in range(6):                                                                                          # queijo
        x0 = cx - s * 0.95 + i * s * 0.33
        d.polygon([(x0, y + 22), (x0 + s * 0.33, y + 22), (x0 + s * 0.17, y + 70)], fill=YELLOW, outline=dark)
    d.rounded_rectangle([cx - s * 0.98, y + 26, cx + s * 0.98, y + 26 + s * 0.32], radius=int(s * 0.14), fill=(96, 50, 30), outline=dark, width=6)   # carne
    y2 = y + 26 + s * 0.32
    d.rounded_rectangle([cx - s * 0.98, y2 + 4, cx + s * 0.98, y2 + 4 + s * 0.28], radius=int(s * 0.14), fill=(80, 40, 24), outline=dark, width=6)
    y3 = y2 + 8 + s * 0.28
    d.rounded_rectangle([cx - s, y3, cx + s, y3 + s * 0.34], radius=int(s * 0.16), fill=bun, outline=dark, width=7)  # pao de baixo


def life_burger(v):
    img, d, w, h = canvas(v, (150, 40, 22))
    M.sunburst(img, w // 2 if v else 420, 560 if v else h // 2, 28, (255, 170, 80), alpha=55)
    d = ImageDraw.Draw(img)
    if v:
        burger(img, w // 2, 600, 290)
        d = ImageDraw.Draw(img)
        lines(d, w // 2, 150, ['NEBULA', 'BURGER'], TITLE(130), CREAM, 130, anchor='mm')
        text(d, (w // 2, 1010), 'DOUBLE SYNTH-BEEF', BODY(56), YELLOW, anchor='mm')
        text(d, (w // 2, 1080), 'TRIPLE CHEESE · REAL BUN', MONO(36), CREAM, anchor='mm')
        badge(img, w // 2, 1290, 150, [('ONLY', 40), ('6 CR', 86)], fill=YELLOW)
        d = ImageDraw.Draw(img)
        stripes_h(d, 0, VH - 90, VW, h=14, gap=6)
    else:
        burger(img, 420, 470, 300)
        d = ImageDraw.Draw(img)
        lines(d, 820, 90, ['NEBULA', 'BURGER'], TITLE(150), CREAM, 150)
        text(d, (830, 430), 'Double synth-beef. Triple cheese.', BODY(46), YELLOW)
        text(d, (830, 500), 'Grilled hot at every food deck.', BODY(40), CREAM)
        badge(img, 1380, 690, 130, [('ONLY', 34), ('6 CR', 76)], fill=YELLOW)
        d = ImageDraw.Draw(img)
        stripes_h(d, 0, H - 80, W, h=14, gap=6)
        text(d, (60, H - 120), 'TASTES LIKE HOME. MOSTLY.', MONO(34), CREAM, anchor='lm')
    return save(img, 'life_v_burger' if v else 'life_burger', 61, 0.03)


def bolt(d, x, y, s, fill):
    d.polygon([(x, y), (x + s * 0.55, y), (x + s * 0.3, y + s * 0.8), (x + s * 0.7, y + s * 0.8), (x - s * 0.05, y + s * 2.0),
               (x + s * 0.15, y + s * 1.05), (x - s * 0.2, y + s * 1.05)], fill=fill)


def volt_can(img, cx, cy, s):
    d = ImageDraw.Draw(img)
    w2, hh = int(s * 0.38), int(s)
    d.rounded_rectangle([cx - w2, cy - hh, cx + w2, cy + hh], radius=int(s * 0.1), fill=(22, 26, 30), outline=NEON, width=6)
    d.ellipse([cx - w2, cy - hh - 16, cx + w2, cy - hh + 20], fill=(170, 176, 180), outline=INK, width=4)
    bolt(d, cx - s * 0.12, cy - s * 0.75, s * 0.55, NEON)
    text(d, (cx, cy + s * 0.55), 'VOLT', TITLE(int(s * 0.26)), NEON, anchor='mm')


def life_volt(v):
    img, d, w, h = canvas(v, (10, 14, 18))
    grid(img, NEON, 50, alpha=22)
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    rnd = random.Random(9)
    for _ in range(9):
        bolt(ld, rnd.randint(0, w), rnd.randint(-100, h), rnd.randint(40, 110), NEON + (60,))
    img.alpha_composite(layer.filter(ImageFilter.GaussianBlur(2)))
    if v:
        can = Image.new('RGBA', img.size, (0, 0, 0, 0))
        volt_can(can, w // 2, 640, 330)
        glow_paste(img, can, (0, 0), color=NEON, blur=26, strength=0.5)
        d = ImageDraw.Draw(img)
        text(d, (w // 2, 140), 'VOLT', TITLE(170), NEON, anchor='mm', shadow=(0, 0, 0))
        text(d, (w // 2, 250), 'PULSE ENERGY DRINK', MONO(40), CREAM, anchor='mm')
        lines(d, w // 2, 1110, ['STAY SHARP', 'ON THE LONG HAUL'], TITLE(76), CREAM, 90, anchor='mm')
        text(d, (w // 2, 1330), '4 CR · ICE-COLD AT THE DOCK', MONO(36), NEON, anchor='mm')
    else:
        can = Image.new('RGBA', img.size, (0, 0, 0, 0))
        volt_can(can, 1260, 450, 330)
        glow_paste(img, can, (0, 0), color=NEON, blur=26, strength=0.5)
        d = ImageDraw.Draw(img)
        text(d, (70, 70), 'VOLT', TITLE(210), NEON, shadow=(0, 0, 0))
        text(d, (80, 300), 'PULSE ENERGY DRINK', MONO(46), CREAM)
        lines(d, 76, 420, ['STAY SHARP ON', 'THE LONG HAUL.'], TITLE(88), CREAM, 100)
        text(d, (80, 680), 'Zero sleep. Zero regrets. Zero sugar.', BODY(40), (200, 230, 210))
        text(d, (80, 770), '4 CR · ICE-COLD AT THE DOCK', MONO(40), NEON)
    return save(img, 'life_v_volt' if v else 'life_volt', 62, border=NEON)


def mug(img, cx, cy, s):
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([cx - s * 0.55, cy - s * 0.7, cx + s * 0.55, cy + s], radius=int(s * 0.1), fill=(232, 160, 40), outline=INK, width=8)
    for i in range(4):
        x = cx - s * 0.35 + i * s * 0.23
        d.line([(x, cy - s * 0.5), (x, cy + s * 0.85)], fill=(250, 200, 90), width=10)
    d.arc([cx + s * 0.35, cy - s * 0.4, cx + s * 1.05, cy + s * 0.6], 270, 90, fill=INK, width=int(s * 0.16))
    rnd = random.Random(2)
    for i in range(7):                                                                    # espuma
        r = s * rnd.uniform(0.18, 0.3)
        x = cx - s * 0.55 + i * s * 0.18
        d.ellipse([x - r, cy - s * 0.78 - r, x + r, cy - s * 0.78 + r], fill=CREAM, outline=INK, width=4)


def life_ale(v):
    img, d, w, h = canvas(v, (44, 16, 14))
    d.ellipse([w // 2 - 420, (200 if v else -260), w // 2 + 420, (1040 if v else 580)], fill=(170, 40, 30))     # ana vermelha
    d.ellipse([w // 2 - 330, (290 if v else -170), w // 2 + 330, (950 if v else 490)], fill=(205, 70, 40))
    if v:
        mug(img, w // 2, 640, 260)
        d = ImageDraw.Draw(img)
        lines(d, w // 2, 1080, ['RED DWARF', 'ALE'], TITLE(130), CREAM, 130, anchor='mm')
        text(d, (w // 2, 1300), 'BREWED IN ORBIT', MONO(44), YELLOW, anchor='mm')
        text(d, (w // 2, 1370), 'BAR ON THE HAB DECK', BODY(40), CREAM, anchor='mm')
    else:
        mug(img, 380, 500, 250)
        d = ImageDraw.Draw(img)
        lines(d, 740, 170, ['RED DWARF', 'ALE'], TITLE(118), CREAM, 130)
        text(d, (770, 500), 'Brewed in orbit since 2190.', BODY(46), YELLOW)
        text(d, (770, 570), 'Cold pints at the hab-deck bar.', BODY(40), CREAM)
        text(d, (770, 680), '5 CR A PINT · PILOTS DRINK AFTER DOCKING', MONO(32), YELLOW)
    return save(img, 'life_v_ale' if v else 'life_ale', 63, 0.05)


# ---------------------------------------------------------------- Federacao: recrutamento e seguranca

def fed_recruit(v):
    S.fed_notice('style_v_fed_recruit.png' if v else 'style_fed_recruit.png',
                 ['JOIN THE', 'FEDERAL PATROL'] if not v else ['JOIN THE', 'PATROL'], 'Protect the lanes of Tau Ceti',
                 ['Pilots wanted in every sector.', 'Ship, fuel and repairs on the Federation.'] if not v else ['Pilots wanted', 'in every sector'],
                 'MINISTRY OF ORDER  ·  RECRUITMENT OFFICE', seed=84, vertical=v, picture='SM_Ship_Fighter_03')


def hazard_frame(d, w, h, t=40):
    S.hazard(d, 0, 0, w, t)
    S.hazard(d, 0, h - t, w, h)


def airlock_icon(img, cx, cy, s):
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([cx - s, cy - s * 1.2, cx + s, cy + s * 1.2], radius=int(s * 0.3), fill=(60, 64, 70), outline=YELLOW, width=10)
    d.rectangle([cx - 6, cy - s * 1.1, cx + 6, cy + s * 1.1], fill=INK)                                       # porta dupla
    d.ellipse([cx - s * 0.45, cy - s * 0.45, cx + s * 0.45, cy + s * 0.45], outline=YELLOW, width=10)        # volante
    for a in range(0, 360, 60):
        d.line([(cx, cy), (cx + s * 0.45 * math.cos(math.radians(a)), cy + s * 0.45 * math.sin(math.radians(a)))], fill=YELLOW, width=8)


def fed_airlock(v):
    img, d, w, h = canvas(v, (30, 30, 34))
    hazard_frame(d, w, h)
    steps = ['1  HELMET SEALED, GREEN LIGHT', '2  TETHER CLIPPED', '3  OUTER DOOR LAST']
    if v:
        airlock_icon(img, w // 2, 470, 210)
        d = ImageDraw.Draw(img)
        text(d, (w // 2, 130), 'SAFETY NOTICE', MONO(40), YELLOW, anchor='mm')
        lines(d, w // 2, 800, ['CHECK', 'YOUR SEAL'], TITLE(110), CREAM, 115, anchor='mm')
        text(d, (w // 2, 1010), 'before opening any airlock', BODY(42), YELLOW, anchor='mm')
        for i, s in enumerate(steps):
            d.rounded_rectangle([90, 1090 + i * 110, w - 90, 1180 + i * 110], radius=10, outline=YELLOW, width=3, fill=(44, 44, 50))
            text(d, (120, 1135 + i * 110), s, MONO(32), CREAM, anchor='lm')
        text(d, (w // 2, h - 90), 'FEDERATION OF TAU CETI · MINISTRY OF ORDER', MONO(24), FED_GOLD, anchor='mm')
    else:
        airlock_icon(img, 300, h // 2, 200)
        d = ImageDraw.Draw(img)
        text(d, (600, 90), 'SAFETY NOTICE  ·  BULLETIN 131', MONO(34), YELLOW)
        lines(d, 600, 160, ['CHECK YOUR SEAL'], TITLE(94), CREAM, 100)
        text(d, (606, 290), 'before opening any airlock.', BODY(46), YELLOW)
        for i, s in enumerate(steps):
            d.rounded_rectangle([600, 380 + i * 100, 1480, 460 + i * 100], radius=10, outline=YELLOW, width=3, fill=(44, 44, 50))
            text(d, (630, 420 + i * 100), s, MONO(36), CREAM, anchor='lm')
        text(d, (600, h - 100), 'FEDERATION OF TAU CETI · MINISTRY OF ORDER', MONO(28), FED_GOLD)
    return save(img, 'style_v_fed_airlock' if v else 'style_fed_airlock', 85)


def speed_sign(img, cx, cy, r, value):
    d = ImageDraw.Draw(img)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=CREAM, outline=RED, width=int(r * 0.17))
    text(d, (cx, cy - r * 0.08), value, TITLE(int(r * 0.9)), INK, anchor='mm')
    text(d, (cx, cy + r * 0.5), 'M/S', MONO(int(r * 0.22)), INK, anchor='mm')


def fed_docking(v):
    img, d, w, h = canvas(v, FED_NAVY)
    d.rectangle([28, 28, w - 28, h - 28], outline=FED_GOLD, width=2)
    rules = ['Lock your arms on approach', 'Follow the pad lights', 'Yield to heavy haulers']
    if v:
        speed_sign(img, w // 2, 470, 260, '40')
        d = ImageDraw.Draw(img)
        text(d, (w // 2, 120), 'DOCKING ZONE', TITLE(96), FED_CREAM, anchor='mm')
        text(d, (w // 2, 820), 'SPEED LIMIT', TITLE(100), FED_CREAM, anchor='mm')
        text(d, (w // 2, 920), 'within 2 km of any station', BODY(40), FED_GOLD, anchor='mm')
        for i, s in enumerate(rules):
            text(d, (w // 2, 1060 + i * 80), '› ' + s, BODY(40), FED_CREAM, anchor='mm')
        S.fine_rules(d, h - 200, w, FED_GOLD, 120)
        text(d, (w // 2, h - 140), 'MINISTRY OF TRANSIT', MONO(30), FED_GOLD, anchor='mm')
    else:
        speed_sign(img, 330, h // 2, 250, '40')
        d = ImageDraw.Draw(img)
        text(d, (680, 100), 'FEDERATION OF TAU CETI  ·  MINISTRY OF TRANSIT', MONO(28), FED_GOLD)
        S.fine_rules(d, 150, w, FED_GOLD, 680)
        lines(d, 680, 190, ['DOCKING ZONE', 'SPEED LIMIT'], TITLE(92), FED_CREAM, 100)
        text(d, (686, 410), 'within 2 km of any station', BODY(42), FED_GOLD)
        for i, s in enumerate(rules):
            text(d, (686, 510 + i * 64), '› ' + s, BODY(38), FED_CREAM)
        S.fine_rules(d, h - 110, w, FED_GOLD, 680)
        text(d, (686, h - 80), 'PATROLS FINE SPEEDERS ON SIGHT', MONO(26), FED_GOLD)
    return save(img, 'style_v_fed_docking' if v else 'style_fed_docking', 86)


# ---------------------------------------------------------------- Nova: medicina

def med_cross(img, cx, cy, s, color=NOVA_CY):
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    t = s * 0.34
    d.rounded_rectangle([cx - t, cy - s, cx + t, cy + s], radius=int(t * 0.3), fill=color + (230,))
    d.rounded_rectangle([cx - s, cy - t, cx + s, cy + t], radius=int(t * 0.3), fill=color + (230,))
    glow_paste(img, layer, (0, 0), color=color, blur=30, strength=0.5)


def helix(img, cx, y0, y1, amp, color=CREAM):
    d = ImageDraw.Draw(img)
    pts_a, pts_b = [], []
    for k in range(80):
        y = y0 + (y1 - y0) * k / 79
        a = k / 79 * math.pi * 4
        pts_a.append((cx + amp * math.sin(a), y))
        pts_b.append((cx - amp * math.sin(a), y))
        if k % 5 == 0:
            d.line([pts_a[-1], pts_b[-1]], fill=color, width=3)
    d.line(pts_a, fill=NOVA_CY, width=6)
    d.line(pts_b, fill=color, width=6)


def nova_med(v):
    img = S.nova_base(VW if v else W, VH if v else H, 57)
    d = ImageDraw.Draw(img)
    w, h = img.size
    services = ['Trauma & burn repair', 'Radiation scrubbing', 'Cryo-sleep check-ups']
    if v:
        med_cross(img, w // 2, 560, 190)
        helix(img, 120, 380, 760, 50)
        helix(img, w - 120, 380, 760, 50)
        d = ImageDraw.Draw(img)
        img.alpha_composite(logo('nova', 110), (w // 2 - 55, 60))
        text(d, (w // 2, 210), 'NOVA MEDICAL', TITLE(92), CREAM, anchor='mm')
        text(d, (w // 2, 860), 'PATCHED UP', TITLE(96), CREAM, anchor='mm')
        text(d, (w // 2, 960), 'AND BACK IN THE CHAIR', BODY(44), NOVA_CY, anchor='mm')
        for i, s in enumerate(services):
            d.rounded_rectangle([90, 1060 + i * 90, w - 90, 1130 + i * 90], radius=8, outline=NOVA_CY, width=2, fill=(16, 36, 60))
            text(d, (120, 1095 + i * 90), '> ' + s.upper(), MONO(30), CREAM, anchor='lm')
        text(d, (w // 2, h - 110), 'MED-BAY AT EVERY NOVA STATION', MONO(30), NOVA_CY, anchor='mm')
    else:
        med_cross(img, 1170, 420, 230)
        helix(img, 1520, 120, 760, 46)
        d = ImageDraw.Draw(img)
        img.alpha_composite(logo('nova', 90), (60, 46))
        text(d, (170, 62), 'NOVA BIOTECHNOLOGY', BODY(36), CREAM)
        text(d, (170, 106), 'MEDICAL DIVISION', MONO(24), NOVA_CY)
        lines(d, 56, 220, ['PATCHED UP AND', 'BACK IN THE CHAIR.'], TITLE(84), CREAM, 96)
        for i, s in enumerate(services):
            d.rounded_rectangle([60, 470 + i * 70, 640, 524 + i * 70], radius=8, outline=NOVA_CY, width=2, fill=(16, 36, 60))
            text(d, (80, 497 + i * 70), '> ' + s.upper(), MONO(28), CREAM, anchor='lm')
        d.rectangle([0, H - 120, W, H], fill=(238, 232, 214))
        text(d, (60, H - 60), 'MED-BAY AT EVERY NOVA STATION', TITLE(54), (20, 60, 90), anchor='lm')
        text(d, (W - 60, H - 60), 'NO APPOINTMENT NEEDED', MONO(26), (60, 110, 130), anchor='rm')
    return save(img, 'style_v_nova_med' if v else 'style_nova_med', 57, border=NOVA_CY)


# ---------------------------------------------------------------- naves novas

def magna_ship(file, ren, name_lines, tagline, specs, seed):
    img = Image.new('RGBA', (W, H))
    S.steel(img, seed)
    d = ImageDraw.Draw(img)
    S.hazard(d, 0, 0, W, 70)
    S.hazard(d, 0, H - 70, W, H)
    d.rectangle([40, 110, 640, H - 110], fill=(46, 44, 42))
    S.rivets(d, 60, 130, 620, H - 130, step=56)
    ship = fit(render(ren), 880, 560)
    glow_paste(img, ship, (1120 - ship.width // 2, 470 - ship.height // 2), color=(255, 150, 60), blur=26, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('magna', 90), (80, 140))
    text(d, (184, 152), 'MAGNA HAULING CO.', BODY(32), YELLOW)
    text(d, (184, 192), 'HEAVY INDUSTRY DIVISION', MONO(22), (200, 190, 170))
    lines(d, 80, 250, name_lines, TITLE(84), YELLOW, 86)
    text(d, (84, 250 + 86 * len(name_lines) + 10), tagline.upper(), BODY(28), CREAM)
    top = 250 + 86 * len(name_lines) + 70
    d.rectangle([80, top, 600, top + 230], fill=(232, 222, 196))
    d.rectangle([80, top, 600, top + 40], fill=RUST)
    text(d, (96, top + 20), 'CARGO MANIFEST · MHC-24', MONO(24), CREAM, anchor='lm')
    S.kv(d, 100, top + 56, specs, 480, INK, RUST, (160, 150, 130))
    S.stamp(img, 1400, 720, 'HEAVY DUTY', RED, -8)
    d = ImageDraw.Draw(img)
    text(d, (1120, 140), 'BUY YOURS NOW!', TITLE(66), CREAM, anchor='mm', shadow=(0, 0, 0))
    return save(img, file, seed, 0.04)


def magna_vertical(file, ren, name, seed, slogan=('MOVE MORE.', 'EARN MORE.')):
    img = Image.new('RGBA', (VW, VH))
    S.steel(img, seed)
    d = ImageDraw.Draw(img)
    S.hazard(d, 0, 0, VW, 80)
    S.hazard(d, 0, VH - 80, VW, VH)
    img.alpha_composite(logo('magna', 120), (VW // 2 - 60, 120))
    d = ImageDraw.Draw(img)
    text(d, (VW // 2, 285), 'MAGNA HAULING CO.', BODY(40), YELLOW, anchor='mm')
    lines(d, VW // 2, 400, list(slogan), TITLE(80), CREAM, 100, anchor='mm')
    ship = fit(render(ren), 820, 520)
    glow_paste(img, ship, (VW // 2 - ship.width // 2, 860 - ship.height // 2), color=(255, 150, 60), blur=26, strength=0.35)
    d = ImageDraw.Draw(img)
    d.rectangle([90, 1180, VW - 90, 1420], fill=(232, 222, 196))
    d.rectangle([90, 1180, VW - 90, 1224], fill=RUST)
    text(d, (VW // 2, 1202), 'THE NEW ' + name.upper(), MONO(28), CREAM, anchor='mm')
    text(d, (VW // 2, 1290), 'BUY YOURS NOW!', TITLE(64), INK, anchor='mm')
    S.barcode(d, 260, 1350, 380, 40)
    return save(img, file, seed, 0.04)


def atlas_ship(file, ren, name, tagline, specs, seed, slogan=('LIGHT. FAST.', 'LOYAL.')):
    img = Image.new('RGBA', (W, H), GRAPH + (255,))
    d = ImageDraw.Draw(img)
    d.polygon([(0, 0), (700, 0), (520, H), (0, H)], fill=OLIVE)
    grid(img, (160, 170, 140), 60, alpha=18)
    S.reticle(img, 1130, 450, 320)
    ship = fit(render(ren), 860, 500)
    glow_paste(img, ship, (1130 - ship.width // 2, 450 - ship.height // 2), color=(255, 120, 80), blur=24, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('atlas', 96), (60, 50))
    text(d, (170, 64), 'ATLAS UNIVERSAL', BODY(36), CREAM)
    text(d, (170, 108), 'SECURITY & ESCORT DIVISION', MONO(24), (200, 210, 170))
    S.chevrons(d, 60, 190, 4, 56, RED)
    text(d, (60, 270), name.upper(), TITLE(96), CREAM, shadow=(0, 0, 0))
    text(d, (64, 390), tagline.upper(), BODY(30), (220, 210, 170))
    d.rectangle([60, 450, 470, 690], outline=(200, 210, 170), width=3)
    text(d, (76, 464), 'THREAT RESPONSE PROFILE', MONO(22), RED)
    S.kv(d, 76, 502, specs, 378, CREAM, YELLOW, (110, 120, 100))
    d.rectangle([0, H - 130, W, H], fill=(20, 20, 22))
    for i in range(0, W, 44):
        d.polygon([(i, H - 130), (i + 22, H - 130), (i + 22 - 14, H - 116), (i - 14, H - 116)], fill=RED)
    text(d, (60, H - 58), ' '.join(slogan), TITLE(60), CREAM, anchor='lm')
    text(d, (W - 60, H - 58), 'BUY YOURS NOW!', TITLE(60), YELLOW, anchor='rm')
    return save(img, file, seed, border=(200, 210, 170))


def atlas_vertical(file, ren, name, seed, slogan=('LIGHT. FAST.', 'LOYAL.')):
    img = Image.new('RGBA', (VW, VH), GRAPH + (255,))
    d = ImageDraw.Draw(img)
    d.polygon([(0, 0), (VW, 0), (VW, 520), (0, 680)], fill=OLIVE)
    S.reticle(img, VW // 2, 880, 300)
    ship = fit(render(ren), 800, 500)
    glow_paste(img, ship, (VW // 2 - ship.width // 2, 880 - ship.height // 2), color=(255, 120, 80), blur=24, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('atlas', 120), (VW // 2 - 60, 50))
    text(d, (VW // 2, 205), 'ATLAS UNIVERSAL · SECURITY', MONO(28), (200, 210, 170), anchor='mm')
    S.chevrons(d, VW // 2 - 110, 250, 4, 50, RED)
    text(d, (VW // 2, 390), slogan[0], TITLE(96), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 500), slogan[1], TITLE(96), YELLOW, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 1220), 'THE NEW ' + name.upper(), BODY(46), CREAM, anchor='mm')
    d.rectangle([0, VH - 240, VW, VH], fill=(20, 20, 22))
    text(d, (VW // 2, VH - 140), 'BUY YOURS NOW!', TITLE(80), YELLOW, anchor='mm')
    return save(img, file, seed, border=(200, 210, 170))


# (fabricante, render, arquivo, nome em linhas, frase, ficha)
# (fabricante, render, arquivo, nome em linhas, frase, ficha, slogan em 2 linhas). Renders: AdRenders.BuiltShips
# (nome do prefab em minusculas); a Pioneer vem do AdRenders.Run. Refeitos em 2026-11-30 com todas as naves.
SHIPS = [
    ('magna', 'magna_cargox_t1', 'magna_cargox_t1', ['CARGOX T1'], 'Small hull. Big hauls.',
     [('CLASS', 'CARGO'), ('HOLD', '220 T'), ('DOCK', 'P'), ('PRICE', '14 000 CR')], ('MOVE MORE.', 'EARN MORE.')),
    ('magna', 'magna_cargox_mule', 'magna_cargox_mule', ['CARGOX', 'MULE'], 'Racks full. Engines steady.',
     [('CLASS', 'CARGO'), ('HOLD', '360 T'), ('DOCK', 'P'), ('PRICE', '32 000 CR')], ('LOAD IT UP.', 'HAUL IT HOME.')),
    ('magna', 'magna_cargox_t2', 'magna_cargox_t2', ['CARGOX T2'], 'The heavy hauler of Tau Ceti',
     [('CLASS', 'CARGO'), ('HOLD', '750 T'), ('DOCK', 'M'), ('PRICE', '98 000 CR')], ('MOVE MORE.', 'EARN MORE.')),
    ('magna', 'magna_heavy_duty_daddy', 'magna_hdd', ['HEAVY DUTY', 'DADDY'], 'Hauls trouble. Hits back.',
     [('CLASS', 'ASSAULT'), ('HOLD', '30 T'), ('TOP SPEED', '300 M/S'), ('PRICE', '24 000 CR')], ('HAULS TROUBLE.', 'HITS BACK.')),
    ('atlas', 'pioneer', 'atlas_pioneer', ['PIONEER'], 'Where every pilot starts',
     [('CLASS', 'SCOUT'), ('HOLD', '60 T'), ('TOP SPEED', '190 M/S'), ('PRICE', '6 000 CR')], ('FIRST SHIP.', 'FIRST STEP.')),
    ('atlas', 'atlas_venon', 'atlas_venon', ['VENON'], 'Strike first. Strike fast.',
     [('CLASS', 'ASSAULT'), ('HOLD', '25 T'), ('TOP SPEED', '330 M/S'), ('PRICE', '21 000 CR')], ('FAST. SHARP.', 'LETHAL.')),
    ('atlas', 'atlas_duval_light', 'atlas_duval', ['DUVAL LIGHT'], 'The escort that keeps up',
     [('CLASS', 'ASSAULT'), ('HOLD', '40 T'), ('TOP SPEED', '300 M/S'), ('PRICE', '16 000 CR')], ('LIGHT. FAST.', 'LOYAL.')),
    ('atlas', 'atlas_duval_heavy', 'atlas_duval_heavy', ['DUVAL HEAVY'], 'Six engines. Zero excuses.',
     [('CLASS', 'ASSAULT'), ('HOLD', '50 T'), ('TOP SPEED', '270 M/S'), ('PRICE', '26 000 CR')], ('HEAVY. ARMED.', 'LOYAL.')),
    ('atlas', 'atlas_killmonger', 'atlas_killmonger', ['KILLMONGER'], 'The convoy ends here',
     [('CLASS', 'ASSAULT'), ('HOLD', '120 T'), ('DOCK', 'M'), ('PRICE', '140 000 CR')], ('BIG GUNS.', 'NO MERCY.')),
]


def ships():
    out = []
    for k, (corp, ren, file, name_lines, tag, specs, slogan) in enumerate(SHIPS):
        if not os.path.exists(os.path.join(M.REN, ren + '.png')):
            print('sem render (rode AdRenders.BuiltShips):', ren)
            continue
        name = ' '.join(name_lines)
        if corp == 'magna':
            out.append(magna_ship('style_' + file, ren, name_lines, tag, specs, 64 + k))
            out.append(magna_vertical('style_v_' + file, ren, name, 65 + k, slogan))
        else:
            out.append(atlas_ship('style_' + file, ren, name, tag, specs, 74 + k, slogan))
            out.append(atlas_vertical('style_v_' + file, ren, name, 75 + k, slogan))
    return out


def main():
    imgs = []
    for f in (life_burger, life_volt, life_ale, fed_airlock, fed_docking, nova_med):
        imgs += [f(False), f(True)]
    fed_recruit(False)
    fed_recruit(True)
    imgs += [Image.open(os.path.join(OUT, n)) for n in ('style_fed_recruit.png', 'style_v_fed_recruit.png')]
    imgs += ships()
    wide = [i for i in imgs if i.width > i.height]
    tall = [i for i in imgs if i.width < i.height]
    sheet = Image.new('RGB', (800 * 2, 450 * ((len(wide) + 1) // 2)), (30, 30, 34))
    for k, a in enumerate(wide):
        sheet.paste(a.convert('RGB').resize((800, 450)), ((k % 2) * 800, (k // 2) * 450))
    sheet.save(os.path.join(OUT, 'worlds_ads_sheet.png'))
    vs = Image.new('RGB', (270 * len(tall), 480), (30, 30, 34))
    for k, a in enumerate(tall):
        vs.paste(a.convert('RGB').resize((270, 480)), (k * 270, 0))
    vs.save(os.path.join(OUT, 'worlds_ads_vertical_sheet.png'))
    print('ok', len(wide), len(tall))


if __name__ == '__main__':
    main()

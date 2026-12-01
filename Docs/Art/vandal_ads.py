# Anuncios da Federacao vandalizados pelos piratas (pedido do autor, 2026-11-27): os mesmos avisos oficiais de
# ad_styles.py com grafite de spray (escorrido, nevoa de tinta), riscos, rabiscos no selo, cartazes rasgados,
# piadas sobre Smoosh e "WHO'S THE LAW NOW???". Vao para as telas das estacoes tomadas pelos piratas.
# Fontes: as do projeto (Chakra Petch / Share Tech Mono), deformadas para parecer spray.
#   python Docs/Art/vandal_ads.py   (depois de ad_styles.py)
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import ad_styles as S
from make_ads import TITLE, BODY, MONO, OUT

SPRAY_RED = (225, 38, 30)
ACID = (150, 245, 60)
WHITE = (240, 238, 228)
BLACK = (16, 14, 14)
ORANGE = (255, 130, 20)
VIOLET = (170, 90, 255)


def spray(img, s, center, size, color, angle=0.0, seed=1, drips=10, font=None, outline=None):
    """Texto de spray: nucleo um pouco borrado, nevoa de tinta em volta, pingos escorrendo."""
    rnd = random.Random(seed)
    f = (font or TITLE)(size)
    probe = ImageDraw.Draw(Image.new('L', (1, 1)))
    l, t, r, b = probe.textbbox((0, 0), s, font=f)
    pad = size
    m = Image.new('L', (r - l + pad * 2, b - t + pad * 2), 0)
    md = ImageDraw.Draw(m)
    md.text((pad - l, pad - t), s, font=f, fill=255)
    # tremida da mao: desloca faixas horizontais um pouco
    wob = Image.new('L', m.size, 0)
    for y in range(0, m.height, 6):
        dx = int(math.sin(y * 0.05 + seed) * 2 + rnd.uniform(-1, 1))
        wob.paste(m.crop((0, y, m.width, y + 6)), (dx, y))
    m = wob.filter(ImageFilter.MaxFilter(3))
    # pingos: do ponto mais baixo de algumas colunas, linha para baixo com gota no fim
    dd = ImageDraw.Draw(m)
    px = m.load()
    cols = [x for x in range(pad, m.width - pad) if any(px[x, y] > 128 for y in range(0, m.height, 3))]
    for _ in range(drips if cols else 0):
        x = rnd.choice(cols)
        y = max(y for y in range(m.height) if px[x, y] > 128)
        ln = rnd.randint(int(size * 0.15), int(size * 0.8))
        wd = rnd.randint(2, max(3, size // 22))
        dd.line([(x, y), (x, min(m.height - 3, y + ln))], fill=255, width=wd)
        ey = min(m.height - 3, y + ln)
        dd.ellipse([x - wd, ey - wd, x + wd, ey + wd], fill=255)
    if angle:
        m = m.rotate(angle, resample=Image.BICUBIC, expand=True)
    core = m.filter(ImageFilter.GaussianBlur(1.1))
    mist = m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(size / 9))
    speck = Image.effect_noise(m.size, 90).convert('L').point(lambda v: 255 if v > 205 else 0)
    mist = ImageChops.multiply(mist, speck).point(lambda v: v * 0.55)
    alpha = ImageChops.lighter(core, mist)
    x0, y0 = int(center[0] - m.width / 2), int(center[1] - m.height / 2)
    if outline:
        halo = m.filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(1.5))
        img.alpha_composite(Image.merge('RGBA', [Image.new('L', m.size, c) for c in outline] + [halo]), (x0, y0))
    layer = Image.merge('RGBA', [Image.new('L', m.size, c) for c in color] + [alpha])
    img.alpha_composite(layer, (x0, y0))


def stroke(img, pts, color, width=10, seed=1, jitter=3):
    """Traco de spray a mao livre (riscos, rabiscos, setas)."""
    rnd = random.Random(seed)
    m = Image.new('L', img.size, 0)
    d = ImageDraw.Draw(m)
    path = []
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        n = max(2, int(math.hypot(bx - ax, by - ay) / 12))
        for i in range(n):
            u = i / n
            path.append((ax + (bx - ax) * u + rnd.uniform(-jitter, jitter), ay + (by - ay) * u + rnd.uniform(-jitter, jitter)))
    path.append(pts[-1])
    d.line(path, fill=255, width=width, joint='curve')
    core = m.filter(ImageFilter.GaussianBlur(1.2))
    mist = m.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(width * 0.8))
    speck = Image.effect_noise(m.size, 90).convert('L').point(lambda v: 255 if v > 210 else 0)
    alpha = ImageChops.lighter(core, ImageChops.multiply(mist, speck).point(lambda v: v * 0.5))
    img.alpha_composite(Image.merge('RGBA', [Image.new('L', m.size, c) for c in color] + [alpha]))


def cross_out(img, box, color, seed=1, width=14):
    x0, y0, x1, y1 = box
    stroke(img, [(x0, y0 + (y1 - y0) * 0.6), (x1, y0 + (y1 - y0) * 0.35)], color, width, seed)
    stroke(img, [(x0 + 10, y0 + (y1 - y0) * 0.8), (x1 - 6, y0 + (y1 - y0) * 0.5)], color, width - 4, seed + 1)


def horns(img, cx, cy, r, color, seed=1):
    """Chifres, olhos vesgos e bigode no selo da Federacao."""
    for side in (-1, 1):
        bx = cx + side * r * 0.45
        stroke(img, [(bx, cy - r * 0.7), (bx + side * r * 0.25, cy - r * 1.15), (bx + side * r * 0.55, cy - r * 1.35)], color, 12, seed + side)
        stroke(img, [(bx - side * r * 0.12, cy - r * 0.72), (bx + side * r * 0.55, cy - r * 1.35)], color, 8, seed + 5 + side)
    stroke(img, [(cx - r * 0.55, cy + r * 0.25), (cx - r * 0.2, cy + r * 0.15), (cx, cy + r * 0.3),
                 (cx + r * 0.2, cy + r * 0.15), (cx + r * 0.55, cy + r * 0.25)], color, 10, seed + 9)
    d = ImageDraw.Draw(img)
    for side in (-1, 1):
        ex, ey = cx + side * r * 0.3, cy - r * 0.15
        d.ellipse([ex - 18, ey - 18, ex + 18, ey + 18], outline=color + (255,), width=6)
        d.ellipse([ex - 6 + side * 7, ey - 2, ex + 6 + side * 7, ey + 10], fill=color + (255,))


def torn(img, seed=1, n=3):
    """Pedacos de cartaz arrancados (mostram a chapa escura por baixo) e sujeira."""
    rnd = random.Random(seed)
    d = ImageDraw.Draw(img)
    w, h = img.size
    for _ in range(n):
        edge = rnd.choice(['t', 'b', 'l', 'r'])
        cx = rnd.randint(0, w) if edge in 'tb' else (0 if edge == 'l' else w)
        cy = rnd.randint(0, h) if edge in 'lr' else (0 if edge == 't' else h)
        r = rnd.randint(60, 150)
        poly = [(cx + math.cos(a) * r * rnd.uniform(0.5, 1.2), cy + math.sin(a) * r * rnd.uniform(0.5, 1.2))
                for a in [i * math.pi / 9 for i in range(18)]]
        d.polygon(poly, fill=(34, 30, 28, 255))
        d.line(poly + [poly[0]], fill=(200, 190, 170, 255), width=3)
    grime = Image.effect_noise((w // 8, h // 8), 60).convert('L').resize((w, h), Image.BICUBIC).filter(ImageFilter.GaussianBlur(20))
    grime = grime.point(lambda v: max(0, v - 120) * 1.4)
    img.alpha_composite(Image.merge('RGBA', [Image.new('L', (w, h), c) for c in (40, 28, 16)] + [grime]))
    # escorridos de ferrugem do topo
    for _ in range(14):
        x = rnd.randint(40, w - 40)
        ln = rnd.randint(60, 260)
        d.line([(x, 0), (x + rnd.randint(-4, 4), ln)], fill=(110, 60, 30, rnd.randint(40, 90)), width=rnd.randint(2, 6))


def tag(img, s, center, size, color, angle, seed):
    """Assinatura pequena em mono, tipo pichacao."""
    spray(img, s, center, size, color, angle, seed, drips=3, font=MONO)


def vandal_safety():
    img = S.fed_notice('_v_base.png', ['ENSURING YOUR', 'SAFETY IN TAU CETI'], 'Patrols · Armistice zones · Kill permits',
                       ['The Federation keeps the peace in every controlled sector.', 'Report hostile activity on channel 7.'],
                       'MINISTRY OF ORDER  ·  BULLETIN 112', seed=91)
    torn(img, 11)
    horns(img, 290, 430, 190, SPRAY_RED, 3)
    cross_out(img, (690, 330, 1120, 410), SPRAY_RED, 4)
    spray(img, 'SMOOSH', (1230, 330), 70, ACID, -8, 5, outline=BLACK)
    spray(img, "WHO'S THE", (1050, 600), 120, WHITE, -6, 6, outline=BLACK)
    spray(img, 'LAW NOW???', (1080, 730), 140, SPRAY_RED, -6, 7, drips=16, outline=BLACK)
    stroke(img, [(1200, 545), (1265, 520)], ORANGE, 8, 8)
    tag(img, 'channel 7 = snitch line', (430, 820), 30, ACID, 4, 9)
    tag(img, 'KESSEL WAS HERE', (1400, 120), 34, WHITE, 7, 10)
    return img


def vandal_contraband():
    img = S.fed_notice('_v_base.png', ['CONTRABAND IS', 'A CRIME'], 'Smoosh trafficking will be prosecuted',
                       ['Patrols scan cargo within 1.5 km.', 'Seizure and fines apply. Report traffickers on channel 7.'],
                       'MINISTRY OF ORDER  ·  BULLETIN 121', seed=92)
    torn(img, 12, n=2)
    cross_out(img, (560, 330, 930, 410), BLACK, 21, 18)
    spray(img, 'A LIFESTYLE', (1110, 380), 86, ACID, -5, 22, outline=BLACK)
    spray(img, 'SMOOSH', (1080, 640), 170, ORANGE, -9, 23, drips=18, outline=BLACK)
    spray(img, 'THRILLS!', (1150, 790), 90, WHITE, -9, 24, outline=BLACK)
    stroke(img, [(1110, 470), (1070, 530)], WHITE, 7, 25)
    tag(img, 'ask at the bar ;)', (380, 790), 34, ACID, -3, 26)
    spray(img, 'LOL', (300, 440), 120, SPRAY_RED, 12, 27, outline=BLACK)
    return img


def vandal_jumpnet():
    img = S.fed_notice('_v_base.png', ['THE JUMP NETWORK', 'IS NOW ONLINE'], 'New-generation rings in all sectors',
                       ['Toll: P 150 cr · M 300 cr · G 600 cr', 'Keep arms locked in the approach corridor.'],
                       'MINISTRY OF TRANSIT  ·  BULLETIN 118', seed=93, picture='warpgate')
    torn(img, 13)
    horns(img, 290, 430, 190, ACID, 31)
    cross_out(img, (560, 500, 1060, 540), SPRAY_RED, 32, 12)
    spray(img, 'TOLL? LOL', (800, 610), 96, SPRAY_RED, -4, 33, outline=BLACK)
    spray(img, 'FEDS GO HOME', (1180, 200), 72, WHITE, 6, 34, outline=BLACK)
    stroke(img, [(1300, 560), (1460, 700), (1320, 760), (1300, 560)], ORANGE, 9, 35)
    tag(img, 'jump free. ram the gate', (1150, 820), 30, ACID, -2, 36)
    return img


def vandal_v_safety():
    img = S.fed_notice('_v_base.png', ['ENSURING', 'YOUR SAFETY'], 'in Tau Ceti',
                       ['Patrols · Armistice zones', 'Kill permits · Jump network'], 'MINISTRY OF ORDER', seed=94, vertical=True)
    torn(img, 14)
    horns(img, 450, 300, 170, SPRAY_RED, 41)
    cross_out(img, (180, 720, 720, 820), BLACK, 42, 18)
    spray(img, "WHO'S", (420, 1010), 140, WHITE, -8, 43, outline=BLACK)
    spray(img, 'THE LAW', (460, 1150), 130, SPRAY_RED, -8, 44, outline=BLACK)
    spray(img, 'NOW???', (480, 1290), 150, SPRAY_RED, -8, 45, drips=16, outline=BLACK)
    tag(img, 'covil negro crew', (600, 1430), 30, ACID, 5, 46)
    return img


def vandal_v_gate():
    img = S.fed_notice('_v_base.png', ['TRAVEL FAR.', 'TRAVEL SAFE.'], 'The Jump Network',
                       ['Toll from 150 cr', 'Keep arms locked'], 'MINISTRY OF TRANSIT', seed=95, vertical=True, picture='warpgate')
    torn(img, 15)
    cross_out(img, (230, 730, 680, 810), SPRAY_RED, 51, 16)
    spray(img, 'PAY NOTHING.', (450, 860), 84, ACID, -4, 52, outline=BLACK)
    cross_out(img, (280, 1240, 640, 1290), BLACK, 53, 12)
    spray(img, 'ARMS HOT', (470, 1360), 90, ORANGE, 6, 54, outline=BLACK)
    spray(img, 'SMOOSH', (220, 200), 70, ACID, 18, 55, outline=BLACK)
    tag(img, 'KESSEL WAS HERE', (640, 470), 30, WHITE, -6, 56)
    return img


def pirate_smoosh():
    """Cartaz feito pelos proprios piratas: Smoosh, pintado a mao sobre chapa enferrujada."""
    img = Image.new('RGBA', (S.W, S.H), (40, 30, 26, 255))
    S.steel(img, 77, base=(70, 56, 48))
    torn(img, 16, n=1)
    spray(img, 'GOT SMOOSH?', (800, 300), 190, ACID, -4, 61, drips=22, outline=BLACK)
    spray(img, 'NO SCANS. NO TOLLS. NO FEDS.', (800, 520), 64, WHITE, -2, 62, outline=BLACK)
    spray(img, 'ASK AT THE BAR', (800, 680), 90, ORANGE, 3, 63, outline=BLACK)
    stroke(img, [(470, 760), (1130, 745)], SPRAY_RED, 10, 64)
    tag(img, 'feds pay double', (1330, 830), 30, SPRAY_RED, -6, 65)
    return img


def main():
    ads = {
        'vandal_fed_safety.png': vandal_safety(),
        'vandal_fed_contraband.png': vandal_contraband(),
        'vandal_fed_jumpnet.png': vandal_jumpnet(),
        'vandal_pirate_smoosh.png': pirate_smoosh(),
        'vandal_v_fed.png': vandal_v_safety(),
        'vandal_v_fed_gate.png': vandal_v_gate(),
    }
    os.remove(os.path.join(OUT, '_v_base.png'))
    for name, img in ads.items():
        img.convert('RGB').save(os.path.join(OUT, name))
    sheet = Image.new('RGB', (800 * 2 + 360 * 2, 900), (30, 30, 34))
    hz = [a for n, a in ads.items() if '_v_' not in n]
    vt = [a for n, a in ads.items() if '_v_' in n]
    for i, a in enumerate(hz):
        sheet.paste(a.convert('RGB').resize((800, 450)), ((i % 2) * 800, (i // 2) * 450))
    for i, a in enumerate(vt):
        sheet.paste(a.convert('RGB').resize((360, 640)), (1600 + i * 360, 130))
    sheet.save(os.path.join(OUT, 'vandal_sheet.png'))
    print('ok')


if __name__ == '__main__':
    main()

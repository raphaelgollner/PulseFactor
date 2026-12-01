# Paineis pequenos dos covis piratas (pedido do autor, 2026-11-28):
#   - versoes sucateadas e pichadas de todos os paineis pequenos (small_ads.py), cada uma com a assinatura de uma
#     faccao: Rogue$ (lucro e roubo de carga), Marauders (mercenarios do Wolf), TechnoKrak3n (hackers contra a Nova);
#   - terminais invadidos (fosforo vermelho, faixas de glitch e a marca da TechnoKrak3n);
#   - anuncios proprios das faccoes, pintados a mao sobre chapa enferrujada.
#   python Docs/Art/vandal_small.py   (depois de small_ads.py e make_faction_logos.py)
import os, random
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import ad_styles as S
import vandal_ads as V
from vandal_ads import spray, stroke, cross_out, torn, tag, SPRAY_RED, ACID, WHITE, BLACK, ORANGE, VIOLET
from make_ads import TITLE, BODY, MONO, OUT, text, aged

SMALL = os.path.join(OUT, 'small')
LOGOS = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), 'Assets', '_Project', 'UI', 'Resources', 'Corps')
MAGENTA, MONEY, BLOOD = (226, 80, 210), (120, 214, 110), (206, 38, 36)


def load(name):
    return Image.open(os.path.join(SMALL, name + '.png')).convert('RGBA')


def logo(fid, size, alpha=255):
    im = Image.open(os.path.join(LOGOS, f'corp_{fid}.png')).convert('RGBA').resize((size, size), Image.LANCZOS)
    if alpha < 255:
        im.putalpha(im.getchannel('A').point(lambda v: v * alpha // 255))
    return im


def stencil(img, fid, xy, size, angle=0, alpha=230):
    lg = logo(fid, size, alpha).rotate(angle, expand=True, resample=Image.BICUBIC)
    img.alpha_composite(lg, (int(xy[0] - lg.width / 2), int(xy[1] - lg.height / 2)))


def save(img, name):
    img.convert('RGB').save(os.path.join(SMALL, name + '.png'))
    return img


# (nome do painel, faccao, frase grande 1, frase grande 2, assinatura). Coordenadas em fracao da tela.
VANDAL = [
    ('corp_nova', 'technokraken', 'NOVA LIES', 'ASK ABOUT EUGEN', 'hoax was here'),
    ('corp_magna', 'rogues', 'LIGHT FINGERS', 'HEAVY LOOT', 'ox says thanks'),
    ('corp_atlas', 'marauders', 'SECURITY? LOL', 'WOLF HUNTS ATLAS', 'marauders'),
    ('corp_fed', 'marauders', 'TRAITORS', 'SOLD US OUT', 'wolf remembers'),
    ('food_cola', 'rogues', 'SMOOSH COLA', 'NOW WITH SMOOSH', 'rogue$'),
    ('food_noodles', 'marauders', 'RAT NOODLES', '100% REAL RAT', 'marauders'),
    ('food_coffee', 'technokraken', 'BLACK HOLE', 'IN YOUR DATA', 'tk3n'),
    ('hauler_tons', 'rogues', 'EVERY TON', 'IS OURS', 'ox says hi'),
    ('hauler_sleep', 'rogues', 'SLEEP TIGHT', "WE'LL WATCH IT ;)", 'rogue$'),
    ('hauler_safe', 'marauders', 'SAFE CARGO?', 'NOT HERE', 'wolf pack'),
    ('ore_buy', 'rogues', 'WE STEAL ORE', 'CHEAPER', 'rogue$'),
    ('ore_sell', 'marauders', 'MINERS:', 'PAY THE TOLL', 'marauders'),
]
COLORS = {'rogues': (MONEY, WHITE), 'marauders': (SPRAY_RED, WHITE), 'technokraken': (MAGENTA, ACID)}


def vandalize(name, fid, big1, big2, sig, v, seed):
    img = load(f'small_{name}_{"v" if v else "h"}')
    w, h = img.size
    rnd = random.Random(seed)
    torn(img, seed, n=2)
    c1, c2 = COLORS[fid]
    if v:
        cross_out(img, (int(w * 0.1), int(h * 0.48), int(w * 0.9), int(h * 0.58)), BLACK, seed + 1, 16)
        spray(img, big1, (w // 2, int(h * 0.36)), 86, c1, rnd.uniform(-10, -4), seed + 2, outline=BLACK)
        spray(img, big2, (w // 2, int(h * 0.7)), 62, c2, rnd.uniform(-6, 6), seed + 3, drips=12, outline=BLACK)
        stencil(img, fid, (int(w * 0.75), int(h * 0.88)), 170, rnd.uniform(-20, 20))
        tag(img, sig, (int(w * 0.3), int(h * 0.92)), 30, c2, rnd.uniform(-8, 8), seed + 4)
    else:
        cross_out(img, (int(w * 0.42), int(h * 0.25), int(w * 0.95), int(h * 0.45)), BLACK, seed + 1, 16)
        spray(img, big1, (int(w * 0.62), int(h * 0.38)), 92, c1, rnd.uniform(-9, -3), seed + 2, outline=BLACK)
        spray(img, big2, (int(w * 0.62), int(h * 0.72)), 66, c2, rnd.uniform(-5, 5), seed + 3, drips=12, outline=BLACK)
        stencil(img, fid, (int(w * 0.14), int(h * 0.78)), 190, rnd.uniform(-20, 20))
        tag(img, sig, (int(w * 0.8), int(h * 0.92)), 30, c2, rnd.uniform(-8, 8), seed + 4)
    return save(img, f'small_vandal_{name}_{"v" if v else "h"}')


# ---------------------------------------------------------------- terminais invadidos

def hacked_terminal(kind, v, frames=6):
    """Os quadros do terminal com fosforo vermelho, faixas deslocadas e a marca da TechnoKrak3n."""
    out = []
    for k in range(frames):
        img = load(f'small_term_{kind}_{"v" if v else "h"}_{k}')
        w, h = img.size
        r, g, b, a = img.split()
        lum = Image.merge('RGB', (r, g, b)).convert('L')
        red = Image.merge('RGBA', (lum.point(lambda x: min(255, x * 1.3)), lum.point(lambda x: x * 0.25), lum.point(lambda x: x * 0.2), a))
        rnd = random.Random(k * 13 + len(kind))
        for _ in range(5):                                      # faixas deslocadas (glitch)
            y = rnd.randint(0, h - 40)
            hh = rnd.randint(8, 40)
            band = red.crop((0, y, w, y + hh))
            red.paste(band, (rnd.randint(-60, 60), y))
        d = ImageDraw.Draw(red)
        msg = ['> NOVA DB DUMP', '> FEDNET BYPASSED', '> HOAX: STAY FREE', '> BIO: SAMPLES OK'][k % 4]
        text(d, (40, h - (130 if v else 110)), msg, MONO(40 if v else 46), (255, 120, 210))
        if k % 2 == 0:
            stencil(red, 'technokraken', (w - 120, 140), 170, 0, 200)
        tag(red, 'tk3n', (w - 150, h - 60), 32, MAGENTA, -6, k)
        out.append(red)
        red.convert('RGB').save(os.path.join(SMALL, f'small_hack_{kind}_{"v" if v else "h"}_{k}.png'))
    return out


# ---------------------------------------------------------------- anuncios das faccoes

def rusty(w, h, seed, base=(70, 56, 48)):
    img = Image.new('RGBA', (w, h), (40, 30, 26, 255))
    S.steel(img, seed, base=base)
    torn(img, seed, n=1)
    return img


def faction_rogues(v):
    w, h = (720, 1280) if v else (1280, 720)
    img = rusty(w, h, 201, base=(54, 60, 50))
    if v:
        stencil(img, 'rogues', (w // 2, 260), 320)
        spray(img, 'CARGO LOST?', (w // 2, 580), 84, WHITE, -5, 202, outline=BLACK)
        spray(img, 'NOT OUR', (w // 2, 740), 100, MONEY, -5, 203, outline=BLACK)
        spray(img, 'PROBLEM.', (w // 2, 860), 100, MONEY, -5, 204, drips=14, outline=BLACK)
        spray(img, "FAIR PRICES ON 'FOUND' GOODS", (w // 2, 1040), 34, WHITE, 2, 205, font=MONO, outline=BLACK)
        tag(img, 'ox says hi', (w // 2, 1180), 34, ORANGE, -4, 206)
    else:
        stencil(img, 'rogues', (230, h // 2), 330)
        spray(img, 'CARGO LOST?', (790, 190), 92, WHITE, -4, 202, outline=BLACK)
        spray(img, 'NOT OUR PROBLEM.', (790, 340), 96, MONEY, -4, 203, drips=14, outline=BLACK)
        spray(img, "FAIR PRICES ON 'FOUND' GOODS", (790, 510), 40, WHITE, 2, 205, font=MONO, outline=BLACK)
        tag(img, 'ox says hi', (1050, 640), 34, ORANGE, -4, 206)
    return save(aged(img, 207), f'small_faction_rogues_{"v" if v else "h"}')


def faction_marauders(v):
    w, h = (720, 1280) if v else (1280, 720)
    img = rusty(w, h, 211, base=(64, 46, 42))
    if v:
        stencil(img, 'marauders', (w // 2, 280), 340)
        spray(img, 'WOLF', (w // 2, 620), 150, BLOOD, -6, 212, drips=18, outline=BLACK)
        spray(img, 'WANTS YOU', (w // 2, 780), 96, WHITE, -6, 213, outline=BLACK)
        spray(img, 'FUGITIVES WELCOME.', (w // 2, 960), 44, WHITE, 2, 214, font=MONO, outline=BLACK)
        spray(img, 'NO QUESTIONS.', (w // 2, 1030), 44, BLOOD, 2, 215, font=MONO, outline=BLACK)
        for k in range(3):
            stroke(img, [(520 + k * 40, 1110), (600 + k * 40, 1240)], BLOOD, 14, 216 + k)
    else:
        stencil(img, 'marauders', (240, h // 2), 340)
        spray(img, 'WOLF WANTS YOU', (800, 220), 110, BLOOD, -5, 212, drips=18, outline=BLACK)
        spray(img, 'FUGITIVES WELCOME. NO QUESTIONS.', (800, 420), 42, WHITE, 2, 214, font=MONO, outline=BLACK)
        spray(img, 'THE FEDERATION SOLD YOU OUT', (800, 520), 40, BLOOD, -2, 215, font=MONO, outline=BLACK)
        for k in range(3):
            stroke(img, [(1060 + k * 40, 560), (1130 + k * 40, 690)], BLOOD, 14, 216 + k)
    return save(aged(img, 217), f'small_faction_marauders_{"v" if v else "h"}')


def faction_kraken(v):
    w, h = (720, 1280) if v else (1280, 720)
    img = Image.new('RGBA', (w, h), (14, 8, 20, 255))
    d = ImageDraw.Draw(img)
    rnd = random.Random(221)
    for y in range(0, h, 6):                                   # "chuva" de dados
        for _ in range(3):
            x = rnd.randint(0, w)
            d.text((x, y), rnd.choice('01ABCDEF#$%'), font=MONO(18), fill=(90, 30, 90))
    if v:
        stencil(img, 'technokraken', (w // 2, 270), 330)
        spray(img, 'NOVA', (w // 2, 600), 140, MAGENTA, -4, 222, outline=BLACK)
        spray(img, 'LIES.', (w // 2, 740), 140, WHITE, -4, 223, drips=14, outline=BLACK)
        spray(img, 'ASK THEM ABOUT', (w // 2, 930), 44, ACID, 0, 224, font=MONO, outline=BLACK)
        spray(img, 'PROJECT EUGEN', (w // 2, 1000), 54, ACID, 0, 225, font=MONO, outline=BLACK)
        tag(img, 'data wants to be free', (w // 2, 1170), 30, MAGENTA, -3, 226)
    else:
        stencil(img, 'technokraken', (240, h // 2), 330)
        spray(img, 'NOVA LIES.', (790, 210), 130, MAGENTA, -4, 222, drips=14, outline=BLACK)
        spray(img, 'ASK THEM ABOUT PROJECT EUGEN', (790, 400), 46, ACID, 0, 224, font=MONO, outline=BLACK)
        spray(img, 'DATA WANTS TO BE FREE', (790, 490), 46, WHITE, 0, 225, font=MONO, outline=BLACK)
        tag(img, 'hoax + bio', (1080, 640), 34, MAGENTA, -5, 226)
    out = aged(img, 227)
    return save(out, f'small_faction_technokraken_{"v" if v else "h"}')


def sheet(items, cols, cell, file):
    rows = (len(items) + cols - 1) // cols
    cw, ch = cell
    out = Image.new('RGB', (cols * (cw + 20) + 20, rows * (ch + 20) + 20), (30, 30, 34))
    for i, im in enumerate(items):
        out.paste(im.convert('RGB').resize((cw, ch)), (20 + (i % cols) * (cw + 20), 20 + (i // cols) * (ch + 20)))
    out.save(os.path.join(OUT, file))


def main():
    vh = [vandalize(n, f, a, b, s, False, 300 + i * 10) for i, (n, f, a, b, s) in enumerate(VANDAL)]
    vv = [vandalize(n, f, a, b, s, True, 500 + i * 10) for i, (n, f, a, b, s) in enumerate(VANDAL)]
    fh = [faction_rogues(False), faction_marauders(False), faction_kraken(False)]
    fv = [faction_rogues(True), faction_marauders(True), faction_kraken(True)]
    th = [hacked_terminal(k, False) for k in ('log', 'graph', 'sys')]
    tv = [hacked_terminal(k, True) for k in ('log', 'graph', 'sys')]
    sheet(vh, 3, (480, 270), 'small_sheet_vandal_h.png')
    sheet(vv, 6, (240, 427), 'small_sheet_vandal_v.png')
    sheet(fh + [t[0] for t in th], 3, (480, 270), 'small_sheet_pirate_h.png')
    sheet(fv + [t[0] for t in tv], 6, (240, 427), 'small_sheet_pirate_v.png')
    print('ok')


if __name__ == '__main__':
    main()

# Versao "outdoor" dos anuncios (2026-11-27): para telas vistas de longe (portal de salto). Pouco texto, titulo
# enorme, chamada grande e a nave/portal ocupando metade. Mesmo estilo de cada corporacao (ad_styles.py).
#   python Docs/Art/outdoor_ads.py   (depois de ad_styles.py)
import os
from PIL import Image, ImageDraw
import ad_styles as S
from make_ads import CREAM, YELLOW, RED, INK, TITLE, BODY, MONO, render, logo, fit, glow_paste, text, aged, frame, OUT

W, H = S.W, S.H


def nova():
    img = S.nova_base(W, H, 91)
    S.orbits(img, 1130, 450, [260, 380])
    ship = fit(render('pioneer'), 820, 560)
    glow_paste(img, ship, (1130 - ship.width // 2, 450 - ship.height // 2), color=S.NOVA_CY, blur=30, strength=0.45)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('nova', 130), (60, 60))
    text(d, (60, 330), 'PIONEER', TITLE(190), CREAM, shadow=(0, 0, 0))
    text(d, (66, 520), 'DISCOVER THE UNKNOWN', BODY(54), S.NOVA_CY)
    d.rectangle([0, H - 170, W, H], fill=CREAM)
    text(d, (60, H - 85), 'BUY YOURS NOW!', TITLE(110), (20, 60, 90), anchor='lm')
    out = aged(img, 91)
    frame(out, S.NOVA_CY)
    return out


def magna():
    img = Image.new('RGBA', (W, H), (0, 0, 0, 255))
    S.steel(img, 92)
    d = ImageDraw.Draw(img)
    S.hazard(d, 0, 0, W, 80)
    S.hazard(d, 0, H - 80, W, H)
    ship = fit(render('cargox_t2'), 900, 560)
    glow_paste(img, ship, (1120 - ship.width // 2, 440 - ship.height // 2), color=(255, 150, 60), blur=26, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('magna', 120), (60, 110))
    text(d, (60, 330), 'CARGOX', TITLE(190), YELLOW, shadow=(0, 0, 0))
    text(d, (66, 520), 'MOVE MORE. EARN MORE.', BODY(56), CREAM, shadow=(0, 0, 0))
    text(d, (66, 640), 'BUY YOURS NOW!', TITLE(96), CREAM, shadow=(0, 0, 0))
    return aged(img, 92)


def atlas():
    img = Image.new('RGBA', (W, H), S.GRAPH + (255,))
    d = ImageDraw.Draw(img)
    d.polygon([(0, 0), (820, 0), (620, H), (0, H)], fill=S.OLIVE)
    S.reticle(img, 1130, 430, 330)
    ship = fit(render('SM_Ship_Fighter_Heavy_01'), 900, 520)
    glow_paste(img, ship, (1130 - ship.width // 2, 430 - ship.height // 2), color=(255, 120, 80), blur=24, strength=0.35)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('atlas', 120), (60, 60))
    S.chevrons(d, 220, 90, 4, 70, RED)
    text(d, (60, 330), 'STRIKER', TITLE(190), CREAM, shadow=(0, 0, 0))
    text(d, (66, 520), 'PROTECT WHAT YOU CARRY', BODY(54), (220, 210, 170))
    d.rectangle([0, H - 170, W, H], fill=(20, 20, 22))
    text(d, (60, H - 85), 'BUY YOURS NOW!', TITLE(110), YELLOW, anchor='lm')
    return aged(img, 93)


def fed(headline, sub, picture=None, seed=94):
    img = Image.new('RGBA', (W, H), S.FED_NAVY + (255,))
    d = ImageDraw.Draw(img)
    d.rectangle([28, 28, W - 28, H - 28], outline=S.FED_GOLD, width=3)
    S.fed_seal(img, 250, 250, 170)
    if picture:
        pic = fit(render(picture), 640, 420)
        glow_paste(img, pic, (W - 80 - pic.width, 120), color=(120, 180, 230), blur=26, strength=0.35)
    d = ImageDraw.Draw(img)
    y = 480
    for line in headline:
        text(d, (70, y), line, TITLE(150), S.FED_CREAM)
        y += 160
    text(d, (76, H - 90), sub, BODY(50), S.FED_GOLD)
    return aged(img, seed)


def main():
    ads = {
        'outdoor_nova.png': nova(),
        'outdoor_magna.png': magna(),
        'outdoor_atlas.png': atlas(),
        'outdoor_fed_jumpnet.png': fed(['JUMP', 'NETWORK'], 'TOLL FROM 150 CR · KEEP ARMS LOCKED', picture='warpgate', seed=95),
        'outdoor_fed_safety.png': fed(['YOUR SAFETY', 'IN TAU CETI'], 'THE FEDERATION · ORDER · SAFETY · PROGRESS', seed=96),
    }
    for name, img in ads.items():
        img.convert('RGB').save(os.path.join(OUT, name))
    sheet = Image.new('RGB', (800 * 2, 450 * 3), (30, 30, 34))
    for i, a in enumerate(ads.values()):
        sheet.paste(a.convert('RGB').resize((800, 450)), ((i % 2) * 800, (i // 2) * 450))
    sheet.save(os.path.join(OUT, 'outdoor_sheet.png'))
    print('ok')


if __name__ == '__main__':
    main()

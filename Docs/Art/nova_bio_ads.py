# Nova Biotechnology (2026-12-01, pedido do autor): a Nova virou empresa de biotecnologia e exploracao e ainda nao
# fabrica naves. Refaz os anuncios do ciclo "nova" sem a Pioneer (que e da Atlas) e com o nome novo:
#   outdoor_nova, style_v_nova (novos), style_nova_med e style_v_nova_med, small_corp_nova_h/v, a versao pichada
#   (vandal) e a placa style_plate_nova.
#   python Docs/Art/nova_bio_ads.py
import os
import random
from PIL import Image, ImageDraw
import ad_styles as S
import worlds_ads as WA
import small_ads as SA
import vandal_small as VS
from make_ads import CREAM, TITLE, BODY, MONO, logo, text, aged, frame, OUT

W, H, VW, VH = S.W, S.H, S.VW, S.VH
VIOLET, VIOLET_LIGHT = (92, 70, 140), (150, 120, 200)


def planet(img, cx, cy, r, seed):
    # Nymora: planeta violeta com faixas de nuvem (o polo de pesquisa da Nova).
    layer = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.ellipse([cx - r - 18, cy - r - 18, cx + r + 18, cy + r + 18], fill=VIOLET_LIGHT + (60,))
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=VIOLET + (255,))
    rnd = random.Random(seed)
    for k in range(7):
        y = cy - r + (k + 0.5) * 2 * r / 7 + rnd.uniform(-10, 10)
        half = (max(0.0, r * r - (y - cy) ** 2)) ** 0.5
        d.line([(cx - half * 0.96, y), (cx + half * 0.96, y)], fill=VIOLET_LIGHT + (90,), width=rnd.randint(6, 16))
    d.ellipse([cx - r * 0.2, cy - r, cx + r * 1.4, cy + r], fill=(10, 14, 30, 110))  # lado da noite
    img.alpha_composite(layer)


def sample_vial(d, x, y, w, h):
    d.rounded_rectangle([x, y, x + w, y + h], radius=w // 2, outline=S.NOVA_CY, width=4)
    d.rounded_rectangle([x + 8, y + h * 0.45, x + w - 8, y + h - 8], radius=(w - 16) // 2, fill=(90, 220, 170))
    d.rectangle([x - 6, y - 14, x + w + 6, y + 8], fill=CREAM)


def outdoor():
    img = S.nova_base(W, H, 91)
    planet(img, 1180, 430, 300, 91)
    S.orbits(img, 1180, 430, [380, 470])
    WA.helix(img, 1520, 60, 720, 50)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('nova', 130), (60, 60))
    d = ImageDraw.Draw(img)
    text(d, (210, 92), 'NOVA', TITLE(64), CREAM)
    text(d, (212, 158), 'BIOTECHNOLOGY', MONO(30), S.NOVA_CY)
    WA.lines(d, 60, 280, ['LIFE BEYOND', 'THE FRONTIER'], TITLE(124), CREAM, 132)
    text(d, (66, 560), 'BIOTECHNOLOGY · EXPLORATION', BODY(46), S.NOVA_CY)
    d.rectangle([0, H - 170, W, H], fill=CREAM)
    text(d, (60, H - 85), 'DISCOVER WITH US', TITLE(100), (20, 60, 90), anchor='lm')
    text(d, (W - 60, H - 85), 'HELIX RESEARCH · NYMORA', MONO(30), (60, 110, 130), anchor='rm')
    out = aged(img, 91)
    frame(out, S.NOVA_CY)
    out.convert('RGB').save(os.path.join(OUT, 'outdoor_nova.png'))
    return out


def vertical():
    img = S.nova_base(VW, VH, 53)
    planet(img, VW // 2, 720, 250, 53)
    S.orbits(img, VW // 2, 720, [320, 400])
    WA.helix(img, 110, 420, 1100, 46)
    WA.helix(img, VW - 110, 420, 1100, 46)
    d = ImageDraw.Draw(img)
    img.alpha_composite(logo('nova', 120), (VW // 2 - 60, 50))
    d = ImageDraw.Draw(img)
    text(d, (VW // 2, 205), 'NOVA BIOTECHNOLOGY', MONO(30), S.NOVA_CY, anchor='mm')
    text(d, (VW // 2, 300), 'EXPLORE.', TITLE(96), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 1080), 'DISCOVER.', TITLE(96), CREAM, anchor='mm', shadow=(0, 0, 0))
    text(d, (VW // 2, 1190), 'HEAL.', TITLE(96), S.NOVA_CY, anchor='mm', shadow=(0, 0, 0))
    for i in range(3):
        sample_vial(d, VW // 2 - 150 + i * 110, 1290, 70, 150)
    text(d, (VW // 2, VH - 90), 'SURVEY CONTRACTS AT EVERY NOVA STATION', MONO(24), (110, 160, 180), anchor='mm')
    out = aged(img, 53)
    frame(out, S.NOVA_CY)
    out.convert('RGB').save(os.path.join(OUT, 'style_v_nova.png'))
    return out


def main():
    imgs = [outdoor(), vertical(), WA.nova_med(False), WA.nova_med(True), SA.corp_nova(False), SA.corp_nova(True)]
    for n, f, a, b, s in VS.VANDAL:
        if n == 'corp_nova':
            i = [x[0] for x in VS.VANDAL].index(n)
            imgs += [VS.vandalize(n, f, a, b, s, False, 300 + i * 10), VS.vandalize(n, f, a, b, s, True, 500 + i * 10)]
    imgs.append(S.plate('style_plate_nova.png', 'nova', 'Nova Biotechnology', 'Life science for the frontier', 'nova'))
    sheet = Image.new('RGB', (1600, 900 * 2), (30, 30, 34))
    for k, im in enumerate(imgs[:4]):
        im = im.convert('RGB')
        im.thumbnail((800, 900))
        sheet.paste(im, ((k % 2) * 800, (k // 2) * 900))
    sheet.save(os.path.join(OUT, 'nova_bio_sheet.png'))
    print('ok')


if __name__ == '__main__':
    main()

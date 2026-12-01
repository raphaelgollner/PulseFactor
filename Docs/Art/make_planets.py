"""Texturas procedurais dos planetas e luas de Tau Ceti (cor + normal map), sem emenda.

Cada pixel da textura equirretangular vira um ponto na esfera e o ruido e amostrado em 3D, entao nao ha
costura na longitude nem beliscao nos polos. Saida: Assets/_Project/Prefabs/Planets/Generated/<id>_color.png
e <id>_normal.png. Aster (planeta inicial, "casa") tem textura propria gerada aqui desde 2026-11-25.

    python Docs/Art/make_planets.py            # tudo
    python Docs/Art/make_planets.py venera     # so um corpo
"""
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_Project", "Prefabs", "Planets", "Generated")


# ---------- esfera e ruido ----------

def sphere(w, h):
    """Direcao (N,3) de cada pixel, linha 0 no topo; mesmo mapeamento do modelo (u = 0,5 - lon/360)."""
    u = (np.arange(w) + 0.5) / w
    v = 1.0 - (np.arange(h) + 0.5) / h
    lon = (0.5 - u) * 2 * np.pi
    lat = (v - 0.5) * np.pi
    lon, lat = np.meshgrid(lon, lat)
    p = np.stack([np.cos(lat) * np.cos(lon), np.sin(lat), np.cos(lat) * np.sin(lon)], -1)
    return p.reshape(-1, 3).astype(np.float32), lat.reshape(-1).astype(np.float32), lon.reshape(-1).astype(np.float32)


_rng = np.random.default_rng(1234)
_table = _rng.random(1 << 16).astype(np.float32)


def vnoise(p, seed=0):
    """Ruido de valor 3D suavizado (0..1)."""
    i = np.floor(p).astype(np.int64)
    f = p - i
    f = f * f * (3 - 2 * f)

    def h(dx, dy, dz):
        x, y, z = i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz
        k = (x * 73856093) ^ (y * 19349663) ^ (z * 83492791) ^ (seed * 2654435761)
        return _table[k & 0xFFFF]

    x00 = h(0, 0, 0) + (h(1, 0, 0) - h(0, 0, 0)) * f[:, 0]
    x10 = h(0, 1, 0) + (h(1, 1, 0) - h(0, 1, 0)) * f[:, 0]
    x01 = h(0, 0, 1) + (h(1, 0, 1) - h(0, 0, 1)) * f[:, 0]
    x11 = h(0, 1, 1) + (h(1, 1, 1) - h(0, 1, 1)) * f[:, 0]
    y0 = x00 + (x10 - x00) * f[:, 1]
    y1 = x01 + (x11 - x01) * f[:, 1]
    return y0 + (y1 - y0) * f[:, 2]


def fbm(p, octaves=6, freq=2.0, seed=0, gain=0.5, ridged=False):
    total = np.zeros(len(p), np.float32)
    amp, norm = 1.0, 0.0
    for o in range(octaves):
        n = vnoise(p * freq + o * 17.31, seed + o * 101)
        if ridged:
            n = 1.0 - np.abs(n * 2 - 1)
            n = n * n
        total += n * amp
        norm += amp
        amp *= gain
        freq *= 2.0
    return total / norm


def warp(p, amount, seed):
    """Desloca o ponto com ruido (formas mais organicas)."""
    q = np.stack([fbm(p, 4, 1.5, seed), fbm(p, 4, 1.5, seed + 7), fbm(p, 4, 1.5, seed + 13)], -1)
    return p + (q - 0.5) * amount


def craters(p, count, rmin, rmax, seed, depth=1.0):
    """Altura de crateras (bacia + borda) espalhadas pela esfera; raios em radianos."""
    rng = np.random.default_rng(seed)
    hgt = np.zeros(len(p), np.float32)
    for _ in range(count):
        c = rng.normal(size=3)
        c /= np.linalg.norm(c)
        r = rmin * (rmax / rmin) ** (rng.random() ** 2.2)  # muitas pequenas, poucas grandes
        cos_lim = np.cos(min(r * 1.6, np.pi))
        d = p @ c.astype(np.float32)
        m = d > cos_lim
        if not m.any():
            continue
        t = np.arccos(np.clip(d[m], -1, 1)) / r
        bowl = np.where(t < 1, -(1 - t * t), 0)
        rim = 0.35 * np.exp(-((t - 1) / 0.22) ** 2)
        hgt[m] += (bowl + rim) * depth * min(1.0, r / rmax * 2 + 0.3)
    return hgt


def palette(x, stops):
    """stops: [(pos, (r,g,b)), ...] com r,g,b em 0..255."""
    xs = np.array([s[0] for s in stops], np.float32)
    cs = np.array([s[1] for s in stops], np.float32)
    x = np.clip(x, xs[0], xs[-1])
    return np.stack([np.interp(x, xs, cs[:, k]) for k in range(3)], -1)


def smooth(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def shade(col, crt, amount=0.22):
    """Crateras so sombreiam um pouco a cor (o relevo vem do normal map)."""
    return col * np.clip(1 + crt * amount, 0.55, 1.25)[:, None]


def norm01(a):
    lo, hi = np.percentile(a, 1), np.percentile(a, 99)
    return np.clip((a - lo) / max(hi - lo, 1e-6), 0, 1)


# ---------- saida ----------

def save(name, color, height, w, h, strength, rough=None):
    """rough: rugosidade 0..1 por pixel (0 = liso, brilha o sol; 1 = fosco). Sem ela, rocha fosca (2026-11-28)."""
    os.makedirs(OUT, exist_ok=True)
    if rough is None:
        rough = 0.9 + (norm01(height) - 0.5) * 0.1
    rmap = (np.clip(np.asarray(rough, np.float32).reshape(h, w), 0, 1) * 255).astype(np.uint8)
    Image.fromarray(rmap, "L").save(os.path.join(OUT, f"{name}_rough.png"), optimize=True)
    img = np.clip(color, 0, 255).reshape(h, w, 3).astype(np.uint8)
    Image.fromarray(img, "RGB").save(os.path.join(OUT, f"{name}_color.png"), optimize=True)
    hm = height.reshape(h, w).astype(np.float32)
    dx = (np.roll(hm, -1, 1) - np.roll(hm, 1, 1)) * 0.5
    up = np.vstack([hm[:1], hm[:-1]])
    down = np.vstack([hm[1:], hm[-1:]])
    dy = (up - down) * 0.5  # para cima na imagem = +v
    n = np.stack([-dx * strength, -dy * strength, np.ones_like(hm)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8), "RGB").save(os.path.join(OUT, f"{name}_normal.png"), optimize=True)
    print("ok", name)


# ---------- corpos ----------

def venera(w=2048, h=1024):
    p, lat, lon = sphere(w, h)
    q = warp(p, 0.6, 3)
    base = fbm(q, 7, 2.2, 10)
    dunes = fbm(p * np.array([1, 3, 1], np.float32), 5, 6.0, 20, ridged=True)
    crt = craters(p, 160, 0.01, 0.09, 5, 0.25)
    hgt = norm01(base) * 0.8 + dunes * 0.15 + crt
    basalt = smooth(norm01(fbm(q, 5, 3.0, 40)), 0.6, 0.92)[:, None] * 0.38
    col = palette(norm01(base) * 0.85 + dunes * 0.15, [(0, (92, 46, 22)), (0.35, (168, 96, 42)), (0.6, (214, 156, 80)), (0.85, (236, 204, 140)), (1, (250, 232, 190))])
    col = col * (1 - basalt) + np.array([70, 44, 30]) * basalt
    col = shade(col, crt)
    save("venera", col, hgt, w, h, 6.0)


def nymora(w=2048, h=1024):
    p, lat, lon = sphere(w, h)
    q = warp(p, 0.9, 11)
    land = norm01(fbm(q, 7, 1.8, 50))
    sea = land < 0.52
    hgt = np.where(sea, 0.0, land - 0.52)
    col = palette(land, [(0, (26, 20, 54)), (0.45, (48, 38, 96)), (0.52, (74, 62, 124)), (0.55, (108, 96, 126)), (0.7, (138, 120, 150)), (0.85, (170, 150, 178)), (1, (220, 210, 230))])
    polar = smooth(np.abs(lat) + (fbm(p, 4, 4.0, 60) - 0.5) * 0.25, np.radians(66), np.radians(74))[:, None]
    col = col * (1 - polar) + np.array([230, 226, 245]) * polar
    clouds = norm01(fbm(warp(p, 1.2, 70) * np.array([1, 1.6, 1], np.float32), 6, 2.5, 80))
    a = np.clip((clouds - 0.55) / 0.3, 0, 1)[:, None] * 0.85
    col = col * (1 - a) + np.array([246, 240, 255]) * a
    rough = np.where(sea, 0.22, 0.85) * (1 - a[:, 0]) + 0.65 * a[:, 0]
    save("nymora", col, hgt + a[:, 0] * 0.05, w, h, 4.0, rough)


def centaurus(w=2048, h=1024):
    p, lat, lon = sphere(w, h)
    # Faixas: ruido esticado na longitude e deslocado por turbulencia.
    turb = fbm(warp(p * np.array([2, 9, 2], np.float32), 0.8, 90), 6, 1.5, 91)
    band = np.sin(lat * 15 + (turb - 0.5) * 5.0) * 0.5 + 0.5
    fine = fbm(p * np.array([3, 30, 3], np.float32), 4, 1.0, 92)
    t = np.clip(band * 0.75 + fine * 0.25, 0, 1)
    col = palette(t, [(0, (120, 72, 40)), (0.25, (190, 132, 78)), (0.5, (232, 204, 156)), (0.7, (214, 170, 112)), (0.85, (246, 232, 204)), (1, (170, 110, 66))])
    # Grande tempestade oval.
    slat, slon = np.radians(-22), np.radians(40)
    dlon = np.angle(np.exp(1j * (lon - slon)))
    e = np.sqrt((dlon / 0.32) ** 2 + ((lat - slat) / 0.13) ** 2)
    storm = np.clip(1 - e, 0, 1)
    swirl = fbm(p * 8 + storm[:, None] * 3, 4, 1.0, 93)
    s = (smooth(storm, 0.0, 0.5))[:, None]
    col = col * (1 - s) + palette(swirl, [(0, (150, 62, 36)), (1, (232, 150, 96))]) * s
    save("centaurus", col, t * 0.3 + storm * 0.2, w, h, 1.5, 0.55 + fine * 0.15)


def glacio(w=2048, h=1024):
    p, lat, lon = sphere(w, h)
    q = warp(p, 0.5, 101)
    ice = norm01(fbm(q, 7, 2.4, 102))
    cracks = fbm(warp(p, 0.3, 103), 6, 3.0, 104, ridged=True)
    crack_mask = smooth(cracks, 0.72, 0.95)
    rock = smooth(norm01(fbm(p, 5, 3.5, 105)), 0.65, 0.94)[:, None] * 0.35
    crt = craters(p, 60, 0.01, 0.06, 106, 0.2)
    hgt = ice * 0.5 - crack_mask * 0.4 + crt
    col = palette(ice, [(0, (150, 180, 206)), (0.5, (206, 224, 238)), (1, (244, 250, 255))])
    col = col * (1 - crack_mask[:, None] * 0.55) + np.array([70, 120, 170]) * crack_mask[:, None] * 0.55
    col = col * (1 - rock) + np.array([110, 116, 126]) * rock
    col = shade(col, crt)
    rough = 0.3 + crack_mask * 0.4 + rock[:, 0] * 1.6
    save("glacio", col, hgt, w, h, 5.0, rough)


def nulus(w=2048, h=1024):
    p, lat, lon = sphere(w, h)
    base = norm01(fbm(warp(p, 0.5, 111), 7, 2.6, 112))
    crt = craters(p, 420, 0.008, 0.16, 113, 0.7)
    hgt = base * 0.6 + crt
    rust = norm01(fbm(p, 5, 2.0, 114))
    col = shade(palette(base, [(0, (34, 28, 28)), (0.5, (82, 62, 56)), (1, (150, 128, 116))]), crt)
    col = col * (1 - rust[:, None] * 0.35) + np.array([130, 60, 36]) * rust[:, None] * 0.35
    save("nulus", col, hgt, w, h, 7.0)


def aster(w=4096, h=2048):
    """Planeta inicial: oceano azul vivo, continentes verdes, desertos perto do equador, gelo nos polos e nuvens."""
    p, lat, lon = sphere(w, h)
    q = warp(p, 0.8, 301)
    land = norm01(fbm(q, 8, 1.7, 302))
    coast = 0.56
    sea = land < coast
    depth = np.clip((coast - land) / coast, 0, 1)
    ocean = palette(depth, [(0, (64, 150, 196)), (0.08, (34, 108, 170)), (0.35, (16, 62, 132)), (1, (8, 30, 82))])
    elev = np.clip((land - coast) / (1 - coast), 0, 1)
    moist = norm01(fbm(p, 5, 2.2, 303))
    alat = np.abs(lat)
    dry = smooth(1 - np.abs(alat - np.radians(24)) / np.radians(14), 0.2, 1.0) * (1 - moist * 0.8)  # cinturao de desertos
    green = palette(elev, [(0, (78, 128, 60)), (0.3, (52, 104, 48)), (0.6, (96, 108, 70)), (0.8, (128, 116, 100)), (1, (226, 226, 230))])
    desert = palette(elev, [(0, (196, 170, 116)), (0.6, (170, 130, 90)), (1, (210, 200, 190))])
    tundra = smooth(alat, np.radians(52), np.radians(64))[:, None]
    lcol = green * (1 - dry[:, None]) + desert * dry[:, None]
    lcol = lcol * (1 - tundra * 0.6) + np.array([150, 150, 140]) * tundra * 0.6
    col = np.where(sea[:, None], ocean, lcol)
    polar = smooth(alat + (fbm(p, 4, 4.0, 304) - 0.5) * 0.18, np.radians(70), np.radians(76))[:, None]
    col = col * (1 - polar) + np.array([236, 242, 248]) * polar
    clouds = norm01(fbm(warp(p, 1.4, 305) * np.array([1, 1.8, 1], np.float32), 7, 2.4, 306))
    a = np.clip((clouds - 0.58) / 0.3, 0, 1)[:, None] * 0.8
    col = col * (1 - a) + np.array([250, 252, 255]) * a
    hgt = np.where(sea, 0.0, elev * 0.8) + a[:, 0] * 0.04
    rough = np.where(sea, 0.15, 0.85) * (1 - polar[:, 0]) + 0.35 * polar[:, 0]
    rough = rough * (1 - a[:, 0]) + 0.65 * a[:, 0]                        # oceano liso, gelo meio, nuvem fosca
    save("aster", col, hgt, w, h, 5.0, rough)


# Luas: rocha com crateras, cada uma com a sua paleta (escuro, meio, claro) e quantidade de crateras.
MOONS = {
    "luna": ((48, 48, 52), (128, 128, 134), (206, 206, 210), 300, 201),
    "calico": ((70, 52, 36), (150, 118, 86), (214, 188, 150), 220, 202),
    "kaelos": ((60, 70, 86), (140, 156, 176), (220, 230, 240), 160, 203),
    "lira": ((60, 44, 70), (138, 116, 150), (214, 200, 222), 200, 204),
    "kiron": ((66, 56, 46), (140, 122, 98), (200, 186, 160), 260, 205),
    "folo": ((50, 60, 70), (118, 132, 146), (196, 208, 218), 240, 206),
    "nesso": ((80, 40, 32), (160, 96, 76), (220, 170, 146), 240, 207),
    "eurito": ((120, 136, 150), (200, 212, 222), (246, 250, 255), 120, 208),
    "sulun": ((26, 26, 28), (72, 70, 72), (140, 136, 134), 320, 209),
}


def moon(name, w=4096, h=2048):  # 4K: vistas de perto ficavam borradas (2026-11-25); o mipmap cuida da distancia
    dark, mid, light, count, seed = MOONS[name]
    p, lat, lon = sphere(w, h)
    base = norm01(fbm(warp(p, 0.4, seed), 6, 2.4, seed + 1))
    maria = smooth(norm01(fbm(p, 4, 1.2, seed + 2)), 0.58, 0.7)[:, None] * 0.3  # manchas escuras grandes
    crt = craters(p, count, 0.01, 0.2, seed + 3, 0.8)
    hgt = base * 0.5 + crt
    col = palette(base, [(0, dark), (0.5, mid), (1, light)]) * (1 - maria)
    col = shade(col, crt)
    save(name, col, hgt, w, h, 6.0)


BODIES = {"aster": aster, "venera": venera, "nymora": nymora, "centaurus": centaurus, "glacio": glacio, "nulus": nulus}

if __name__ == "__main__":
    wanted = sys.argv[1:] or list(BODIES) + list(MOONS)
    for n in wanted:
        if n in BODIES:
            BODIES[n]()
        elif n in MOONS:
            moon(n)

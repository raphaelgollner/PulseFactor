"""Titulos de secao dos posts e da pagina do Pulse Factor, na identidade do jogo (terminal cassette futurism).

Para cada titulo gera, em Docs/Posts/Titulos:
  <id>.png   imagem parada (titulo completo, cursor aceso)
  <id>.gif   animacao: o titulo e digitado letra a letra e o cursor fica piscando

    python Docs/Art/make_post_titles.py
"""
import os

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FONTS = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources", "Fonts")
LOGO = os.path.join(ROOT, "Assets", "_Project", "UI", "Resources", "PulseFactor_Logo_Cassette.png")
OUT = os.path.join(ROOT, "Docs", "Posts", "Titulos")

CREAM, YELLOW, ORANGE, RED = (239, 227, 200), (242, 182, 50), (236, 111, 30), (217, 64, 43)
AMBER, AMBER_DIM, BG = (255, 176, 64), (150, 96, 34), (12, 8, 4)
AB_RED, AB_BLUE = (217, 64, 43), (90, 170, 255)

W, H = 960, 140

# id: (titulo, linha de prompt)
TITLES = {
    "prealpha": ("PRÉ-ALPHA 0.1.0", "PRE-ALPHA 0.1.0 // FIRST BUILD"),
    "alpha1": ("ALPHA 1", "ALPHA 1 // V0.2.0"),
    "exploracao": ("EXPLORAÇÃO", "EXPLORATION"),
    "tau_ceti": ("O SISTEMA TAU CETI", "THE TAU CETI SYSTEM"),
    "voo": ("VOO E DOBRA", "FLIGHT AND WARP"),
    "cockpit": ("COCKPIT", "COCKPIT"),
    "estacoes": ("ESTAÇÕES", "STATIONS"),
    "comercio": ("COMÉRCIO E CONTRATOS", "TRADE AND CONTRACTS"),
    "mineracao": ("MINERAÇÃO", "MINING"),
    "combate": ("COMBATE E LEI", "COMBAT AND LAW"),
    "mundo": ("MUNDO VIVO", "A LIVING SYSTEM"),
    "sobrevivencia": ("SOBREVIVÊNCIA", "SURVIVAL"),
    "naves": ("NAVES E ESTALEIRO", "SHIPS AND SHIPYARD"),
    "visual": ("VISUAL E INTERFACE", "LOOK AND INTERFACE"),
    "identidade": ("NOVA IDENTIDADE", "NEW IDENTITY"),
    "audio": ("ÁUDIO", "AUDIO"),
    "controles": ("CONTROLES", "CONTROLS"),
    "instalar": ("COMO INSTALAR", "HOW TO INSTALL"),
    "bugs": ("ACHOU UM BUG?", "FOUND A BUG?"),
    "historico": ("HISTÓRICO", "VERSION HISTORY"),
    "feedback": ("FEEDBACK", "FEEDBACK"),
}


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


TITLE_FONT = font("ChakraPetch-BoldItalic.ttf", 58)
MONO = font("ShareTechMono-Regular.ttf", 17)


def panel(w=W, h=H):
    img = Image.new("RGB", (w, h), BG)
    d = ImageDraw.Draw(img)
    for y in range(0, h, 3):  # linhas de varredura
        d.line((0, y, w, y), fill=(18, 12, 6))
    d.rectangle((0, 0, w - 1, h - 1), outline=AMBER_DIM)
    # cantos acesos
    for (x, y, dx, dy) in ((0, 0, 1, 1), (w - 1, 0, -1, 1), (0, h - 1, 1, -1), (w - 1, h - 1, -1, -1)):
        d.line((x, y, x + 18 * dx, y), fill=AMBER, width=2)
        d.line((x, y, x, y + 18 * dy), fill=AMBER, width=2)
    return img


def stripes(d, x, y, width):
    for i, c in enumerate((CREAM, YELLOW, ORANGE, RED)):
        d.rectangle((x, y + i * 6, x + int(width * (1 - i * 0.07)), y + i * 6 + 3), fill=c)


def title_text(img, text, x, y):
    # aberracao cromatica: vermelho a esquerda, azul a direita, creme por cima (como o logo)
    d = ImageDraw.Draw(img)
    d.text((x - 2, y), text, font=TITLE_FONT, fill=AB_RED)
    d.text((x + 2, y), text, font=TITLE_FONT, fill=AB_BLUE)
    d.text((x, y), text, font=TITLE_FONT, fill=CREAM)


def frame(title, prompt, chars, cursor_on, prompt_chars=None):
    img = panel()
    d = ImageDraw.Draw(img)
    p = prompt if prompt_chars is None else prompt[:prompt_chars]
    d.text((26, 14), "> " + p, font=MONO, fill=AMBER)  # subtitulo em ingles (pagina bilingue)
    d.text((W - 26, 14), "PULSE FACTOR", font=MONO, fill=AMBER_DIM, anchor="ra")
    shown = title[:chars]
    tx, ty = 26, 34
    title_text(img, shown, tx, ty)
    end = tx + (d.textlength(shown, font=TITLE_FONT) if shown else 0)
    if cursor_on:
        d.rectangle((end + 10, ty + 14, end + 26, ty + 62), fill=AMBER)
    full = d.textlength(title, font=TITLE_FONT)
    stripes(d, 26, H - 30, max(int(full) + 60, 260))
    return img


def make(key, title, prompt):
    still = frame(title, prompt, len(title), True)
    still.save(os.path.join(OUT, key + ".png"))
    frames, durations = [], []
    for i in range(0, len(prompt) + 1, 3):  # prompt aparece rapido
        frames.append(frame(title, prompt, 0, True, i)); durations.append(30)
    for i in range(1, len(title) + 1):  # titulo digitado
        frames.append(frame(title, prompt, i, True)); durations.append(70)
    for k in range(6):  # cursor piscando
        frames.append(frame(title, prompt, len(title), k % 2 == 1)); durations.append(450)
    pal = [f.convert("P", palette=Image.ADAPTIVE, colors=64) for f in frames]
    pal[0].save(os.path.join(OUT, key + ".gif"), save_all=True, append_images=pal[1:], duration=durations, loop=0, optimize=True)


def make_header():
    """Cabecalho da pagina: logo do jogo num painel de terminal, com a frase digitada."""
    w, h = 960, 300
    tagline = "PILOTO INDEPENDENTE // INDEPENDENT PILOT"
    logo = Image.open(LOGO).convert("RGBA")
    scale = 760 / logo.width
    logo = logo.resize((760, int(logo.height * scale)), Image.LANCZOS)

    def hframe(chars, cursor_on):
        img = panel(w, h)
        img.paste(logo, ((w - logo.width) // 2, 34), logo)
        d = ImageDraw.Draw(img)
        d.text((26, 14), "> TAU CETI // FRONTEIRA", font=MONO, fill=AMBER)
        d.text((w - 26, 14), "ALPHA 1", font=MONO, fill=AMBER_DIM, anchor="ra")
        shown = tagline[:chars]
        ty = h - 44
        tw = d.textlength(tagline, font=MONO)
        tx = (w - tw) / 2
        d.text((tx, ty), shown, font=MONO, fill=CREAM)
        if cursor_on:
            end = tx + d.textlength(shown, font=MONO)
            d.rectangle((end + 6, ty + 2, end + 16, ty + 20), fill=AMBER)
        return img

    hframe(len(tagline), True).save(os.path.join(OUT, "pulse_factor.png"))
    frames, durations = [], []
    for i in range(0, len(tagline) + 1, 2):
        frames.append(hframe(i, True)); durations.append(45)
    for k in range(6):
        frames.append(hframe(len(tagline), k % 2 == 1)); durations.append(450)
    pal = [f.convert("P", palette=Image.ADAPTIVE, colors=128) for f in frames]
    pal[0].save(os.path.join(OUT, "pulse_factor.gif"), save_all=True, append_images=pal[1:], duration=durations, loop=0, optimize=True)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    make_header()
    for key, (title, prompt) in TITLES.items():
        make(key, title, prompt)
    print("ok:", len(TITLES) + 1, "titulos em", OUT)

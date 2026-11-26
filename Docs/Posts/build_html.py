"""Monta o HTML da pagina do itch.io e dos dois posts (devlog) a partir dos textos e do mapa de imagens.

Entrada: Docs/Posts/itch_images.json  { "arquivo.gif": "https://img.itch.zone/..." }
Saida:   Docs/Posts/html/pagina.html, post_prealpha.html, post_alpha1.html

    python Docs/Posts/build_html.py
"""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
IMG = json.load(open(os.path.join(HERE, "itch_images.json"), encoding="utf-8"))
FEEDBACK = os.environ.get("PF_FEEDBACK", "")


def img(name):
    return f'<p><img src="{IMG[name]}"></p>'


OLD = False  # ligado so enquanto gera o post do Pre-Alpha (titulos na identidade antiga)


def title(key, old=False):
    return img(("old_" if (old or OLD) else "") + key + ".gif")


def section(key, pt, en, shots=(), old=False):
    out = [title(key, old), "<ul>" + "".join(f"<li>{x}</li>" for x in pt) + "</ul>"]
    if en:
        out.append(f"<p><em>{en}</em></p>")
    out += [img(s) for s in shots]
    return "\n".join(out)


def controls(rows):
    body = "".join(f"<tr><td><strong>{k}</strong></td><td>{v}</td></tr>" for k, v in rows)
    return f"<table><tbody>{body}</tbody></table>"


CONTROLS_NOW = [
    ("Mouse", "mirar e pilotar / aim and steer"), ("W / S", "acelerar e frear / throttle"),
    ("A / D", "andar de lado / strafe"), ("Espaço / Ctrl", "subir e descer / up and down"),
    ("Q / E", "girar / roll"), ("Shift", "boost"), ("C", "cruzeiro / cruise"), ("X", "parar / full stop"),
    ("T", "marcar alvo / target"), ("J", "dobra / warp"), ("L", "pedir pouso / request docking"),
    ("F", "terminal da estação / station terminal"), ("M", "mapa / map"), ("V", "trocar a câmera / camera"),
    ("U", "armas / weapons"), ("Esc", "menu, manual e controles / menu, manual and controls"),
]

CONTROLS_PRE = [
    ("Mouse", "mirar e pilotar / aim and steer"), ("W / S", "acelerar e frear / throttle"),
    ("A / D", "andar de lado / strafe"), ("Espaço / C", "subir e descer / up and down"),
    ("Q / E", "girar / roll"), ("Shift", "boost"), ("T", "marcar alvo / target"), ("J", "dobra / warp"),
    ("L", "pedir pouso / request docking"), ("F", "terminal da estação / station terminal"),
    ("M", "mapa / map"), ("V", "trocar a câmera / camera"), ("U", "armas / weapons"),
]

INSTALL = ('<p>Descompacte o zip e abra o <strong>PulseFactor.exe</strong>. Se o Windows avisar que protegeu o computador, '
           'clique em <strong>Mais informações → Executar assim mesmo</strong> (o jogo não é assinado).</p>'
           '<p><em>Unzip and open PulseFactor.exe. If Windows complains, click "More info" → "Run anyway" (the game isn\'t signed).</em></p>')

BUGS = ('<p>Conte o que você estava fazendo, o que aconteceu, e mande o arquivo <strong>Player.log</strong>, que fica em '
        '<code>%USERPROFILE%\\AppData\\LocalLow\\R4zz0r Game Studio\\PulseFactor</code>.</p>'
        '<p><em>Tell us what you were doing and what happened, and send the Player.log file from the folder above.</em></p>')


def feedback():
    if not FEEDBACK:
        return ""
    return (title("feedback") + f'<p>Problemas e sugestões são muito bem-vindos: <a href="{FEEDBACK}">formulário de feedback</a> '
            f'ou um comentário aqui na página.</p><p><em>Bug reports and suggestions are very welcome: '
            f'<a href="{FEEDBACK}">feedback form</a> or a comment on this page.</em></p>')


def page():
    p = [
        title("pulse_factor"),
        "<h2>ALPHA 1 — v0.1.0</h2>",
        "<p>Espere bugs e coisas provisórias: nada aqui é final. Problemas e sugestões são muito bem-vindos!</p>",
        "<p><em>Expect bugs and placeholders: nothing here is final. Feedback is very welcome!</em></p>",
        "<p><strong>Pulse Factor</strong> é um jogo espacial de comércio, mineração e combate no sistema Tau Ceti, "
        "com cara de computador dos anos 80. Você acabou de recuperar a sua nave velha: agora é arranjar contratos, "
        "juntar créditos e ver até onde ela te leva. Só não arranje encrenca.</p>",
        "<p><em>Pulse Factor is a space trading, mining and combat game in the Tau Ceti system, with the look of an 80s "
        "computer. You just got your old ship back: grab some contracts, make some credits and see how far she takes you. "
        "Just stay out of trouble.</em></p>",
        img("a1_01_menu_alpha1.jpg"),
        section("exploracao",
                ["O sistema Tau Ceti, com 7 setores para explorar.", "Portais de salto gigantes entre os setores.",
                 "Planetas, luas e estações em movimento.", "Cada setor com o seu céu e a sua trilha sonora."],
                "Explore the Tau Ceti system: 7 sectors linked by giant jump gates, moving planets, moons and stations, "
                "and a sky and soundtrack for every sector.",
                ["a1_05_planetas_tau_ceti.jpg", "a1_03_mapa_tau_ceti.jpg"]),
        section("voo",
                ["Pilote de dentro do cockpit ou em terceira pessoa.", "Use a dobra para cruzar o setor em segundos.",
                 "Dobra guiada: escolha o destino e a nave leva você até lá."],
                "Fly from the cockpit or in third person, and warp across a sector in seconds. "
                "Guided warp takes you straight to your destination.",
                ["a1_14_terceira_pessoa.jpg", "a1_13_dobra_guiada_viajando.jpg"]),
        section("cockpit",
                ["Cockpit com 3 telas: contatos e contratos, radar e status da nave.", "Alertas de perigo bem à sua frente."],
                "A cockpit with 3 screens (contacts and contracts, radar, ship status) and danger alerts right in front of you.",
                ["a1_15_cockpit_3_telas.jpg"]),
        section("estacoes",
                ["Quatro corporações: Nova Technology, Magna Hauling Co., Atlas Universal e Federação.",
                 "Peça permissão, entre na fila e pouse na sua doca.", "Cada corporação com estações no seu próprio estilo."],
                "Four corporations, each with stations in its own style. Request docking, wait in line and land on your pad.",
                ["a1_07_estacao_magna.jpg", "a1_08_estacao_nova_gollner.jpg", "a1_11_boas_vindas_estacao.jpg"]),
        section("comercio",
                ["Cada estação tem o seu estoque, a sua demanda e os seus preços.", "Contratos de entrega, de requisição e de caça a piratas.",
                 "Ganhe reputação com as corporações e consiga descontos."],
                "Every station has its own stock, demand and prices. Take delivery, requisition and pirate hunt contracts, "
                "and earn reputation for discounts.",
                ["a1_21_terminal_mercado.jpg", "a1_22_terminal_contratos.jpg"]),
        section("mineracao",
                ["Minere asteroides com o laser e venda o minério."],
                "Mine asteroids with your laser and sell the ore.",
                ["a1_27_campo_de_asteroides.jpg"]),
        section("combate",
                ["Piratas, patrulhas e naves de todo tipo cruzando o sistema.", "Armas de energia e balísticas, escudo e casco.",
                 "Atacar inocentes tem consequências: multas, reputação perdida e estações fechadas para você.",
                 "Perto de estações e portais ninguém dispara."],
                "Pirates, patrols and all kinds of traffic. Energy and ballistic weapons, shields and hull. "
                "Attacking innocents has consequences, and nobody fires near stations and gates.",
                ["a1_26_combate.jpg"]),
        section("sobrevivencia",
                ["Fique de olho no combustível e na munição.", "Tanque vazio? Chame o socorro, mesmo que fique devendo."],
                "Watch your fuel and ammo. Out of fuel? Call for rescue, even if it leaves you in debt.",
                ["a1_23_terminal_servicos_combustivel.jpg"]),
        section("naves",
                ["18 modelos de nave.", "Pinte a sua nave e monte uma frota de até 15.", "Troque as armas no estaleiro.",
                 "Traga as suas naves de outras estações."],
                "18 ship models. Paint your ship, swap weapons at the shipyard and build a fleet of up to 15.",
                ["a1_24_terminal_estaleiro.jpg"]),
        section("visual",
                ["Identidade retrô dos anos 80, com interface de terminal em fósforo verde ou âmbar.", "Manual de voo dentro do jogo."],
                "An 80s retro look, with a terminal interface in green or amber phosphor, and an in-game flight manual.",
                ["a1_19_fosforo_verde_mapa.jpg", "a1_02_tela_de_carregamento.jpg"]),
        title("controles"), controls(CONTROLS_NOW),
        title("instalar"), INSTALL,
        title("bugs"), BUGS,
        feedback(),
        title("historico"),
        "<ul><li><strong>ALPHA 1 (v0.1.0)</strong>: o sistema Tau Ceti, a nova identidade visual, combustível, lei e muito mais. "
        "<em>The Tau Ceti system, a new look, fuel, law and much more.</em></li>"
        "<li><strong>Pré-Alpha (v0.0.1)</strong>: a primeira build. <em>The first build.</em></li></ul>",
        "<p>Veja os detalhes de cada versão no devlog abaixo. <em>See the devlog below for each version.</em></p>",
    ]
    return "\n".join(x for x in p if x)


def post_prealpha():
    p = [
        title("prealpha"),
        "<p>Chegou a primeira build jogável do <strong>Pulse Factor</strong>! 🚀 Ainda é uma versão de desenvolvimento, com muita "
        "coisa provisória, mas o coração do jogo já está aqui: pilotar, viajar entre setores, docar em estações, comerciar, minerar "
        "e enfrentar piratas.</p>",
        "<p><em>The first playable build of Pulse Factor is here! It's a development version with lots of placeholders, "
        "but the heart of the game is already in: flying, travelling between sectors, docking, trading, mining and fighting pirates.</em></p>",
        img("pa_01_menu.jpg"),
        section("voo", ["Pilote de dentro do cockpit ou em terceira pessoa.", "Use a dobra para cruzar o setor em segundos."],
                "Fly from the cockpit or in third person, and warp across a sector in seconds.",
                ["pa_02_voo_terceira_pessoa.jpg", "pa_03_cockpit.jpg"]),
        section("exploracao", ["Quatro setores: Aster, Venera, Centaurus e Cinturão Interno.", "Portais de salto gigantes entre eles.",
                               "Mapa do sistema e de cada setor."],
                "Four sectors linked by giant jump gates, with a system map and a map for each sector.",
                ["pa_04_mapa_do_sistema.jpg", "pa_05_mapa_setor_aster.jpg"]),
        section("estacoes", ["Estações e postos avançados por todo o sistema.", "Peça permissão, entre na fila e pouse na sua doca."],
                "Stations and outposts all over the system. Request docking, wait in line and land on your pad.",
                ["pa_06_docagem.jpg"]),
        section("comercio", ["Cada estação tem o seu estoque, a sua demanda e os seus preços.", "Contratos de entrega e de requisição.",
                             "Quatro corporações, e a reputação com elas dá descontos.", "Minere asteroides e venda o minério."],
                "Every station has its own stock, demand and prices. Take contracts, earn reputation with four corporations and mine asteroids.",
                ["pa_07_terminal_mercado.jpg", "pa_08_terminal_contratos.jpg"]),
        section("naves", ["Monte e pinte a sua nave no estaleiro.", "Guarde até 15 naves nas estações."],
                "Build and paint your ship at the shipyard, and keep up to 15 ships at stations."),
        section("mundo", ["Naves de todo tipo cruzando o sistema, fazendo fila nas estações como você.", "Piratas, patrulhas e combate com escudo e casco."],
                "All kinds of ships travelling the system and queueing at stations like you. Pirates, patrols and combat."),
        title("controles"), controls(CONTROLS_PRE),
        "<p>Obrigado por testar! Bons voos, piloto. 👨‍🚀 <em>Thanks for playing! Fly safe, pilot.</em></p>",
    ]
    return "\n".join(x for x in p if x)


def post_alpha1():
    p = [
        title("alpha1"),
        "<p>O <strong>Pulse Factor</strong> saiu do Pré-Alpha! 🚀 O ALPHA 1 traz um sistema solar inteiro, planetas, luas e estações "
        "em movimento, uma cara nova inspirada nos computadores dos anos 80, e regras de sobrevivência e de lei que dão peso às suas "
        "escolhas. Tudo o que existia antes continua aqui, melhorado.</p>",
        "<p><em>Pulse Factor is out of Pre-Alpha! ALPHA 1 brings a whole solar system, moving planets, moons and stations, a new 80s "
        "computer look, and survival and law rules that make your choices matter.</em></p>",
        img("a1_01_menu_alpha1.jpg"),
        section("tau_ceti", ["Sete setores: Aster, Venera, Nulus, Centaurus, Glacio, Nymora e Cinturão Interno.",
                             "Planetas girando, luas em órbita e estações acompanhando o seu planeta.",
                             "Cada setor com o seu céu e a sua trilha sonora."],
                "Seven sectors, spinning planets, orbiting moons and stations, and a sky and soundtrack for each sector.",
                ["a1_03_mapa_tau_ceti.jpg", "a1_05_planetas_tau_ceti.jpg", "a1_06_lua_luna.jpg"]),
        section("estacoes", ["Estações novas, cada uma no estilo da sua corporação.", "Boas-vindas ao docar, como um terminal antigo conectando."],
                "New stations in each corporation's style, and a retro terminal welcome when you dock.",
                ["a1_07_estacao_magna.jpg", "a1_08_estacao_nova_gollner.jpg", "a1_11_boas_vindas_estacao.jpg"]),
        section("voo", ["Dobra guiada: escolha o destino e a nave leva você até lá.", "Câmera em terceira pessoa nova, com mais sensação de velocidade.",
                        "Piloto automático de cruzeiro."],
                "Guided warp, a new third-person camera with a better sense of speed, and cruise control.",
                ["a1_12_dobra_guiada_alinhando.jpg", "a1_13_dobra_guiada_viajando.jpg"]),
        section("cockpit", ["Cockpit com 3 telas: contatos e contratos, radar e status da nave.", "Alertas de perigo bem à sua frente."],
                "A cockpit with 3 screens and danger alerts right in front of you.",
                ["a1_15_cockpit_3_telas.jpg", "a1_17_tela_status.jpg"]),
        section("identidade", ["Logo nova e logos para cada corporação.", "Interface de terminal, em fósforo verde ou âmbar.",
                               "Manual de voo dentro do jogo."],
                "A new logo and corporation logos, a terminal interface in green or amber phosphor, and an in-game flight manual.",
                ["a1_02_tela_de_carregamento.jpg", "a1_19_fosforo_verde_mapa.jpg"]),
        section("sobrevivencia", ["Fique de olho no combustível e na munição.", "Tanque vazio? Chame o socorro, mesmo que fique devendo."],
                "Watch your fuel and ammo. Out of fuel? Call for rescue, even if it leaves you in debt.",
                ["a1_23_terminal_servicos_combustivel.jpg"]),
        section("combate", ["Atacar inocentes tem consequências: multas, reputação perdida e estações fechadas para você.",
                            "Perto de estações e portais ninguém dispara.", "Contratos de caça a piratas."],
                "Attacking innocents brings fines, lost reputation and closed stations. Nobody fires near stations and gates. "
                "New pirate hunt contracts.",
                ["a1_26_combate.jpg", "a1_18_alerta_armisticio.jpg"]),
        section("naves", ["18 modelos de nave, e uma nave inicial nova: a Pioneer.", "Troque as armas no estaleiro.",
                          "Traga as suas naves de outras estações."],
                "18 ship models and a new starter ship, the Pioneer. Swap weapons and bring your ships over from other stations.",
                ["a1_24_terminal_estaleiro.jpg"]),
        section("audio", ["Trilha sonora no menu e no jogo.", "Sons novos na interface."],
                "A soundtrack in the menu and in game, and new interface sounds."),
        "<p>Ainda é uma versão alpha: espere bugs e coisas provisórias. Achou algum? Conte o que estava fazendo, o que aconteceu, e mande "
        "o arquivo <strong>Player.log</strong> (o caminho está no LEIA-ME).</p>",
        "<p><em>Still an alpha: expect bugs and placeholders. Found one? Tell us what happened and send the Player.log file.</em></p>",
        "<p>Bons voos, piloto! 👨‍🚀</p>",
    ]
    return "\n".join(x for x in p if x)


if __name__ == "__main__":
    out = os.path.join(HERE, "html")
    os.makedirs(out, exist_ok=True)
    for name, fn in (("pagina", page), ("post_prealpha", post_prealpha), ("post_alpha1", post_alpha1)):
        OLD = name == "post_prealpha"
        with open(os.path.join(out, name + ".html"), "w", encoding="utf-8") as f:
            f.write(fn())
    print("ok")

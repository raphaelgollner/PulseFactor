using System.Collections.Generic;

namespace PulseFactor
{
    // Textos novos que ainda nao foram para as String Tables (chave -> pt-BR, en). O Loc consulta aqui
    // primeiro, entao eles funcionam sem regerar as tabelas; ao regerar, podem migrar para o LocalizationSeed.
    public static class LocExtra
    {
        static readonly Dictionary<string, (string pt, string en)> strings = new()
        {
            ["hud.g_shield"] = ("ESCUDO", "SHIELD"),
            ["hud.g_hull"] = ("CASCO", "HULL"),
            ["hud.g_boost"] = ("BOOST", "BOOST"),
            ["hud.g_energy"] = ("ENERGIA", "ENERGY"),
            ["hud.group_primary"] = ("LMB", "LMB"),
            ["hud.group_secondary"] = ("RMB", "RMB"),
            ["hud.cargo_short"] = ("CARGA", "CARGO"),
            ["hud.credits_short"] = ("{0} cr", "{0} cr"),
            ["hud.landing"] = ("POUSO AUTOMÁTICO", "AUTOMATIC LANDING"),

            ["settings.volume"] = ("VOLUME GERAL", "MASTER VOLUME"),
            ["settings.volume_sfx"] = ("EFEITOS", "EFFECTS"),
            ["settings.volume_ui"] = ("INTERFACE", "INTERFACE"),
            ["settings.volume_music"] = ("MÚSICA", "MUSIC"),
            ["loading.title"] = ("CARREGANDO", "LOADING"),
            ["msg.out_of_ammo"] = ("Sem munição: recarregue em qualquer estação.", "Out of ammo: rearm at any station."),
            ["terminal.service_ok"] = ("OK", "OK"),
            ["terminal.fuel_cost"] = ("Tanque {0}% — {1} cr para encher", "Tank {0}% — {1} cr to fill"),
            ["terminal.do_refuel"] = ("REABASTECER", "REFUEL"),
            ["msg.refueled"] = ("Tanque cheio (−{0} cr)", "Tank full (−{0} cr)"),
            ["msg.fuel_25"] = ("Combustível em 25%.", "Fuel at 25%."),
            ["msg.fuel_10"] = ("Combustível em 10%: procure uma estação.", "Fuel at 10%: find a station."),
            ["msg.fuel_0"] = ("Sem combustível: propulsores desligados.", "Out of fuel: thrusters offline."),
            ["hud.g_fuel"] = ("COMB", "FUEL"),
            ["hud.warp_cooldown"] = ("DOBRA EM RECARGA {0} s", "WARP COOLDOWN {0} s"),
            ["msg.warp_cooldown"] = ("Dobra em recarga: {0} s.", "Warp cooling down: {0} s."),
            ["notice.fuel_empty"] = ("SEM COMBUSTÍVEL — chame o socorro no menu (Esc) ou na aba Contratos", "OUT OF FUEL — call for rescue from the menu (Esc) or the Contracts tab"),
            ["pause.rescue"] = ("CHAMAR SOCORRO", "CALL FOR RESCUE"),
            ["cp.rescue"] = ("Sem combustível", "Out of fuel"),
            ["cp.rescue_call"] = ("SOCORRO", "RESCUE"),
            ["cp.debt"] = ("Dívida: {0} cr — pagar em", "Debt: {0} cr — pay at"),
            ["msg.rescue_paid"] = ("Socorro: −{0} cr, rebocado até {1}.", "Rescue: −{0} cr, towed to {1}."),
            ["msg.rescue_debt"] = ("Socorro: −{0} cr e dívida de {1} cr, a pagar em {2}.", "Rescue: −{0} cr and a {1} cr debt, payable at {2}."),
            ["terminal.debt"] = ("Dívida do socorro: {0} cr", "Rescue debt: {0} cr"),
            ["terminal.pay"] = ("PAGAR", "PAY"),
            ["terminal.locked_debt"] = ("Com a dívida em aberto, esta estação só libera contratos.", "With the debt open, this station only offers contracts."),
            ["msg.debt_paid"] = ("Dívida paga (−{0} cr).", "Debt paid (−{0} cr)."),
            ["loading.boot"] = ("> MONTANDO SISTEMA ESTELAR...", "> MOUNTING STAR SYSTEM..."),

            ["terminal.ship"] = ("NAVE", "SHIP"),
            ["terminal.hangar"] = ("HANGAR", "HANGAR"),

            // Paineis da nave (2026-11-22)
            ["cp.header"] = ("{0} — {1}", "{0} — {1}"),
            ["cp.tab_feed"] = ("FEED", "FEED"),
            ["cp.tab_contacts"] = ("CONTATOS", "CONTACTS"),
            ["cp.tab_contracts"] = ("CONTRATOS", "CONTRACTS"),
            ["cp.tab_reputation"] = ("REPUTAÇÃO", "REPUTATION"),
            ["cp.tab_status"] = ("STATUS", "STATUS"),
            ["cp.tab_weapons"] = ("ARMAMENTO", "WEAPONS"),
            ["cp.tab_inventory"] = ("INVENTÁRIO", "INVENTORY"),
            ["cp.tab_systems"] = ("SISTEMAS", "SYSTEMS"),
            ["cp.standby_left"] = ("[4] PAINEL EXTERNO", "[4] EXTERNAL PANEL"),
            ["cp.standby_right"] = ("[5] PAINEL INTERNO", "[5] INTERNAL PANEL"),
            ["cp.footer_target"] = ("Alvo: {0} · {1}", "Target: {0} · {1}"),
            ["cp.footer_no_target"] = ("Sem alvo", "No target"),
            ["cp.range"] = ("Alcance {0}  [R]", "Range {0}  [R]"),
            ["cp.range_sector"] = ("Alcance: setor", "Range: sector"),
            ["cp.feed_empty"] = ("Nenhuma mensagem ainda", "No messages yet"),
            ["cp.no_contacts"] = ("Nada no alcance do scanner", "Nothing in scanner range"),
            ["cp.mark"] = ("MARCAR", "TARGET"),
            ["cp.marked"] = ("ALVO", "TARGETED"),
            ["cp.request_dock"] = ("PEDIR POUSO", "REQUEST DOCK"),
            ["cp.route"] = ("ROTA", "ROUTE"),
            ["cp.routed"] = ("NA ROTA", "ROUTED"),
            ["cp.rep_value"] = ("{0}  ({1}% desc.)", "{0}  ({1}% off)"),
            ["cp.cargo"] = ("Carga", "Cargo"),
            ["cp.cargo_value"] = ("{0}/{1} t", "{0}/{1} t"),
            ["cp.cargo_reserved"] = ("{0} t ({1} em contrato)", "{0} t ({1} on contract)"),
            ["cp.warp"] = ("Dobra", "Warp"),
            ["cp.toggle_key"] = ("[{0}]", "[{0}]"),
            ["cp.sys_guided"] = ("Dobra guiada", "Guided warp"),
            ["cp.sys_markers"] = ("Marcadores no HUD", "HUD markers"),
            ["cp.sys_weapons"] = ("Armas", "Weapons"),
            ["cp.on"] = ("LIGADA", "ON"),
            ["cp.off"] = ("DESLIGADA", "OFF"),
            ["cp.armed"] = ("LIBERADAS", "ARMED"),
            ["cp.locked"] = ("TRAVADAS", "LOCKED"),
            ["msg.radar_range"] = ("Alcance do radar: {0}", "Radar range: {0}"),

            // Dobra guiada
            ["hud.guided_ready"] = ("DOBRA GUIADA PRONTA [J]", "GUIDED WARP READY [J]"),
            ["hud.guided_aligning"] = ("ALINHANDO {0}%", "ALIGNING {0}%"),
            ["hud.guided_charging"] = ("CARREGANDO DOBRA {0}%", "CHARGING WARP {0}%"),
            ["hud.guided_travel"] = ("DOBRA GUIADA   [segure J] cancelar", "GUIDED WARP   [hold J] cancel"),
            ["hud.guided_title"] = ("DOBRA GUIADA → {0}", "GUIDED WARP → {0}"),
            ["hud.guided_align"] = ("ALINHAMENTO", "ALIGNMENT"),
            ["hud.guided_align_off"] = ("MIRE NO ALVO", "AIM AT TARGET"),
            ["hud.guided_charge"] = ("CARGA", "CHARGE"),
            ["hud.guided_info_hold"] = ("Segure J para cancelar", "Hold J to cancel"),
            ["hud.guided_info_travel"] = ("Faltam {0} · {1}   [segure J] cancelar", "{0} to go · {1}   [hold J] cancel"),
            ["hud.guided_cancelled"] = ("DOBRA CANCELADA", "WARP CANCELLED"),
            ["msg.guided_align"] = ("Dobra guiada: mire em {0}", "Guided warp: aim at {0}"),
            ["msg.guided_charge"] = ("Alinhado. Carregando a dobra…", "Aligned. Charging warp…"),
            ["msg.guided_travel"] = ("Dobra guiada para {0}", "Guided warp to {0}"),
            ["msg.guided_gate"] = ("Chegou ao {0}. Atravesse e acione a dobra de novo.", "Reached {0}. Jump through and warp again."),

            // Mapa de Tau Ceti
            ["map.title_system"] = ("SISTEMA {0}", "{0} SYSTEM"),
            ["map.title_sector"] = ("{0} — {1}", "{0} — {1}"),
            ["map.hint_overview"] = ("Clique ou role sobre um setor para ampliar • passe o mouse para ver os nomes • M ou Esc fecha", "Click or scroll over a sector to zoom in • hover to see names • M or Esc closes"),
            ["map.hint_sector"] = ("Role para aproximar • arraste para mover • clique num ponto • role para trás em 1x para voltar ao sistema", "Scroll to zoom • drag to pan • click a point • scroll back at 1x to return to the system"),
            ["map.top_location"] = ("LOCALIZAÇÃO", "LOCATION"),
            ["map.top_ship"] = ("NAVE", "SHIP"),
            ["map.top_credits"] = ("CRÉDITOS", "CREDITS"),
            ["map.top_time"] = ("HORA", "TIME"),
            ["map.search_title"] = ("BUSCAR", "SEARCH"),
            ["map.search_hint"] = ("Digite o nome de um planeta, lua, estação ou campo.", "Type the name of a planet, moon, station or field."),
            ["map.search_none"] = ("Nada encontrado.", "Nothing found."),
            ["map.contracts_title"] = ("CONTRATOS ATIVOS", "ACTIVE CONTRACTS"),
            ["map.route_set"] = ("TRAÇAR ROTA", "PLOT ROUTE"),
            ["map.route_active"] = ("ROTA ATIVA", "ROUTE ACTIVE"),
            ["map.route_short"] = ("ROTA", "ROUTE"),
            ["map.view"] = ("VER NO MAPA", "SHOW ON MAP"),
            ["map.view_short"] = ("VER", "SHOW"),
            ["map.gate_to"] = ("Portal → {0}", "Gate → {0}"),
            ["map.kind_planet"] = ("Planeta", "Planet"),
            ["map.kind_moon"] = ("Lua", "Moon"),
            ["map.kind_station"] = ("Estação", "Station"),
            ["map.kind_field"] = ("Campo", "Field"),
            ["map.height_plane"] = ("No plano do planeta", "On the planet's plane"),
            ["map.height_above"] = ("▲ {0}° acima do plano", "▲ {0}° above the plane"),
            ["map.height_below"] = ("▼ {0}° abaixo do plano", "▼ {0}° below the plane"),

            // Temas da interface
            ["settings.theme"] = ("INTERFACE", "INTERFACE"),
            ["theme.classic"] = ("Clássica", "Classic"),
            ["theme.crt"] = ("Terminal CRT", "CRT Terminal"),
            ["settings.phosphor"] = ("COR DO FÓSFORO", "PHOSPHOR COLOR"),
            ["phosphor.green"] = ("Verde", "Green"),
            ["phosphor.amber"] = ("Âmbar", "Amber"),

            // Tela de boas-vindas da estacao
            ["welcome.line1"] = ("> CONECTANDO A {0}...", "> CONNECTING TO {0}..."),
            ["welcome.line2"] = ("> {0} · LINK SEGURO", "> {0} · SECURE LINK"),
            ["welcome.line3"] = ("> ACESSO AUTORIZADO", "> ACCESS GRANTED"),
            ["welcome.hello"] = ("BEM-VINDO À", "WELCOME TO"),

            // Manual de voo (Como jogar), uma secao por pagina
            ["manual.section"] = ("SEÇÃO {0:00}/{1:00} — {2}", "SECTION {0:00}/{1:00} — {2}"),
            ["manual.prev"] = ("◄ ANTERIOR", "◄ PREVIOUS"),
            ["manual.next"] = ("PRÓXIMA ►", "NEXT ►"),
            ["howto.text"] = ("IR AOS LUGARES\nMarque um alvo com T (mire perto dele) ou trace uma rota no mapa (M). Aperte J: na dobra guiada, mire no alvo até encher a barra de ALINHAMENTO (5 s); depois a CARGA enche (10 s) e a nave viaja sozinha, contornando planetas. Durante a viagem você só move a câmera. Segure J para cancelar.\n\nOUTROS SETORES\nSe o destino está em outro setor, a dobra guiada vai até o portal do caminho. Atravesse o portal e acione a dobra de novo. No painel interno (5 > SISTEMAS) dá para trocar para a dobra manual, com níveis em W/S.\n\nMAPA (M)\nO sistema Tau Ceti com os setores em volta da estrela. Clique ou role sobre um setor para ampliar. À esquerda, a busca traça rotas; à direita, seus contratos. Os nomes aparecem passando o mouse.\n\nBLOQUEIO DE MASSA\nPerto de estações e portais (2 km) e de planetas e luas, a dobra não funciona. Afaste-se para entrar em dobra.\n\nDOCAGEM\nA menos de 2 km de uma estação, aperte L. Siga até a plataforma indicada; em cima dela o pouso é automático. No terminal, DECOLAR sai da estação.\n\nPAINÉIS DA NAVE\n4 abre o painel externo (feed, contatos, contratos, reputação) e 5 o interno (status, armamento, inventário, sistemas). A roda do mouse troca a aba; segurar a tecla ou Esc fecha. R muda o alcance do radar.\n\nCOMÉRCIO E CONTRATOS\nCada estação vende o que produz e paga mais pelo que tem pouco (veja Estoque e Demanda no MERCADO). Contratos pagam para levar carga de uma estação para outra e dão reputação com a corporação.\n\nMINERAÇÃO\nLibere os encaixes (U) e segure o botão do laser num asteroide com recurso. Os campos ficam marcados no mapa.\n\nCOMBATE\nU libera as armas. Piratas rondam campos de asteroides longe das estações. O escudo regenera; o casco se repara na estação.\n\nNAVES\nNo ESTALEIRO (Gollner, Federal de Aster, Central do Cinturão, Anel Ptolemy, Doca Folo e postos militares) você compra naves e troca peças, cores e armas.",
                "GETTING AROUND\nMark a target with T (aim close to it) or plot a route on the map (M). Press J: with guided warp, aim at the target until the ALIGNMENT bar fills (5 s); then the CHARGE bar fills (10 s) and the ship travels by itself, going around planets. While travelling you only move the camera. Hold J to cancel.\n\nOTHER SECTORS\nIf the destination is in another sector, guided warp takes you to the gate on the way. Fly through the gate and warp again. In the internal panel (5 > SYSTEMS) you can switch to manual warp, with levels on W/S.\n\nMAP (M)\nThe Tau Ceti system with its sectors around the star. Click or scroll over a sector to zoom in. On the left, search plots routes; on the right, your contracts. Names show on hover.\n\nMASS LOCK\nNear stations and gates (2 km) and near planets and moons, warp doesn't work. Move away to warp.\n\nDOCKING\nWithin 2 km of a station, press L. Fly to the assigned pad; above it the landing is automatic. In the terminal, LAUNCH leaves the station.\n\nSHIP PANELS\n4 opens the external panel (feed, contacts, contracts, reputation) and 5 the internal one (status, weapons, inventory, systems). The mouse wheel switches tabs; hold the key or press Esc to close. R changes the radar range.\n\nTRADE AND CONTRACTS\nEach station sells what it produces and pays more for what it lacks (see Stock and Demand in the MARKET). Contracts pay to carry cargo between stations and build reputation with the corporation.\n\nMINING\nUnlock the hardpoints (U) and hold the laser button on an asteroid with resources. Fields are marked on the map.\n\nCOMBAT\nU arms the weapons. Pirates roam asteroid fields far from stations. Shields regenerate; the hull is repaired at a station.\n\nSHIPS\nAt a SHIPYARD (Gollner, Aster Federal, Belt Central, Ptolemy Ring, Folo Yard and military posts) you buy ships and change parts, colors and weapons."),

            // Controles
            ["controls.interact"] = ("F — terminal (docado)", "F — terminal (docked)"),
            ["controls.panels"] = ("4 / 5 / Tab — painel externo / interno / tela central (de novo ou clique fora: fecha; abas: clique ou roda do mouse)", "4 / 5 / Tab — external / internal panel / centre screen (again or click outside: close; tabs: click or mouse wheel)"),
            ["controls.fullstop"] = ("X — parada total", "X — full stop"),
            ["controls.cruise"] = ("C — modo cruzeiro (W/S ajustam a velocidade)", "C — cruise mode (W/S adjust the speed)"),
            ["controls.vertical"] = ("Espaço / Ctrl esquerdo — subir / descer", "Space / Left Ctrl — up / down"),
            ["cp.full_stop"] = ("PARADA TOTAL", "FULL STOP"),
            ["controls.tabs"] = ("6 / 7 — aba anterior / seguinte do painel aberto", "6 / 7 — previous / next tab of the open panel"),
            ["controls.radar"] = ("R — alcance do radar (2 / 10 / 50 km)", "R — radar range (2 / 10 / 50 km)"),
            ["controls.warp"] = ("J — dobra guiada: mire no alvo, espere as barras; segure J para cancelar", "J — guided warp: aim at the target, wait for the bars; hold J to cancel"),
            ["controls.throttle"] = ("W / S — acelerar / desacelerar (dobra manual: nível)", "W / S — throttle up / down (manual warp: level)"),
        };

        public static bool TryGet(string key, bool english, out string text)
        {
            if (strings.TryGetValue(key, out var s))
            {
                text = english ? s.en : s.pt;
                return true;
            }
            text = null;
            return false;
        }
    }
}

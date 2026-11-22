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

            // Controles
            ["controls.interact"] = ("F — terminal (docado)", "F — terminal (docked)"),
            ["controls.panels"] = ("4 / 5 — painel externo / interno (de novo: próxima aba; segure: fecha)", "4 / 5 — external / internal panel (again: next tab; hold: close)"),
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

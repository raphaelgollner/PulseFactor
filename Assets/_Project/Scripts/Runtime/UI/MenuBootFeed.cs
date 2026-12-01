using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Mensagens de boot subindo no lado direito da tela titulo (pedido do autor, 2026-11-27), no estilo da tela de
    // carregamento: o computador de bordo carregando modulos, checando setores e montando arquivos. Vem em rajadas
    // (varias linhas rapidas e uma pausa), as de cima vao apagando. So enfeite: nao recebe clique.
    public class MenuBootFeed : VisualElement
    {
        const int MaxLines = 26;

        static readonly string[] Modules = { "NAV.CORE", "WARP.DRV", "DOCK.TLM", "COMMS.ARR", "SENSOR.GRID", "MKT.LEDGER", "CORP.NET", "HULL.MON", "LIFE.SUP", "PULSE.KRN" };
        static readonly string[] Sectors = { "TAU CETI", "ASTER", "NYMORA", "VENERA", "NULUS", "KESTREL", "HALDEN" };
        static readonly string[] Dirs = { "nav", "sectors", "stations", "corp", "traffic", "market", "ships", "comms", "contracts", "flight", "warp" };
        static readonly string[] Names = { "tauceti", "aster", "gollner", "apollo", "halden", "federal", "magna", "convoy", "pads", "queue", "ledger", "routes", "beacons", "charts", "relay" };
        static readonly string[] Exts = { ".sec", ".dat", ".idx", ".map", ".bin", ".cfg", ".log", ".pak" };

        readonly System.Random rng = new();
        readonly List<Label> lines = new();
        float wait, burst;
        double last;

        public MenuBootFeed()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("menu-boot");
            style.position = Position.Absolute;
            style.right = Length.Percent(3.5f);
            style.bottom = Length.Percent(12f);
            style.width = Length.Percent(34f);
            style.height = Length.Percent(58f);
            style.overflow = Overflow.Hidden;
            style.justifyContent = Justify.FlexEnd;
            for (int i = 0; i < 10; i++) Push();
            schedule.Execute(Tick).Every(40);
        }

        void Tick(TimerState ts)
        {
            double now = Time.unscaledTimeAsDouble;
            float dt = last > 0 ? (float)(now - last) : 0f;
            last = now;
            wait -= dt;
            if (wait > 0f) return;
            Push();
            if (burst > 0f) { burst--; wait = 0.04f + (float)rng.NextDouble() * 0.08f; }
            else
            {
                // Pausa entre rajadas; de vez em quando uma rajada longa (montando um setor inteiro).
                wait = 0.35f + (float)rng.NextDouble() * 1.1f;
                burst = rng.Next(6) == 0 ? rng.Next(8, 16) : rng.Next(1, 5);
            }
        }

        void Push()
        {
            var (text, hi) = NextLine();
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.AddToClassList("menu-boot-line");
            l.style.fontSize = 15;
            l.style.marginTop = l.style.marginBottom = l.style.paddingTop = l.style.paddingBottom = 0;
            l.style.unityTextAlign = TextAnchor.MiddleRight;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.color = hi ? UiTheme.Hi : UiTheme.Ink;
            Add(l);
            lines.Add(l);
            while (lines.Count > MaxLines) { lines[0].RemoveFromHierarchy(); lines.RemoveAt(0); }
            for (int i = 0; i < lines.Count; i++) lines[i].style.opacity = 0.2f + 0.7f * (i + 1f) / lines.Count;
            lines[^1].style.opacity = 1f;
        }

        (string, bool) NextLine()
        {
            int R(int a, int b) => rng.Next(a, b);
            switch (R(0, 9))
            {
                case 0: return ($"LOAD {Modules[R(0, Modules.Length)].PadRight(12)} 0x{R(0, 0xFFFFF):X5} .... OK", false);
                case 1: return ($"SECTOR {Sectors[R(0, Sectors.Length)].PadRight(9)} CHART {R(10, 99)}% SYNC", false);
                case 2: return ($"MEM 0x{R(0, 0xFFFF):X4}  {R(0, 256):X2} {R(0, 256):X2} {R(0, 256):X2} {R(0, 256):X2} {R(0, 256):X2} {R(0, 256):X2}", false);
                case 3: return ($"PING CORP-NET RELAY {R(1, 12):00} ..... {R(8, 140)}ms", false);
                case 4: return ($"> HANDSHAKE {Modules[R(0, Modules.Length)]} ACK", true);
                case 5: return ($"CHECKSUM 0x{R(0, 0xFFFF):X4}{R(0, 0xFFFF):X4} VERIFIED", false);
                case 6: return ($"<DIR>  /sys/{Dirs[R(0, Dirs.Length)]}/{Names[R(0, Names.Length)]}/", false);
                default:
                    var path = $"/sys/{Dirs[R(0, Dirs.Length)]}/{Names[R(0, Names.Length)]}{Exts[R(0, Exts.Length)]}";
                    return ($"{R(1, 9999),5}K  {path.PadRight(30)} OK", R(0, 7) == 0);
            }
        }
    }
}

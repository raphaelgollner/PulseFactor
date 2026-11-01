using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Icones padronizados (HUD e mapa): planeta = circulo; lua = circulo menor; estacao = circulo com $;
    // asteroide = circulo irregular; nave = quadrado; pirata = quadrado vermelho; portal = anel duplo;
    // campo = 3 circulos irregulares. A forma vem do USS (classes icon-*).
    public enum IconKind { Planet, Moon, Station, Asteroid, Ship, Pirate, Gate, Field, Loot }

    public static class HudIcons
    {
        static readonly string[] classes = Array.ConvertAll((IconKind[])Enum.GetValues(typeof(IconKind)), Class);

        public static string Class(IconKind k) => "icon-" + k.ToString().ToLowerInvariant();

        public static VisualElement Create()
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("icon");
            icon.Add(new Label("$") { pickingMode = PickingMode.Ignore, name = "dollar" });
            icon.Q<Label>("dollar").AddToClassList("icon-dollar");
            var inner = new VisualElement { pickingMode = PickingMode.Ignore };
            inner.AddToClassList("icon-inner");
            icon.Add(inner);
            float[,] dots = { { -6, 1 }, { 3, -5 }, { 4, 4 } };
            for (int i = 0; i < 3; i++)
            {
                var d = new VisualElement { pickingMode = PickingMode.Ignore };
                d.AddToClassList("icon-dot");
                d.style.left = Length.Percent(50 + dots[i, 0] * 3);
                d.style.top = Length.Percent(50 + dots[i, 1] * 3);
                icon.Add(d);
            }
            return icon;
        }

        public static void Apply(VisualElement icon, IconKind kind)
        {
            foreach (var c in classes) icon.RemoveFromClassList(c);
            icon.AddToClassList(Class(kind));
        }

        public static IconKind For(ITargetable t) => t switch
        {
            CelestialBody b => b.Radius >= 3e6 ? IconKind.Planet : IconKind.Moon,
            _ => t.Kind switch
            {
                TargetKind.Station => IconKind.Station,
                TargetKind.Asteroid => IconKind.Asteroid,
                TargetKind.Pirate => IconKind.Pirate,
                TargetKind.Ship => IconKind.Ship,
                TargetKind.Gate => IconKind.Gate,
                TargetKind.Field => IconKind.Field,
                TargetKind.Loot => IconKind.Loot,
                _ => IconKind.Planet,
            },
        };

        public static IconKind For(MapNodeKind k) => k switch
        {
            MapNodeKind.MainBody => IconKind.Planet,
            MapNodeKind.Moon => IconKind.Moon,
            MapNodeKind.Station => IconKind.Station,
            MapNodeKind.Field => IconKind.Field,
            _ => IconKind.Gate,
        };

        // Triangulo do alvo marcado: inimigo (pirata) vermelho para cima; aliado verde; neutro branco.
        public enum Stance { Neutral, Ally, Enemy }

        public const int AllyReputation = 25;

        public static Stance StanceOf(ITargetable t, Reputation rep)
        {
            if (t == null) return Stance.Neutral;
            if (t.Kind == TargetKind.Pirate) return Stance.Enemy;
            if (t is IAffiliated a && rep != null && rep.Get(a.CorpId) >= AllyReputation) return Stance.Ally;
            return Stance.Neutral;
        }

        public static string TriangleClass(Stance s) => s switch
        {
            Stance.Ally => "tri-ally",
            Stance.Enemy => "tri-enemy",
            _ => "tri-neutral",
        };
    }

    public enum FeedTone { Normal, Orange, Red, Green, Blue }

    // Cores padronizadas do feed (decisao do autor, 2026-10-31).
    public static class FeedTones
    {
        static readonly Dictionary<string, FeedTone> tones = new()
        {
            ["msg.pirate_down"] = FeedTone.Orange,         // alvo destruido
            ["msg.ship_down"] = FeedTone.Orange,
            ["msg.shields_down"] = FeedTone.Orange,        // escudos esgotados
            ["msg.weapons_locked_fire"] = FeedTone.Orange, // tentou atirar travado
            ["msg.shields_regen"] = FeedTone.Blue,         // escudos se regenerando
            ["msg.shields_ready"] = FeedTone.Green,        // escudos prontos
            ["notice.weapons_armed"] = FeedTone.Green,     // encaixes liberados
            ["notice.weapons_locked"] = FeedTone.Blue,     // encaixes travados
            ["notice.dock_granted"] = FeedTone.Blue,       // docagem concedida
            ["msg.undock_cleared"] = FeedTone.Blue,        // decolagem liberada
            ["msg.hull_level"] = FeedTone.Red,             // casco 75/50/25/5%
            ["msg.hull_full"] = FeedTone.Green,            // casco 100%
            ["msg.cargo_75"] = FeedTone.Blue,              // armazenamento 75%
            ["msg.cargo_full"] = FeedTone.Blue,            // armazenamento cheio
            ["msg.contract_completed"] = FeedTone.Green,   // reputacao ganha
            ["msg.contract_failed"] = FeedTone.Red,        // reputacao perdida
            ["law.fine"] = FeedTone.Red,                   // multa recebida (fase 4B)
            ["law.fine_paid"] = FeedTone.Green,            // multa paga (fase 4B)
            ["law.rep_gain"] = FeedTone.Green,
            ["law.rep_loss"] = FeedTone.Red,
        };

        public static FeedTone For(string key) => key != null && tones.TryGetValue(key, out var t) ? t : FeedTone.Normal;

        public static string Class(FeedTone t) => t == FeedTone.Normal ? null : "feed-" + t.ToString().ToLowerInvariant();
    }

    // Feed da central de mensagens (hora real).
    public static class MessageLog
    {
        public const int Max = 40;
        static readonly List<(DateTime time, string text, FeedTone tone)> entries = new();

        public static IReadOnlyList<(DateTime time, string text, FeedTone tone)> Entries => entries;
        public static event Action Changed;

        public static void Add(string text, FeedTone tone = FeedTone.Normal)
        {
            entries.Insert(0, (DateTime.Now, text, tone));
            if (entries.Count > Max) entries.RemoveAt(entries.Count - 1);
            Changed?.Invoke();
        }

        public static void Clear() => entries.Clear();
    }
}

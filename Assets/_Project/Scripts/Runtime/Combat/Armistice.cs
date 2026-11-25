using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Zona de armisticio (fase 5): dentro do bloqueio de massa de estacoes e portais nenhuma arma dispara.
    // Planetas, luas e o sol nao contam (campos de asteroides perto deles continuam zona de combate).
    public static class Armistice
    {
        public const double Radius = MassSource.StationLockRadius;

        public static bool Contains(double3 ship, IEnumerable<double3> anchors)
        {
            foreach (var a in anchors)
                if (math.distance(ship, a) < Radius) return true;
            return false;
        }

        // Pelo registro de alvos (estacoes e portais do setor carregado).
        public static bool Contains(Vector3 localPosition)
        {
            var origin = FloatingOrigin.Instance;
            if (origin == null) return false;
            var ship = origin.ToWorld(localPosition).value;
            foreach (var t in TargetRegistry.All)
                if ((t.Kind == TargetKind.Station || t.Kind == TargetKind.Gate) && math.distance(ship, t.Position.value) < Radius)
                    return true;
            return false;
        }
    }

    // Mensagens criticas que tomam o lugar do radar no painel central (cockpit). Alertas passageiros (dano,
    // combustivel) passam na frente dos permanentes (armisticio, socorro) e duram alguns segundos.
    public static class CriticalAlerts
    {
        public struct Alert
        {
            public string key;
            public object[] args;
            public bool danger;
        }

        static readonly List<(string id, Alert alert)> persistent = new();
        static Alert? flash;
        static float flashUntil;

        public static void Flash(string key, bool danger, float seconds = 4f, params object[] args)
        {
            flash = new Alert { key = key, args = args, danger = danger };
            flashUntil = Time.unscaledTime + seconds;
            HudNotice.Show(key, seconds, args); // feed e topo da tela na terceira pessoa
        }

        public static void Set(string id, bool on, string key, bool danger)
        {
            int i = persistent.FindIndex(p => p.id == id);
            if (on && i < 0) persistent.Add((id, new Alert { key = key, args = System.Array.Empty<object>(), danger = danger }));
            else if (!on && i >= 0) persistent.RemoveAt(i);
        }

        public static Alert? Current =>
            flash.HasValue && Time.unscaledTime < flashUntil ? flash
            : persistent.Count > 0 ? persistent[persistent.Count - 1].alert
            : null;

        public static void Clear()
        {
            persistent.Clear();
            flash = null;
        }
    }
}

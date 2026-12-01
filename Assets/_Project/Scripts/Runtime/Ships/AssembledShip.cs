using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Referencias da nave montada pelo ShipAssembler.
    public class AssembledShip : MonoBehaviour
    {
        public ShipBlueprint Blueprint;
        public Transform Cockpit, Body, Tail, WingL, WingR;
        public Transform EyePoint;
        public float EyePitchDeg; // camera do cockpit inclinada para baixo (mostra a frente e o painel)
        public readonly List<Transform> Thrusters = new();
        public readonly List<Transform> ScreenMounts = new();
        public readonly List<Transform> WeaponMounts = new();
        public readonly List<Renderer> CockpitGlass = new();
        public readonly List<Light> CabinLights = new(); // luzes de ambiente da cabine: so na visao do cockpit
        public readonly List<(string id, MeshRenderer screen)> Terminals = new(); // telas de enfeite (TerminalScreens)
        bool glassHidden;

        public void AddCabinLight(Light light)
        {
            CabinLights.Add(light);
            light.enabled = glassHidden;
        }

        public void AddGlass(Renderer glass)
        {
            CockpitGlass.Add(glass);
            glass.enabled = !glassHidden;
        }

        // De dentro o vidro some (a textura e a opacidade do kit cobrem a vista); de fora continua igual.
        // O estado vale tambem para o vidro de uma nave remontada no estaleiro.
        public void HideGlass(bool hide)
        {
            glassHidden = hide;
            foreach (var glass in CockpitGlass) if (glass) glass.enabled = !hide;
            foreach (var light in CabinLights) if (light) light.enabled = hide;
            foreach (var light in CabinLights) if (light) light.enabled = hide;
        }

        // So as pecas da nave: o raio do laser de mineracao (LineRenderer em coordenadas do mundo) e outros
        // efeitos filhos da nave nao contam, senao a camera em terceira pessoa se afasta quilometros.
        public Bounds LocalBounds()
        {
            // No referencial da nave (2026-11-28): com a caixa do mundo (r.bounds), a nave girada parecia maior e a
            // camera de terceira pessoa ficava mais longe (ex.: renascer na estacao depois do seguro).
            var b = new Bounds(Vector3.zero, Vector3.one);
            var toLocal = transform.worldToLocalMatrix;
            foreach (var part in new[] { Cockpit, Body, Tail, WingL, WingR })
            foreach (var r in part ? part.GetComponentsInChildren<Renderer>() : new Renderer[0])
            {
                if (r is LineRenderer or TrailRenderer or ParticleSystemRenderer || r.name is "EngineGlow" or "EnginePlume" or "NavGlow") continue; // efeitos
                var lb = r.localBounds;
                var m = toLocal * r.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    b.Encapsulate(m.MultiplyPoint3x4(corner));
                }
            }
            return b;
        }
    }
}

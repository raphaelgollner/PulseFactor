using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Regioes dos setores no mapa do sistema: celulas de Voronoi em volta da posicao de cada setor (a estrela
    // tambem conta, para ficar fora de todas), cortadas na borda do sistema, recolhidas para deixar um vao
    // entre vizinhos e com a borda ondulada (forma organica). Tudo no circulo unitario, y para cima.
    public static class MapRegions
    {
        public const float Edge = 0.93f;   // o Cinturao Externo fica alem disto
        const float Gap = 0.014f;
        const int Steps = 120;

        public static List<List<Vector2>> Build(IReadOnlyList<Vector2> sites)
        {
            var result = new List<List<Vector2>>();
            for (int i = 0; i < sites.Count; i++) result.Add(Cell(sites, i));
            return result;
        }

        static List<Vector2> Cell(IReadOnlyList<Vector2> sites, int i)
        {
            var c = sites[i];
            var radii = new float[Steps];
            for (int k = 0; k < Steps; k++)
            {
                float a = k * Mathf.PI * 2f / Steps;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float t = EdgeDistance(c, d);
                // Bissetriz com cada outro setor e com a estrela (no centro).
                for (int j = -1; j < sites.Count; j++)
                {
                    if (j == i) continue;
                    var o = j < 0 ? Vector2.zero : sites[j];
                    var v = o - c;
                    float denom = 2f * Vector2.Dot(d, v);
                    if (denom <= 1e-6f) continue;
                    t = Mathf.Min(t, v.sqrMagnitude / denom);
                }
                // So encolhe: vao entre vizinhos e uma ondulacao suave que muda de setor para setor.
                float wave = 0.5f + 0.25f * Mathf.Sin(a * 3f + i * 1.7f) + 0.25f * Mathf.Sin(a * 5f + i * 2.9f);
                radii[k] = Mathf.Max(0.01f, t - Gap - t * 0.07f * wave);
            }
            // Suaviza os cantos do Voronoi (media com os vizinhos, mantendo o menor raio onde ha aperto).
            for (int pass = 0; pass < 3; pass++)
            {
                var copy = (float[])radii.Clone();
                for (int k = 0; k < Steps; k++)
                {
                    float avg = (copy[(k + Steps - 1) % Steps] + copy[k] * 2f + copy[(k + 1) % Steps]) / 4f;
                    radii[k] = Mathf.Min(copy[k], avg + 0.004f);
                }
            }
            var pts = new List<Vector2>(Steps);
            for (int k = 0; k < Steps; k++)
            {
                float a = k * Mathf.PI * 2f / Steps;
                pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radii[k]);
            }
            return pts;
        }

        // Distancia do ponto c ate a borda do sistema na direcao d.
        static float EdgeDistance(Vector2 c, Vector2 d)
        {
            float b = Vector2.Dot(c, d);
            float cc = c.sqrMagnitude - Edge * Edge;
            float disc = b * b - cc;
            return disc <= 0 ? 0.01f : -b + Mathf.Sqrt(disc);
        }

        // Setor cuja regiao contem o ponto (o mais proximo; -1 perto da estrela ou fora do sistema).
        public static int SectorAt(IReadOnlyList<Vector2> sites, Vector2 p)
        {
            if (p.magnitude > Edge) return -1;
            int best = -1;
            float bestD = p.sqrMagnitude; // a estrela tambem e um "local"
            for (int i = 0; i < sites.Count; i++)
            {
                float d = (p - sites[i]).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }
    }
}

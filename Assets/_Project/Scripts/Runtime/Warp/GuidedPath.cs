using System.Collections.Generic;
using Unity.Mathematics;

namespace PulseFactor
{
    // Caminho da dobra guiada: linha reta ate o alvo; se um planeta ou lua estiver no meio, o caminho
    // contorna por um ponto ao lado dele. Termina a uma distancia segura do alvo (fora do bloqueio de massa).
    public class GuidedPath
    {
        public const double Clearance = 1.35;  // o caminho nao entra nesta esfera (x raio do corpo)
        public const double Detour = 1.7;      // ponto de desvio, em x raio a partir do centro
        const int MaxDetours = 4;

        public readonly List<double3> Points = new();
        public double Length { get; private set; }

        public double3 End => Points[Points.Count - 1];

        // bodies: (centro, raio) dos corpos a evitar. exitDistance: quanto antes do alvo o caminho termina.
        public static GuidedPath Build(double3 start, double3 target, double exitDistance, IReadOnlyList<(double3 center, double radius)> bodies)
        {
            var path = new GuidedPath();
            var pts = path.Points;
            pts.Add(start);
            pts.Add(target);
            for (int pass = 0; pass < MaxDetours; pass++)
            {
                bool changed = false;
                for (int i = 0; i < pts.Count - 1 && !changed; i++)
                {
                    int hit = FirstBlocking(pts[i], pts[i + 1], bodies, start, target);
                    if (hit < 0) continue;
                    pts.Insert(i + 1, DetourPoint(pts[i], pts[i + 1], bodies[hit].center, bodies[hit].radius));
                    changed = true;
                }
                if (!changed) break;
            }

            // Recua o fim pelo caminho: sai antes do alvo, na direcao de chegada.
            int last = pts.Count - 1;
            var lastLeg = pts[last] - pts[last - 1];
            double lastLen = math.length(lastLeg);
            if (lastLen > 1e-3)
            {
                double back = math.min(exitDistance, lastLen * 0.999);
                pts[last] = pts[last] - lastLeg / lastLen * back;
            }

            for (int i = 0; i < pts.Count - 1; i++) path.Length += math.distance(pts[i], pts[i + 1]);
            return path;
        }

        // Ponto e direcao a uma distancia s do inicio.
        public (double3 position, double3 direction) At(double s)
        {
            for (int i = 0; i < Points.Count - 1; i++)
            {
                var a = Points[i];
                var b = Points[i + 1];
                double len = math.distance(a, b);
                if (len < 1e-6) continue;
                var dir = (b - a) / len;
                if (s <= len || i == Points.Count - 2) return (a + dir * math.min(s, len), dir);
                s -= len;
            }
            return (End, new double3(0, 0, 1));
        }

        // Corpo cuja esfera de seguranca o segmento atravessa (o mais perto de a); corpos que contem o
        // inicio ou o alvo ficam de fora (a nave ja esta perto dele, ou ele e o destino).
        static int FirstBlocking(double3 a, double3 b, IReadOnlyList<(double3 center, double radius)> bodies, double3 start, double3 target)
        {
            int best = -1;
            double bestT = double.MaxValue;
            for (int i = 0; i < bodies.Count; i++)
            {
                var (c, r) = bodies[i];
                double safe = r * Clearance;
                if (math.distance(start, c) < safe || math.distance(target, c) < safe) continue;
                double t = ClosestT(a, b, c);
                if (math.distance(a + (b - a) * t, c) >= safe) continue;
                if (t < bestT) { bestT = t; best = i; }
            }
            return best;
        }

        static double ClosestT(double3 a, double3 b, double3 c)
        {
            var ab = b - a;
            double len2 = math.lengthsq(ab);
            return len2 < 1e-9 ? 0 : math.clamp(math.dot(c - a, ab) / len2, 0, 1);
        }

        static double3 DetourPoint(double3 a, double3 b, double3 c, double r)
        {
            var q = a + (b - a) * ClosestT(a, b, c);
            var away = q - c;
            if (math.lengthsq(away) < 1e-6)
            {
                // Passa bem pelo centro: desvia para "cima" do plano do caminho.
                var ab = math.normalize(b - a);
                away = math.cross(ab, new double3(0, 1, 0));
                if (math.lengthsq(away) < 1e-6) away = math.cross(ab, new double3(1, 0, 0));
            }
            return c + math.normalize(away) * r * Detour;
        }
    }
}

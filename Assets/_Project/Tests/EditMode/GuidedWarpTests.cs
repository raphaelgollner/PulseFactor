using System.Collections.Generic;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor.Tests
{
    // Dobra guiada (decisoes do autor, 2026-11-22): alinhar 5 s, carregar 10 s, viagem automatica que contorna
    // planetas e termina antes do alvo; a mira fora do cone esvazia a barra de alinhamento.
    public class GuidedWarpTests
    {
        static WarpDrive Drive() => new WarpDrive(new WarpSettings());

        static void Step(WarpDrive d, float seconds, bool aligned)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / 0.1f); i++)
            {
                if (d.State == WarpState.Aligning) d.TickAlign(0.1f, aligned);
                else d.Tick(0.1f, 1e12, double.PositiveInfinity, false);
            }
        }

        [Test]
        public void Needs_a_target_and_no_mass_lock()
        {
            var d = Drive();
            Assert.IsFalse(d.TryStartAlign(false, false, out var r1));
            Assert.AreEqual(WarpFailReason.NoTarget, r1);
            Assert.IsFalse(d.TryStartAlign(true, true, out var r2));
            Assert.AreEqual(WarpFailReason.MassLocked, r2);
            Assert.IsTrue(d.TryStartAlign(false, true, out _));
            Assert.AreEqual(WarpState.Aligning, d.State);
            Assert.IsTrue(d.Guided);
        }

        [Test]
        public void Aligns_in_five_seconds_then_charges_in_ten()
        {
            var d = Drive();
            d.TryStartAlign(false, true, out _);
            Step(d, 4.8f, true);
            Assert.AreEqual(WarpState.Aligning, d.State);
            Step(d, 0.3f, true);
            Assert.AreEqual(WarpState.Charging, d.State);
            Assert.AreEqual(13f, d.ChargeTotal, 1e-4f);
            Step(d, 12.8f, true);
            Assert.AreEqual(WarpState.Charging, d.State);
            Step(d, 0.4f, true);
            Assert.AreEqual(WarpState.Active, d.State);
        }

        [Test]
        public void Alignment_drains_when_aim_leaves_the_cone()
        {
            var d = Drive();
            d.TryStartAlign(false, true, out _);
            Step(d, 3f, true);
            float before = d.AlignProgress;
            Step(d, 1f, false);
            Assert.Less(d.AlignProgress, before);
            Step(d, 5f, false);
            Assert.AreEqual(0f, d.AlignProgress, 1e-4f);
            Assert.AreEqual(WarpState.Aligning, d.State);
        }

        [Test]
        public void Cancel_resets_everything()
        {
            var d = Drive();
            d.TryStartAlign(false, true, out _);
            Step(d, 2f, true);
            d.Cancel();
            Assert.AreEqual(WarpState.Idle, d.State);
            Assert.IsFalse(d.Guided);
            Assert.AreEqual(0f, d.AlignProgress);
        }

        [Test]
        public void Travel_takes_about_half_a_minute_whatever_the_distance()
        {
            foreach (double length in new[] { 2e7, 2e8, 1.5e9 })
            {
                var d = Drive();
                d.TryStartAlign(false, true, out _);
                Step(d, 19f, true); // 5 s alinhando + 13 s carregando
                Assert.AreEqual(WarpState.Active, d.State);
                double done = 0;
                float t = 0f;
                while (d.State == WarpState.Active && t < 120f)
                {
                    double v = d.TickGuided(0.05f, length, length - done);
                    done = System.Math.Min(length, done + v * 0.05);
                    t += 0.05f;
                }
                Assert.AreEqual(WarpState.Exiting, d.State, $"{length}");
                Assert.That(t, Is.InRange(18f, 45f), $"viagem de {length} m levou {t} s");
            }
        }

        static readonly List<(double3, double)> Planet = new() { (new double3(0, 0, 0), 1e7) };

        [Test]
        public void Path_goes_straight_when_nothing_is_in_the_way()
        {
            var path = GuidedPath.Build(new double3(-5e7, 0, 3e7), new double3(5e7, 0, 3e7), 5000, Planet);
            Assert.AreEqual(2, path.Points.Count);
            Assert.AreEqual(1e8 - 5000, path.Length, 1);
        }

        [Test]
        public void Path_goes_around_a_planet_in_the_way()
        {
            var path = GuidedPath.Build(new double3(-5e7, 0, 0), new double3(5e7, 0, 0), 5000, Planet);
            Assert.Greater(path.Points.Count, 2, "ponto de desvio");
            // Nenhum ponto do caminho entra na zona de seguranca do planeta.
            for (double s = 0; s <= path.Length; s += path.Length / 400)
                Assert.Greater(math.length(path.At(s).position), 1e7 * 1.2, $"s = {s}");
            Assert.AreEqual(5000, math.distance(path.End, new double3(5e7, 0, 0)), 1);
        }

        [Test]
        public void Body_that_holds_the_target_is_not_an_obstacle()
        {
            // Estacao em orbita baixa do planeta: o destino fica dentro da zona do planeta e a rota vai direto.
            var target = new double3(1.2e7, 0, 0);
            var path = GuidedPath.Build(new double3(3e8, 0, 0), target, 5000, Planet);
            Assert.AreEqual(2, path.Points.Count);
        }
    }

    public class MapRegionTests
    {
        static readonly List<Vector2> Sites = new()
        {
            new Vector2(0.17f, 0f), new Vector2(-0.3f, 0.1f), new Vector2(0.2f, 0.5f), new Vector2(0.6f, -0.4f),
        };

        [Test]
        public void Every_region_holds_its_own_sector_and_not_the_star()
        {
            var regions = MapRegions.Build(Sites);
            Assert.AreEqual(Sites.Count, regions.Count);
            for (int i = 0; i < Sites.Count; i++)
            {
                Assert.IsTrue(Inside(regions[i], Sites[i]), $"setor {i}");
                Assert.IsFalse(Inside(regions[i], Vector2.zero), $"estrela fora do setor {i}");
                foreach (var p in regions[i]) Assert.LessOrEqual(p.magnitude, MapRegions.Edge + 1e-3f);
            }
        }

        [Test]
        public void Regions_do_not_overlap()
        {
            var regions = MapRegions.Build(Sites);
            for (int i = 0; i < Sites.Count; i++)
                for (int j = 0; j < Sites.Count; j++)
                    if (i != j)
                        foreach (var p in regions[i])
                            Assert.IsFalse(Inside(regions[j], p), $"{i} entra em {j}");
        }

        [Test]
        public void Sector_at_point_is_the_nearest_site()
        {
            Assert.AreEqual(2, MapRegions.SectorAt(Sites, new Vector2(0.22f, 0.55f)));
            Assert.AreEqual(-1, MapRegions.SectorAt(Sites, new Vector2(0.01f, 0f)), "estrela");
            Assert.AreEqual(-1, MapRegions.SectorAt(Sites, new Vector2(0.99f, 0f)), "fora do sistema");
        }

        static bool Inside(List<Vector2> poly, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using Unity.Mathematics;

namespace PulseFactor.Tests
{
    public class OrbitalMotionTests
    {
        static Dictionary<string, double3> Bodies() => new() { { "planet", double3.zero } };

        [Test]
        public void Station_goes_round_its_body_in_45_minutes()
        {
            var at = new Placement { parentId = "planet", distance = 1000, angleDeg = 0 };
            var start = OrbitalMotion.StationPosition(at, Bodies(), 0).value;
            var half = OrbitalMotion.StationPosition(at, Bodies(), OrbitalMotion.StationPeriod / 2).value;
            var full = OrbitalMotion.StationPosition(at, Bodies(), OrbitalMotion.StationPeriod).value;
            Assert.AreEqual(1000, math.length(half), 1e-6, "mesma distancia do corpo");
            Assert.AreEqual(-start.x, half.x, 1e-3, "meia volta: lado oposto");
            Assert.AreEqual(start.x, full.x, 1e-3);
            Assert.AreEqual(start.z, full.z, 1e-3);
        }

        [Test]
        public void Moons_orbit_the_planet_and_the_planet_stays()
        {
            var sector = UnityEngine.ScriptableObject.CreateInstance<SectorDef>();
            sector.bodies = new List<SolarSystemDef.Body>
            {
                new() { id = "planet", parentId = "", orbitDistance = 0 },
                new() { id = "moon", parentId = "planet", orbitDistance = 5000, orbitAngleDeg = 0 },
            };
            var a = OrbitalMotion.BodyPositions(sector, 0);
            var b = OrbitalMotion.BodyPositions(sector, OrbitalMotion.MoonPeriod / 4);
            Assert.AreEqual(a["planet"], b["planet"]);
            Assert.AreEqual(5000, math.length(b["moon"]), 1e-6);
            Assert.AreNotEqual(a["moon"].x, b["moon"].x);
            // Bug do playtest (2026-11-25): o calculo alterava o setor e as luas aceleravam sem parar.
            Assert.AreEqual(0f, sector.bodies[1].orbitAngleDeg, "o setor nao muda");
            var again = OrbitalMotion.BodyPositions(sector, OrbitalMotion.MoonPeriod / 4);
            Assert.AreEqual(b["moon"].x, again["moon"].x, 1e-6, "mesmo instante, mesma posicao");
        }
    }
}

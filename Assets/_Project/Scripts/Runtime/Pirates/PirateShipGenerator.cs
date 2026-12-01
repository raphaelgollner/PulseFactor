using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PulseFactor
{
    // Monta naves piratas com blocos do catalogo: corpo sempre Assault,
    // demais pecas exclusivas de Assault ou multiclasse.
    public class PirateShipGenerator
    {
        readonly List<BlockDef> bodies;
        readonly Dictionary<BlockType, List<BlockDef>> parts = new();

        // Piratas (playtest 2026-11-28): naves POLYGON de Scout e Assault com encaixe marcado (Pioneer, Duval Light,
        // Heavy Duty Daddy...). Sem nenhuma, cai no gerador antigo (corpo de Assault).
        public static PirateShipGenerator ForPirates(IReadOnlyList<BlockDef> catalog)
        {
            var poly = catalog.Where(b => b && b.type == BlockType.Body && b.wholeShip && b.classDef != null && b.prefab
                                          && (b.classDef.shipClass == ShipClass.Assault || b.classDef.shipClass == ShipClass.Scout)
                                          && b.prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith(WeaponRules.IndicatorName)))
                .ToList();
            return poly.Count > 0 ? new PirateShipGenerator(poly, true) : new PirateShipGenerator(catalog);
        }

        // Patrulhas das corporacoes (2026-12-01): naves POLYGON de Assault P (as antigas sairam do jogo). Sem nenhuma,
        // qualquer corpo de Assault.
        public static PirateShipGenerator ForPatrols(IReadOnlyList<BlockDef> catalog)
        {
            var poly = catalog.Where(b => b && b.type == BlockType.Body && b.wholeShip && b.classDef != null && b.prefab
                                          && b.classDef.shipClass == ShipClass.Assault && b.classDef.dockSize == DockSize.P).ToList();
            return poly.Count > 0 ? new PirateShipGenerator(poly, true) : new PirateShipGenerator(catalog);
        }

        PirateShipGenerator(List<BlockDef> wholeBodies, bool _)
        {
            bodies = wholeBodies;
            foreach (var t in new[] { BlockType.Cockpit, BlockType.Tail, BlockType.Wing }) parts[t] = new List<BlockDef>();
        }

        public PirateShipGenerator(IReadOnlyList<BlockDef> catalog)
        {
            bodies = catalog.Where(b => b.type == BlockType.Body && b.classDef != null
                                        && b.classDef.shipClass == ShipClass.Assault).ToList();
            foreach (var t in new[] { BlockType.Cockpit, BlockType.Tail, BlockType.Wing })
                parts[t] = catalog.Where(b => b.type == t && BlockRules.CanMount(b, ShipClass.Assault)).ToList();
        }

        public ShipBlueprint Generate(System.Random rng)
        {
            var body = Pick(bodies, "Assault body", rng);
            if (body.wholeShip) return new ShipBlueprint { body = body, paint = PiratePalette.Generate(rng) };
            return new ShipBlueprint
            {
                body = body,
                cockpit = Pick(parts[BlockType.Cockpit], "cockpit", rng),
                tail = Pick(parts[BlockType.Tail], "tail", rng),
                wing = Pick(parts[BlockType.Wing], "wing", rng),
                paint = PiratePalette.Generate(rng),
            };
        }

        static BlockDef Pick(List<BlockDef> list, string what, System.Random rng)
        {
            if (list.Count == 0) throw new InvalidOperationException($"No {what} in catalog for pirates");
            return list[rng.Next(list.Count)];
        }
    }

    public static class PiratePalette
    {
        public static readonly Color Red = new Color32(0xC8, 0x1E, 0x1E, 0xFF);
        public static readonly Color Black = new Color32(0x14, 0x14, 0x14, 0xFF);
        public static readonly Color White = new Color32(0xED, 0xED, 0xED, 0xFF);

        static readonly Color[] colors = { Red, Black, White };

        // 50%: uma cor so (acento de outra); 50%: cada bloco e canal sorteado entre as 3.
        public static PaintScheme Generate(System.Random rng)
        {
            if (rng.NextDouble() < 0.5)
            {
                int baseIndex = rng.Next(3);
                var accent = colors[(baseIndex + 1 + rng.Next(2)) % 3];
                var paint = new BlockPaint { primary = colors[baseIndex], secondary = colors[baseIndex], accent = accent };
                return new PaintScheme { cockpit = paint, body = paint, tail = paint, wing = paint };
            }
            return new PaintScheme { cockpit = Mixed(rng), body = Mixed(rng), tail = Mixed(rng), wing = Mixed(rng) };
        }

        static BlockPaint Mixed(System.Random rng) => new()
        {
            primary = colors[rng.Next(3)],
            secondary = colors[rng.Next(3)],
            accent = colors[rng.Next(3)],
        };
    }
}

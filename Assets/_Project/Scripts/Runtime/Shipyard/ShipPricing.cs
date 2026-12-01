namespace PulseFactor
{
    // Precos do estaleiro. Pecas M sao bem mais caras; pintura e a customizacao mais barata.
    public static class ShipPricing
    {
        public static int DefaultPartPrice(BlockType type, ShipClass shipClass, bool multiclass, DockSize size)
        {
            if (size != DockSize.P)
                return type switch
                {
                    BlockType.Body => 60000,
                    BlockType.Cockpit => 15000,
                    BlockType.Tail => 12000,
                    _ => 10000,
                } * (size == DockSize.G ? 3 : 1);

            int price = type switch
            {
                BlockType.Body => shipClass switch { ShipClass.Scout => 7000, ShipClass.Cargo => 9000, _ => 10000 },
                BlockType.Cockpit => 3000,
                BlockType.Tail => 2500,
                _ => 2000, // par de asas
            };
            return multiclass ? price : price * 6 / 5; // peca exclusiva +20%
        }

        public static int PaintPrice(DockSize size) => size switch { DockSize.P => 500, DockSize.M => 1500, _ => 4000 };

        public static int PartPrice(BlockDef b) =>
            b == null ? 0 : b.price > 0 ? b.price : DefaultPartPrice(b.type, b.originClass, b.multiclass, b.size);

        public static int ShipPrice(ShipBlueprint bp) =>
            PartPrice(bp.cockpit) + PartPrice(bp.body) + PartPrice(bp.tail) + PartPrice(bp.wing);

        // Modificacao: paga as pecas trocadas menos metade do valor da peca que sai (reembolso parcial, ALPHA 2),
        // sem ficar negativo, e a pintura, se mudou.
        public const float PartRefund = 0.5f;

        public static int ModifyPrice(ShipBlueprint current, ShipBlueprint next, bool paintChanged)
        {
            int price = 0;
            void Part(BlockDef old, BlockDef now) { if (now != old) price += PartPrice(now) - UnityEngine.Mathf.RoundToInt(PartPrice(old) * PartRefund); }
            Part(current.cockpit, next.cockpit);
            Part(current.body, next.body);
            Part(current.tail, next.tail);
            Part(current.wing, next.wing);
            price = UnityEngine.Mathf.Max(0, price);
            if (paintChanged) price += PaintPrice(next.body ? next.body.size : DockSize.P);
            return price;
        }

        // Venda de nave guardada (ALPHA 2): 60% do valor das pecas e metade do que foi pago em modulos e skills.
        public const float SellShare = 0.6f;

        public static int SellPrice(ShipBlueprint bp, ShipRecord rec)
        {
            var size = bp.body ? bp.body.size : DockSize.P;
            int price = UnityEngine.Mathf.RoundToInt(ShipPrice(bp) * SellShare);
            if (rec != null)
            {
                foreach (var k in ShipModules.Kinds) price += ShipModules.Refund(ShipModules.Tier(rec, k), size);
                if (rec.skills != null) price += UnityEngine.Mathf.RoundToInt(rec.skills.Count * ShipModules.SkillCost(size) * ShipModules.RefundShare);
            }
            return price;
        }
    }
}

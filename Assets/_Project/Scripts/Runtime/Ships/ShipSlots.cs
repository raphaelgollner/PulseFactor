namespace PulseFactor
{
    // Encaixes de arma vem das pecas (decisao do autor, 2026-10-31):
    //   cabine: 1 (cabines de Assault: 0 — nave pequena, sem poder de fogo demais);
    //   asas: Scout 0, Cargo 1 em cada, Assault 2 em cada;
    //   corpo M (Hulker): 2 nas laterais; cauda: 0.
    // Trocar pecas no estaleiro muda quantas armas a nave carrega.
    public static class ShipSlots
    {
        public static int MountsOf(BlockType type, ShipClass origin, DockSize size) => type switch
        {
            BlockType.Cockpit => origin == ShipClass.Assault ? 0 : 1,
            BlockType.Wing => origin switch { ShipClass.Cargo => 1, ShipClass.Assault => 2, _ => 0 },
            BlockType.Body => size == DockSize.P ? 0 : 2,
            _ => 0,
        };

        public static int MountsOf(BlockDef b) => !b ? 0 : b.wholeShip ? b.hardpoints : MountsOf(b.type, b.originClass, b.size);

        // Tamanho de cada encaixe (overhaul de 2026-11-27): o que a fabrica leu dos marcadores; sem isso, P na nave P
        // e M nas naves M e G (o encaixe M aceita P e M).
        public static DockSize[] Sizes(ShipBlueprint bp)
        {
            int n = Count(bp);
            var sizes = new DockSize[n];
            var marked = bp?.body ? bp.body.hardpointSizes : null;
            var fallback = bp?.body && bp.body.size != DockSize.P ? DockSize.M : DockSize.P;
            for (int i = 0; i < n; i++) sizes[i] = marked != null && i < marked.Length ? marked[i] : fallback;
            return sizes;
        }

        // Total da nave: a asa conta em dobro (esquerda e direita).
        public static int Count(ShipBlueprint bp) => bp == null ? 0
            : MountsOf(bp.cockpit) + MountsOf(bp.body) + MountsOf(bp.tail) + 2 * MountsOf(bp.wing);
    }
}

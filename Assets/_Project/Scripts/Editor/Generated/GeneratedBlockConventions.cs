namespace PulseFactor.EditorTools
{
    // Contrato com o SpaceshipMaker (src/core/conventions.ts): nomes de nós, materiais e pastas.
    public static class GeneratedBlockConventions
    {
        public const string SourceFolder = "Assets/_Project/Art/Generated";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Blocks/Generated";
        public const string DataFolder = "Assets/_Project/Data/Ships/Blocks/Generated";
        public const string MaterialFolder = "Assets/_Project/Materials/Generated";
        public const string MetaSuffix = ".block.json";

        public const string ColBoxPrefix = "COL_Box_";
        public const string ColConvexPrefix = "COL_Convex_";
        public const string Exterior = "Exterior";
        public const string Glass = "Glass";
        public const string Decals = "Decals";

        public const string Primary = "CH_Primary";
        public const string Secondary = "CH_Secondary";
        public const string Accent = "CH_Accent";
        public const string ChGlass = "CH_Glass";
        public const string Emissive = "CH_Emissive";
        public const string Interior = "CH_Interior";
        public const string ChScreen = "CH_Screen";
        public const string Decal = "CH_Decal";

        public const string CockpitGlassMaterial = "M_CockpitGlass";

        // Canal de pintura (PaintableRegion) de cada material; -1 = não pintável.
        public static int PaintChannel(string material) => material switch
        {
            Primary => 0,
            Secondary => 1,
            Accent => 2,
            _ => -1,
        };

        // Fabricantes da ferramenta → id do ManufacturerDef do jogo.
        public static string ManufacturerId(string tool) => tool switch
        {
            "hauling" => "masterhauling",
            _ => tool,
        };
    }
}

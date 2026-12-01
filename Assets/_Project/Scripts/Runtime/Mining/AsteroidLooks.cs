using UnityEngine;

namespace PulseFactor
{
    // Visual dos asteroides: malha do kit em niveis de detalhe (perto -> longe) e material com GPU instancing.
    // Sem malhas (testes, kit ausente), os campos voltam para a esfera simples.
    public static class AsteroidLooks
    {
        public static Mesh[] Lods;          // do mais detalhado para o mais leve
        public static Material Material;

        // Altura na tela (fracao) abaixo da qual cada nivel cede para o proximo; o ultimo vira "sumido".
        static readonly float[] Transitions = { 0.09f, 0.025f, 0.003f };

        public static bool Ready => Lods != null && Lods.Length > 0 && Material;

        // ---------- Minerio na rocha (pedido do autor, 2026-12-01; shader AsteroidRock) ----------
        // A aparencia entrega o recurso. Sem recurso: a rocha padrao (Material), tambem nas rochas de enfeite.
        public struct OreLook
        {
            public Color color, color2;
            public float amount, veins, metal, smooth, sparkle, glow;
        }

        static OreLook O(Color c, Color c2, float amount, float veins, float metal, float smooth, float sparkle = 0f, float glow = 0f) =>
            new() { color = c, color2 = c2, amount = amount, veins = veins, metal = metal, smooth = smooth, sparkle = sparkle, glow = glow };

        static readonly Color None = new(0, 0, 0, 0);
        static readonly System.Collections.Generic.Dictionary<string, OreLook> Ores = new()
        {
            // Ferro: avermelhado com laranja (ferrugem).
            ["iron"] = O(new Color(0.55f, 0.2f, 0.09f), new Color(0.86f, 0.46f, 0.16f, 1f), 0.6f, 0.3f, 0.3f, 0.35f),
            // Cobre: laranja com azul-esverdeado (cobre oxidado).
            ["copper"] = O(new Color(0.85f, 0.43f, 0.16f), new Color(0.25f, 0.78f, 0.72f, 1f), 0.6f, 0.55f, 0.65f, 0.55f),
            // Ouro: veios finos e pontos dourados que brilham no sol.
            ["gold"] = O(new Color(1f, 0.76f, 0.22f), None, 0.3f, 0.85f, 1f, 0.8f, sparkle: 3f),
            // Platina: prata clara com pontos brilhantes.
            ["platinum"] = O(new Color(0.86f, 0.87f, 0.92f), None, 0.35f, 0.75f, 1f, 0.78f, sparkle: 1.6f),
            // Cobalto: veios azul-escuros.
            ["cobalt"] = O(new Color(0.16f, 0.32f, 0.9f), new Color(0.35f, 0.55f, 1f, 1f), 0.65f, 0.6f, 0.5f, 0.55f),
            // Titanio: cinza claro em placas.
            ["titanium"] = O(new Color(0.84f, 0.86f, 0.9f), None, 0.75f, 0.15f, 0.7f, 0.6f),
            // Gelo: placas brancas e azuladas, lisas.
            ["ice"] = O(new Color(0.85f, 0.94f, 1f), new Color(0.55f, 0.78f, 1f, 1f), 0.95f, 0.05f, 0f, 0.9f),
            // Liborium: roxo, lilas e azul, com brilho proprio.
            ["liborium"] = O(new Color(0.66f, 0.42f, 1f), new Color(0.35f, 0.62f, 1f, 1f), 0.55f, 0.65f, 0.35f, 0.75f, sparkle: 1f, glow: 0.9f),
        };

        static readonly System.Collections.Generic.Dictionary<string, Material> oreMaterials = new();

        // Material da rocha com o minerio deste recurso (um por recurso, com instancing).
        public static Material MaterialFor(ResourceDef resource)
        {
            if (!Material || !resource || !Ores.TryGetValue(resource.id, out var look)) return Material;
            if (oreMaterials.TryGetValue(resource.id, out var m) && m) return m;
            m = new Material(Material) { name = "Rock_" + resource.id, enableInstancing = true };
            Apply(m, look);
            return oreMaterials[resource.id] = m;
        }

        public static void Apply(Material m, OreLook look)
        {
            m.SetColor("_OreColor", look.color);
            m.SetColor("_OreColor2", look.color2);
            m.SetFloat("_OreAmount", look.amount);
            m.SetFloat("_OreVeins", look.veins);
            m.SetFloat("_OreMetal", look.metal);
            m.SetFloat("_OreSmooth", look.smooth);
            m.SetFloat("_Sparkle", look.sparkle);
            m.SetFloat("_OreGlow", look.glow);
        }

        // Escala do desenho pela malha da rocha (umas 3 manchas grandes de ponta a ponta).
        public static void Init(Mesh[] lods, Material material)
        {
            Lods = lods;
            Material = material;
            oreMaterials.Clear();
            if (!material || lods == null || lods.Length == 0 || !material.HasProperty("_NoiseScale")) return;
            material.enableInstancing = true;
            var size = lods[0].bounds.size;
            material.SetFloat("_NoiseScale", 3f / Mathf.Max(1e-3f, Mathf.Max(size.x, Mathf.Max(size.y, size.z))));
        }

        // Normaliza a malha: centro no pivo e diametro 1 (como a esfera primitiva).
        public static (Vector3 offset, float scale) Fit(Mesh mesh)
        {
            var b = mesh.bounds;
            float s = 1f / Mathf.Max(1e-3f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
            return (-b.center * s, s);
        }

        // Filhos com cada nivel e um LODGroup na raiz (Unity escolhe o nivel e some com os pequenos).
        public static void Dress(GameObject root, bool shadows, Material material = null)
        {
            int n = Mathf.Min(Lods.Length, Transitions.Length);
            var lods = new LOD[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("LOD" + i);
                go.transform.SetParent(root.transform, false);
                var (offset, scale) = Fit(Lods[i]);
                go.transform.localPosition = offset;
                go.transform.localScale = Vector3.one * scale;
                go.AddComponent<MeshFilter>().sharedMesh = Lods[i];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material ? material : Material;
                r.shadowCastingMode = shadows && i == 0 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                lods[i] = new LOD(Transitions[i], new Renderer[] { r });
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }
    }
}

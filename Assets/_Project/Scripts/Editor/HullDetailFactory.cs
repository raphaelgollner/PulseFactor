using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Detalhe Cassette Futurism no casco (pedido do autor, 2026-11-27). O normal NAO vai na textura-paleta do
    // POLYGON (as faces de varias pecas apontam para o mesmo quadradinho de cor e o detalhe sairia esticado ou
    // repetido): o shader PulseFactor/HullDetail projeta este normal em tamanho real, pelas 3 direcoes do objeto,
    // e so nas cores de casco (claras e pouco saturadas).
    // Aqui se gera o normal (repete nas bordas): placas com frisos fundos, fileiras de rebites, grelhas de
    // ventilacao, escotilhas em relevo e rebaixadas. E se fazem os materiais de casco a partir dos do pacote.
    //   -executeMethod PulseFactor.EditorTools.HullDetailFactory.Generate
    public static class HullDetailFactory
    {
        public const string NormalPath = "Assets/_Project/Visuals/Textures/HullDetail_Normal.png";
        internal const string MatFolder = "Assets/PolygonSciFiSpace/PulseFactor"; // derivados do pacote: fora do git
        const int Size = 1024;

        [MenuItem("PulseFactor/Generate Hull Detail Normal")]
        public static void Generate()
        {
            var h = Height(12345);
            var tex = ToNormal(h, 6f);
            Directory.CreateDirectory(Path.GetDirectoryName(NormalPath));
            File.WriteAllBytes(NormalPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(NormalPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(NormalPath);
            imp.textureType = TextureImporterType.NormalMap;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.maxTextureSize = Size;
            imp.SaveAndReimport();
        }

        // Material de casco: copia do material do pacote com o shader de detalhe. tiling = repeticoes por metro.
        public static Material Detailed(Material src, string name, float tiling, float strength = 1f)
        {
            if (!src) return null;
            var shader = Shader.Find("PulseFactor/HullDetail");
            if (!AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath)) Generate();
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
            if (!shader || !normal) return src;
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(src) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            // Nesta ordem: CopyPropertiesFromMaterial tambem traz o shader do original.
            mat.CopyPropertiesFromMaterial(src);
            mat.shader = shader;
            mat.shaderKeywords = src.shaderKeywords;
            mat.globalIlluminationFlags = src.globalIlluminationFlags;
            mat.SetTexture("_DetailNormal", normal);
            mat.SetFloat("_DetailTiling", tiling);
            mat.SetFloat("_DetailStrength", strength);
            mat.SetFloat("_DetailMinBright", 0.05f); // cinzas medios tambem (os escuros e as listras ficam lisos)
            Finish(mat);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        // Acabamento do metal (pacote visual 1, 2026-12-01): o pacote vem com brilho 0,2 e metal 0, e o casco nao
        // refletia nada. Naves ficam acetinadas e pegam a cor do ceu do setor; estacoes um pouco mais foscas; o casco
        // pirata segue sujo e quase fosco.
        public static void Finish(Material mat)
        {
            if (!mat || !mat.HasProperty("_Smoothness")) return;
            string n = mat.name;
            (float smooth, float metal) = n.Contains("Pirate") ? (0.22f, 0.2f)
                : n.Contains("Station") || n.Contains("Worlds") || n.Contains("Gate") || n.EndsWith("_01_A") ? (0.42f, 0.25f)
                : (0.55f, 0.35f);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Glossiness", smooth);
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }

        // Aplica o acabamento nos materiais de casco que ja existem (e no material base do pacote, usado nas estacoes).
        public static void FinishAll()
        {
            var paths = AssetDatabase.FindAssets("t:Material", new[] { MatFolder }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            paths.Add("Assets/PolygonSciFiSpace/Materials/PolygonScifiSpace_Material_01_A.mat");
            foreach (var path in paths)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) continue;
                Finish(mat);
                EditorUtility.SetDirty(mat);
                Debug.Log($"[HullFinish] {path}: {mat.GetFloat("_Smoothness")} / {mat.GetFloat("_Metallic")}");
            }
            AssetDatabase.SaveAssets();
        }

        // ---------- Altura ----------

        static float[] Height(int seed)
        {
            var rng = new System.Random(seed);
            var h = new float[Size * Size];
            for (int i = 0; i < h.Length; i++) h[i] = 0.5f;

            // Grade de 4 x 4 placas grandes, cada uma dividida em placas menores (corte em x ou y, 1 a 3 vezes).
            const int Cells = 4;
            int cell = Size / Cells;
            for (int cy = 0; cy < Cells; cy++)
                for (int cx = 0; cx < Cells; cx++)
                    Split(h, rng, cx * cell, cy * cell, cell, cell, 0);
            return h;
        }

        static void Split(float[] h, System.Random rng, int x, int y, int w, int hgt, int depth)
        {
            bool canX = w > 96, canY = hgt > 96;
            if (depth < 3 && (canX || canY) && rng.NextDouble() < (depth == 0 ? 0.95 : 0.6))
            {
                bool cutX = canX && (!canY || rng.NextDouble() < 0.5);
                if (cutX)
                {
                    int c = Snap(w * (0.3f + (float)rng.NextDouble() * 0.4f));
                    Split(h, rng, x, y, c, hgt, depth + 1);
                    Split(h, rng, x + c, y, w - c, hgt, depth + 1);
                }
                else
                {
                    int c = Snap(hgt * (0.3f + (float)rng.NextDouble() * 0.4f));
                    Split(h, rng, x, y, w, c, depth + 1);
                    Split(h, rng, x, y + c, w, hgt - c, depth + 1);
                }
                return;
            }
            Panel(h, rng, x, y, w, hgt);
        }

        static int Snap(float v) => Mathf.Max(16, Mathf.RoundToInt(v / 16f) * 16);

        // Uma placa: friso em volta, as vezes rebites, grelha, escotilha em relevo ou rebaixada.
        static void Panel(float[] h, System.Random rng, int x, int y, int w, int hgt)
        {
            // Friso: canal de 4 px com borda chanfrada.
            for (int j = 0; j < hgt; j++)
                for (int i = 0; i < w; i++)
                {
                    int edge = Mathf.Min(Mathf.Min(i, w - 1 - i), Mathf.Min(j, hgt - 1 - j));
                    if (edge < 2) Set(h, x + i, y + j, 0.18f);
                    else if (edge < 5) Set(h, x + i, y + j, Mathf.Lerp(0.18f, 0.5f, (edge - 1) / 4f));
                }

            double roll = rng.NextDouble();
            if (roll < 0.45)
            {
                // Rebites ao longo das bordas (ou so em duas).
                bool all = rng.NextDouble() < 0.5;
                const int Step = 18, In = 10;
                for (int i = In; i < w - In; i += Step) { Rivet(h, x + i, y + In); if (all) Rivet(h, x + i, y + hgt - 1 - In); }
                if (all) for (int j = In + Step; j < hgt - In - Step / 2; j += Step) { Rivet(h, x + In, y + j); Rivet(h, x + w - 1 - In, y + j); }
            }
            double kind = rng.NextDouble();
            int mx = w / 5, my = hgt / 5;
            if (kind < 0.22 && w > 80 && hgt > 64)
            {
                // Grelha: lamelas em dente de serra dentro de um rebaixo.
                Box(h, x + mx, y + my, w - 2 * mx, hgt - 2 * my, -0.12f, 3);
                bool horizontal = w >= hgt;
                int len = horizontal ? hgt - 2 * my : w - 2 * mx;
                for (int j = 6; j < len - 6; j++)
                    for (int i = 6; i < (horizontal ? w - 2 * mx : hgt - 2 * my) - 6; i++)
                    {
                        float saw = (j % 10) / 10f;
                        int px = horizontal ? x + mx + i : x + mx + j;
                        int py = horizontal ? y + my + j : y + my + i;
                        Set(h, px, py, 0.38f + saw * 0.16f);
                    }
            }
            else if (kind < 0.42 && w > 64 && hgt > 64)
                Box(h, x + mx, y + my, w - 2 * mx, hgt - 2 * my, rng.NextDouble() < 0.5 ? 0.07f : -0.07f, 4); // escotilha
            else if (kind < 0.55 && w > 96)
            {
                // Faixa de servico: canal fino atravessando a placa.
                int yy = y + hgt / 2 - 3;
                for (int i = 12; i < w - 12; i++) for (int j = 0; j < 6; j++) Set(h, x + i, yy + j, j is 0 or 5 ? 0.42f : 0.34f);
            }
        }

        static void Box(float[] h, int x, int y, int w, int hgt, float delta, int bevel)
        {
            for (int j = 0; j < hgt; j++)
                for (int i = 0; i < w; i++)
                {
                    int edge = Mathf.Min(Mathf.Min(i, w - 1 - i), Mathf.Min(j, hgt - 1 - j));
                    float k = Mathf.Clamp01((edge + 1f) / bevel);
                    Add(h, x + i, y + j, delta * k);
                }
        }

        static void Rivet(float[] h, int cx, int cy)
        {
            const float R = 3.2f;
            for (int j = -4; j <= 4; j++)
                for (int i = -4; i <= 4; i++)
                {
                    float d = Mathf.Sqrt(i * i + j * j);
                    if (d < R) Add(h, cx + i, cy + j, 0.09f * Mathf.Sqrt(1f - (d / R) * (d / R)));
                }
        }

        static int Wrap(int v) => ((v % Size) + Size) % Size;
        static void Set(float[] h, int x, int y, float v) => h[Wrap(y) * Size + Wrap(x)] = v;
        static void Add(float[] h, int x, int y, float v) => h[Wrap(y) * Size + Wrap(x)] += v;

        // ---------- Normal ----------

        static Texture2D ToNormal(float[] h, float strength)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false, true);
            var px = new Color32[Size * Size];
            float H(int x, int y) => h[Wrap(y) * Size + Wrap(x)];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    // Sobel (repete nas bordas).
                    float dx = (H(x + 1, y - 1) + 2 * H(x + 1, y) + H(x + 1, y + 1)) - (H(x - 1, y - 1) + 2 * H(x - 1, y) + H(x - 1, y + 1));
                    float dy = (H(x - 1, y + 1) + 2 * H(x, y + 1) + H(x + 1, y + 1)) - (H(x - 1, y - 1) + 2 * H(x, y - 1) + H(x + 1, y - 1));
                    var n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    px[y * Size + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), (byte)((n.z * 0.5f + 0.5f) * 255), 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}

using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Padrao dos materiais POLYGON (2026-11-28, pedido do autor):
    //   - borda (_RimColor) rosa/magenta da Synty vira ambar fraco em TODOS os materiais dos pacotes (naves, estacoes,
    //     portal) e nas nossas copias PF_*; o mesmo tom que o portal ja usava (0,32; 0,2; 0,08);
    //   - Sci-Fi Worlds: materiais com shader que nao roda no URP (Standard antigo, particulas legadas, shaders do
    //     Amplify que nao compilam) viram URP Lit/Unlit com a mesma textura e cor.
    // Mexe direto nos materiais dos pacotes (pastas fora do git). Rodar de novo se o pacote for reimportado.
    //   -executeMethod PulseFactor.EditorTools.PolygonMaterials.Apply
    public static class PolygonMaterials
    {
        public static readonly Color Rim = new(0.32f, 0.2f, 0.08f, 1f);
        static readonly string[] Folders = { "Assets/PolygonSciFiSpace", "Assets/PolygonSciFiWorlds" };

        [MenuItem("PulseFactor/POLYGON Materials Standard")]
        public static void Apply()
        {
            int rims = 0, fixedMats = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Material", Folders).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) continue;
                if (path.StartsWith("Assets/PolygonSciFiWorlds") && Broken(m)) { Convert(m); fixedMats++; }
                if (m.HasProperty("_RimColor") && Pinkish(m.GetColor("_RimColor")))
                {
                    m.SetColor("_RimColor", Rim);
                    EditorUtility.SetDirty(m);
                    rims++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[PolygonMaterials] borda ambar em {rims} materiais; {fixedMats} materiais do Sci-Fi Worlds passados para o URP");
        }

        // Rosa, magenta ou lilas forte (vermelho e azul bem acima do verde).
        static bool Pinkish(Color c) => c.r > 0.5f && c.b > 0.3f && c.r - c.g > 0.35f && c.b - c.g > 0.15f;

        static bool Broken(Material m) => !m.shader || !m.shader.isSupported || m.shader.name.Contains("InternalError")
                                          || m.shader.name == "Standard" || m.shader.name.StartsWith("Legacy Shaders");

        static void Convert(Material m)
        {
            var tex = m.mainTexture;
            if (!tex)
                foreach (var name in m.GetTexturePropertyNames())
                    if (m.GetTexture(name) is Texture t) { tex = t; break; }
            var color = m.HasProperty("_Color") ? m.GetColor("_Color") : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            string old = m.shader ? m.shader.name : "";
            bool additive = old.Contains("Particles") || m.name.StartsWith("FX_") || m.name.Contains("Holo") || m.name.Contains("Glow");
            bool sky = m.name.Contains("Sky") || m.name.Contains("Planet") || m.name.Contains("Cloud");
            m.shader = Shader.Find(additive || sky ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", color);
            if (additive)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 2f); // aditivo
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3000;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                m.SetInt("_ZWrite", 0);
            }
            EditorUtility.SetDirty(m);
        }
    }
}

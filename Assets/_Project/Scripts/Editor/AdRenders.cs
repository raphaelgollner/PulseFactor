using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Renders com fundo transparente para os anuncios das estacoes (mockups de 2026-11-27, Docs/Art/make_ads.py).
    // Saem em Docs/Art/Ads/renders (fora do git: imagens das pecas do pacote POLYGON).
    //   -executeMethod PulseFactor.EditorTools.AdRenders.Run
    public static class AdRenders
    {
        const string Out = "Docs/Art/Ads/renders";

        public static void Run()
        {
            Directory.CreateDirectory(Out);
            Shot("pioneer", Load("Assets/_Project/Prefabs/Ships/Pioneer.prefab"), 215f, 18f, 0.55f);
            Shot("apollo", Load(CorpStationFactory.PrefabPath("apollo")), 30f, -26f, 0.95f); // de cima
            Shot("kessel_den", Load(CorpStationFactory.PrefabPath("kessel_den")), 40f, -24f, 0.95f);
            foreach (var name in new[] { "SM_Ship_Fighter_Heavy_01", "SM_Ship_Transport_01", "SM_Ship_Stealth_02", "SM_Ship_Fighter_03", "SM_Ship_Cruiser_01" })
                Shot(name, Pack(name), 35f, 16f, 0.55f); // nariz em +Z no pacote: mesmo angulo da Pioneer (nariz -Z, 215)
            // Telas do pacote (candidatas para os anuncios).
            foreach (var screen in new[] { "SM_Prop_Screen_01", "SM_Prop_Screen_02", "SM_Prop_Screen_03", "SM_Prop_Screen_04", "SM_Prop_Screen_05",
                         "SM_Prop_Screen_06", "SM_Prop_Screen_07", "SM_Prop_Screen_08", "SM_Prop_Screen_09", "SM_Prop_Screen_10", "SM_Prop_Screen_11",
                         "SM_Prop_Screen_Small_01", "SM_Prop_Screen_Small_02", "SM_Hud_Screen_Backing_01" })
                // As grandes vem deitadas (face para cima): vistas de cima; as pequenas ja vem em pe.
                Shot("screen_" + screen.Replace("SM_", ""), Pack(screen), screen.Contains("Small") ? 15f : 195f, screen.Contains("Small") ? 10f : -62f, 0.6f);
            // Portal: anel de fora, anel de dentro (girado) e o brilho, todos na mesma origem.
            var gate = new GameObject("Gate");
            foreach (var (part, roll) in new[] { ("SM_Veh_WarpGate_Outer_01", 0f), ("SM_Veh_WarpGate_Inner_01", 22f), ("SM_Veh_WarpGate_Glow_01", 0f) })
            {
                var p = Pack(part);
                if (!p) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(p, gate.transform);
                g.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            }
            // O anel do pacote vem deitado (eixo em Y): em pe, de frente e de tres quartos.
            gate.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Shot("warpgate", gate, 180f, 4f, 0.5f, keep: true);
            gate.transform.position = Vector3.zero;
            Shot("warpgate_side", gate, 215f, 12f, 0.5f, keep: true);
            Object.DestroyImmediate(gate);
        }

        // Cargueiras da Magna (Ship Builder do autor, nariz em -Z como a Pioneer): para os anuncios da Magna.
        public static void Cargox()
        {
            Directory.CreateDirectory(Out);
            foreach (var n in MagnaShips.Prefabs)
                Shot(n.ToLowerInvariant(), Load($"{ShipBuild.OutFolder}/{n}.prefab"), 215f, 18f, 0.55f, rimColor: new Color(1f, 0.8f, 0.55f));
        }

        // Todas as naves do Ship Builder (Prefabs/Ships/Built), para os anuncios de nave nova (2026-11-28: Heavy Duty
        // Daddy e Duval Light). Arquivo = nome do prefab em minusculas (magna_heavy_duty_daddy.png).
        //   -executeMethod PulseFactor.EditorTools.AdRenders.BuiltShips
        public static void BuiltShips()
        {
            Directory.CreateDirectory(Out);
            foreach (var path in Directory.GetFiles(ShipBuild.OutFolder, "*.prefab"))
            {
                var n = Path.GetFileNameWithoutExtension(path);
                Shot(n.ToLowerInvariant(), Load(path.Replace('\\', '/')), 215f, 18f, 0.55f, rimColor: new Color(1f, 0.8f, 0.55f));
            }
        }

        public static void ApolloShot() => Shot("apollo", Load(CorpStationFactory.PrefabPath("apollo")), 30f, -26f, 0.95f);

        // Materiais do pacote com shader que o URP nao desenha (saem rosa): brilho vira Unlit ciano, o resto Lit.
        static Material glow, lit;
        static void FixMaterials(GameObject go)
        {
            glow ??= MakeGlow();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    // Luz de borda rosa dos materiais da Synty (_RimColor): ambar fraco, na nossa paleta.
                    if (m && m.HasProperty("_RimColor"))
                    {
                        var warm = new Material(m);
                        warm.SetColor("_RimColor", new Color(0.32f, 0.2f, 0.08f, 1f));
                        mats[i] = m = warm;
                        changed = true;
                    }
                    if (m && m.shader && m.shader.name.StartsWith("PulseFactor/")) continue; // casco do jogo (HullDetail)
                    bool broken = !m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("Error")
                                  || m.shader.name.StartsWith("Legacy") || m.shader.name.StartsWith("Particles/") || m.shader.name == "Standard";
                    if (!broken) continue;
                    bool isGlow = r.name.Contains("Glow") || (m && m.name.Contains("Glow"));
                    if (isGlow) mats[i] = glow;
                    else
                    {
                        lit ??= new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        var copy = new Material(lit);
                        if (m && m.HasProperty("_MainTex")) copy.SetTexture("_BaseMap", m.GetTexture("_MainTex"));
                        if (m && m.HasProperty("_Color")) copy.SetColor("_BaseColor", m.GetColor("_Color"));
                        mats[i] = copy;
                    }
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        static Material MakeGlow()
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", new Color(0.35f, 0.9f, 1f, 1f));
            return m;
        }

        // Diagnostico: a mesma peca em varios angulos (para achar a frente).
        public static void Angles()
        {
            Directory.CreateDirectory(Out + "/angles");
            foreach (var n in new[] { "SM_Ship_Fighter_Heavy_01", "SM_Ship_Transport_01", "SM_Prop_Screen_02", "SM_Prop_Screen_Small_01" })
                foreach (var (yaw, pitch) in new[] { (0f, 10f), (90f, 10f), (180f, 10f), (270f, 10f), (180f, -70f), (0f, -70f) })
                    Shot($"angles/{n}_{yaw:0}_{pitch:0}", Pack(n), yaw, pitch, 0.6f);
        }

        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        static GameObject Pack(string name)
        {
            var guid = AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/PolygonSciFiSpace/Prefabs" })
                .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            return guid != null ? Load(AssetDatabase.GUIDToAssetPath(guid)) : null;
        }

        static void Shot(string file, GameObject prefabOrInstance, float yaw, float pitch, float zoom, bool keep = false, Color? rimColor = null)
        {
            if (!prefabOrInstance) { Debug.LogWarning("[AdRenders] sem " + file); return; }
            var go = keep ? prefabOrInstance : Object.Instantiate(prefabOrInstance);
            go.transform.position = new Vector3(0f, -5000f, 0f);
            FixMaterials(go);
            var rs = go.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer or SkinnedMeshRenderer).ToArray();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);

            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.9f, 0.78f);
            key.intensity = 2.6f;
            key.transform.rotation = Quaternion.Euler(35f, yaw + 60f, 0f);
            var rim = new GameObject("Rim").AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = rimColor ?? new Color(0.45f, 0.75f, 1f);
            rim.intensity = 1.6f;
            rim.transform.rotation = Quaternion.Euler(-15f, yaw + 200f, 0f);
            var ambient = RenderSettings.ambientLight;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.46f);

            const int W = 1600, H = 1000;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            var cam = new GameObject("AdCam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 30f;
            cam.targetTexture = rt;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20000f;
            float dist = b.extents.magnitude / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * zoom;
            var dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
            cam.transform.position = b.center - dir * dist;
            cam.transform.LookAt(b.center);
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes($"{Out}/{file}.png", tex.EncodeToPNG());

            RenderSettings.ambientLight = ambient;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(cam.gameObject);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(key.gameObject);
            Object.DestroyImmediate(rim.gameObject);
            if (!keep) Object.DestroyImmediate(go);
        }
    }
}

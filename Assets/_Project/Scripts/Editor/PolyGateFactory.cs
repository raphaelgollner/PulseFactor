using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Portal de salto novo com as pecas do POLYGON (playtest ALPHA 2, 2026-11-27): anel de fora fixo
    // (SM_Veh_WarpGate_Outer_01), anel de dentro girando (Inner_01) e o brilho girando ao contrario e pulsando
    // (Glow_01). As pecas vem deitadas (eixo em Y): ficam em pe com o eixo em Z, que e por onde o jogo atravessa.
    // Colisao so no anel de fora; o meio fica livre. Telas de anuncio da Federacao dos dois lados (120 m).
    //   Prefab: Prefabs/JumpGate/PolyGate.prefab (usado pelo GameBootstrap no lugar do portal do kit).
    public static class PolyGateFactory
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/JumpGate/PolyGate.prefab";
        const float OuterRadius = 1100f; // como o portal do kit (~280 m x 4)

        [MenuItem("PulseFactor/Generate Jump Gate (POLYGON)")]
        public static void Save()
        {
            if (!PolyStationFactory.PackInstalled) { Debug.LogWarning("[PulseFactor] POLYGON nao instalado: portal nao gerado."); return; }
            var root = new GameObject("PolyGate");
            // As tres pecas ficam no pivo do pacote, que e o eixo do anel (teste do autor, 2026-11-28: Inner e Glow
            // filhos do Outer, girando, ficam alinhados). Centrar pela caixa deslocava tudo: o anel de fora tem tres
            // "patas" e a caixa dele nao fica no eixo, entao o anel de dentro e o brilho giravam em volta de outro ponto.
            var outer = Part(root.transform, "SM_Veh_WarpGate_Outer_01", "Outer", 0f, Vector3.zero);
            if (!outer) { Object.DestroyImmediate(root); return; }
            var ob = KitStationFactory.BoundsOf(outer);
            float scale = OuterRadius / Mathf.Max(ob.extents.x, ob.extents.y);
            var center = Vector3.zero; // so o Inner e o Glow giram (holders na origem = eixo); o Outer fica parado
            var innerSpin = Holder(root.transform, "InnerSpin", 7f);
            var inner = Part(innerSpin, "SM_Veh_WarpGate_Inner_01", "Inner", 0f, center);
            var glowSpin = Holder(root.transform, "GlowSpin", -4f);
            var glow = Part(glowSpin, "SM_Veh_WarpGate_Glow_01", "Glow", 0f, center);
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            root.transform.localScale = Vector3.one * scale;

            // So o anel de fora colide (malha do proprio anel); dentro, brilho e anel interno sem colisor.
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var mf in outer.GetComponentsInChildren<MeshFilter>(true))
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            FixGlow(glow);
            FixGlow(inner, onlyBroken: true);

            // Abertura: o raio de dentro do anel interno (o menor dos dois aneis por dentro).
            // Abertura: o buraco do meio (dentro do anel de brilho) mede ~41% do raio do anel na foto; 38% deixa
            // folga para nao pegar a estrutura. A caixa do brilho nao serve (a malha passa do buraco visivel).
            float opening = OuterRadius * 0.38f;
            WarmRim(root.transform);
            root.AddComponent<GateModel>().openingRadius = opening;
            Core(root.transform, opening, scale);

            // Luz do brilho, pulsando junto.
            var lightGo = new GameObject("GlowLight");
            lightGo.transform.SetParent(root.transform, false);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.45f, 0.85f, 1f);
            l.range = OuterRadius * 3f; // o alcance da luz nao segue a escala
            l.intensity = 4f;
            l.shadows = LightShadows.None;
            if (glow)
            {
                var pulse = glow.gameObject.AddComponent<GatePulse>();
                pulse.glowLight = l;
                pulse.lightIntensity = 4f;
            }

            // Telas de anuncio: prefab proprio (GateAds.prefab, 2026-11-30), encaixado no portal. O autor edita esse
            // prefab a vontade (posicao, molduras, ciclo no AdBoard); refazer o portal nao mexe nele.
            if (!File.Exists(AdsPath)) BuildAds();
            var adsInstance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AdsPath), root.transform);
            adsInstance.name = "AdBoards";
            adsInstance.transform.localScale = Vector3.one / scale; // em metros

            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[PolyGate] escala {scale:0.0}, raio {OuterRadius} m, abertura {opening:0} m -> {PrefabPath}");
        }

        public const string AdsPath = "Assets/_Project/Prefabs/JumpGate/GateAds.prefab";

        // Anuncios do portal em metros: duas telas de cada lado do anel, olhando para quem chega, e a placa da
        // Federacao embaixo. Cada moldura tem o AdBoard com o ciclo "gate" (trocavel no inspetor).
        static void BuildAds()
        {
            AdBoards.SaveCycles();
            var ads = new GameObject("GateAds").transform;
            float side = OuterRadius + 260f;
            int n = 0;
            foreach (float face in new[] { 1f, -1f })
                foreach (float sx in new[] { -1f, 1f })
                {
                    var pos = new Vector3(sx * side, sx * 120f * face, face * 60f);
                    // A tela olha para -Z local: de frente para +Z => rotacao 180.
                    var rot = Quaternion.Euler(0f, face > 0 ? 180f : 0f, 0f) * Quaternion.Euler(0f, -sx * face * 14f, 0f);
                    bool vertical = n % 2 == 1;
                    AdBoards.Single(ads, pos, rot, vertical ? 56f : 130f, vertical, vertical ? AdBoards.GateTall : AdBoards.GateWide, n++);
                }
            foreach (float face in new[] { 1f, -1f })
                AdBoards.Plate(ads, new Vector3(0f, -(OuterRadius + 170f), face * 40f), Quaternion.Euler(0f, face > 0 ? 180f : 0f, 0f), 260f, "style_plate_fed");
            SaveAds(ads.gameObject);
            Object.DestroyImmediate(ads.gameObject);
        }

        static void SaveAds(GameObject ads)
        {
            var cycle = AdBoards.Cycle("gate");
            foreach (Transform board in ads.transform)
                if (board.name.StartsWith("AdBoard_"))
                {
                    var ab = board.GetComponent<AdBoard>();
                    if (!ab) ab = board.gameObject.AddComponent<AdBoard>();
                    ab.cycle = cycle;
                    ab.Apply();
                }
            Directory.CreateDirectory(Path.GetDirectoryName(AdsPath));
            PrefabUtility.SaveAsPrefabAsset(ads, AdsPath);
        }

        // Tira os anuncios de dentro do PolyGate.prefab que ja existe (mantem o portal como esta) e poe o GateAds no
        // lugar, na mesma posicao.
        [MenuItem("PulseFactor/Jump Gate: separar anuncios (GateAds.prefab)")]
        public static void SplitAds()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var old = root.transform.Find("AdBoards");
            if (!old || PrefabUtility.IsAnyPrefabInstanceRoot(old.gameObject)) { Debug.Log("[PolyGate] anuncios ja separados"); PrefabUtility.UnloadPrefabContents(root); return; }
            AdBoards.SaveCycles();
            var copy = Object.Instantiate(old.gameObject);
            copy.name = "GateAds";
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            copy.transform.localScale = Vector3.one;
            SaveAds(copy);
            Object.DestroyImmediate(copy);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AdsPath), root.transform);
            inst.name = "AdBoards";
            inst.transform.SetLocalPositionAndRotation(old.localPosition, old.localRotation);
            inst.transform.localScale = old.localScale;
            inst.transform.SetSiblingIndex(old.GetSiblingIndex());
            Object.DestroyImmediate(old.gameObject);
            RepairPulses(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[PolyGate] anuncios separados -> " + AdsPath);
        }

        // O GatePulse vivia dentro do GateModel.cs e ficou "script faltando" no Glow e no Core (2026-11-30): tira o
        // componente quebrado e poe o certo, com os mesmos valores do gerador.
        static void RepairPulses(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name is not ("Glow" or "Core")) continue;
                if (GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject) == 0 && t.GetComponent<GatePulse>()) continue;
                var pulse = t.GetComponent<GatePulse>();
                if (!pulse) pulse = t.gameObject.AddComponent<GatePulse>();
                if (t.name == "Glow")
                {
                    var light = root.transform.Find("GlowLight");
                    pulse.glowLight = light ? light.GetComponent<Light>() : null;
                    pulse.lightIntensity = 4f;
                }
                else pulse.amount = 0.05f;
            }
        }

        // Luz de borda rosa dos materiais da Synty (_RimColor): copias com ambar fraco, so para o portal.
        static void WarmRim(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!m || !m.HasProperty("_RimColor")) continue;
                    string path = $"Assets/PolygonSciFiSpace/PulseFactor/PF_Gate_{m.name}.mat";
                    var warm = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!warm) { warm = new Material(m); AssetDatabase.CreateAsset(warm, path); }
                    warm.CopyPropertiesFromMaterial(m);
                    warm.SetColor("_RimColor", new Color(0.32f, 0.2f, 0.08f, 1f));
                    EditorUtility.SetDirty(warm);
                    mats[i] = warm;
                }
                r.sharedMaterials = mats;
            }
        }

        static Transform Holder(Transform parent, string name, float spin)
        {
            var h = new GameObject(name).transform;
            h.SetParent(parent, false);
            h.gameObject.AddComponent<Spin>().degreesPerSecond = spin;
            return h;
        }

        // Brilho forte no centro (pedido do autor, 2026-11-28): disco de vortice aditivo cobrindo a abertura,
        // girando e pulsando, para mostrar que o portal esta ativo.
        static void Core(Transform root, float opening, float scale)
        {
            var shader = Shader.Find("PulseFactor/GateCore");
            if (!shader) { Debug.LogWarning("[PolyGate] shader GateCore nao encontrado"); return; }
            const string path = "Assets/_Project/Materials/Ads/Gate_Core.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetColor("_Color", new Color(0.45f, 0.9f, 1.3f, 1f));
            mat.SetFloat("_Intensity", 1.6f);
            EditorUtility.SetDirty(mat);
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Core";
            quad.transform.SetParent(root, false);
            quad.transform.localScale = Vector3.one * (opening * 2.15f / scale);
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var pulse = quad.AddComponent<GatePulse>();
            pulse.amount = 0.05f;
        }

        // Peca do pacote em pe: eixo Y do modelo vira o Z do portal; centrada na origem (ou no ponto dado).
        static Transform Part(Transform parent, string name, string label, float roll, Vector3? at = null)
        {
            var guid = AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/PolygonSciFiSpace/Prefabs" })
                .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            if (guid == null) { Debug.LogError("[PolyGate] peca nao encontrada: " + name); return null; }
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)), parent, false);
            go.name = label;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, roll);
            if (at.HasValue) { go.transform.localPosition = at.Value; return go.transform; }
            var b = KitStationFactory.BoundsOf(go.transform);
            go.transform.position -= b.center - parent.position;
            return go.transform;
        }

        // O brilho do pacote pode vir com shader que o URP nao desenha: vira um material proprio emissivo ciano.
        static void FixGlow(Transform part, bool onlyBroken = false)
        {
            if (!part) return;
            var path = "Assets/_Project/Materials/Ads/Gate_Glow.mat";
            var glowMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!glowMat)
            {
                glowMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(glowMat, path);
            }
            glowMat.SetColor("_BaseColor", new Color(0.55f, 1.6f, 2.2f, 1f)); // HDR: o bloom faz o brilho
            EditorUtility.SetDirty(glowMat);
            foreach (var r in part.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    bool broken = !m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("Error")
                                  || m.shader.name.StartsWith("Legacy") || m.shader.name.StartsWith("Particles/") || m.shader.name == "Standard";
                    if (!onlyBroken || broken) mats[i] = glowMat;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}

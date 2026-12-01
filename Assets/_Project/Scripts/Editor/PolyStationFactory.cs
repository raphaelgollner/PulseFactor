using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Pecas prontas do pacote POLYGON para estacoes (pousos, holofotes, giroflex, blocos) e o casco com detalhe.
    // A Apollo gerada do pre-alpha saiu em 2026-12-01; ficam as ferramentas usadas pelas outras fabricas.
    public static class PolyStationFactory
    {
        const string Folder = "Assets/_Project/Prefabs/Ships/_PolyTest";
        const string Pack = "Assets/PolygonSciFiSpace/Prefabs";

        internal enum Sit { Bottom, Top, Center }

        public static bool PackInstalled => AssetDatabase.IsValidFolder(Pack);

        internal static void HullDetail(GameObject root)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonSciFiSpace/Materials/PolygonScifiSpace_Material_01_A.mat");
            var hull = HullDetailFactory.Detailed(src, "PF_Hull_Station", 1f / 12f);
            // Sci-Fi Worlds (2026-11-28): os materiais-paleta do pacote (PolygonScifiWorlds_Mat_*) ganham o mesmo casco.
            var worlds = new Dictionary<Material, Material>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m =>
                {
                    if (!m) return m;
                    if (m == src) return hull && hull != src ? hull : m;
                    if (!m.name.StartsWith("PolygonScifiWorlds_Mat_") || !m.shader || m.shader.name != "Universal Render Pipeline/Lit") return m;
                    if (!worlds.TryGetValue(m, out var d)) worlds[m] = d = HullDetailFactory.Detailed(m, "PF_Hull_Worlds_" + m.name.Substring("PolygonScifiWorlds_Mat_".Length), 1f / 12f);
                    return d ? d : m;
                }).ToArray();
        }

        // ---------- Pecas prontas do Station Builder ----------

        // Pouso P (48 m) ou M/G (84 m): piso do pacote com o nome que o jogo usa para criar a doca e as luzes ambar
        // da marcacao amarela. O piso fica com o topo em y = 0 do suporte.
        internal static GameObject Pad(Transform parent, bool large) =>
            Pad(parent, large ? "Landing_Area_M_G" : "Landing_Area_P", large ? PrefabStationBuilder.PadM : PrefabStationBuilder.PadP);

        // Pouso G (140 m, 2026-12-01): so naves G (Landing_Area_G tem tamanho fixo no jogo).
        internal static GameObject PadG(Transform parent) => Pad(parent, "Landing_Area_G", PrefabStationBuilder.PadG);

        static GameObject Pad(Transform parent, string name, float size)
        {
            var pad = new GameObject(name).transform;
            pad.SetParent(parent, false);
            Put(pad, "SM_Bld_Landing_Platform_01", Vector3.zero, 0f, size / 13.22f, Sit.Top);
            PadLights(pad, Vector3.zero, size);
            return pad.gameObject;
        }

        // Refletor num poste de 16 m, mirando 30 m a frente (gire o suporte para apontar).
        internal static GameObject FloodLight(Transform parent)
        {
            var h = new GameObject("Flood_Holder").transform;
            h.SetParent(parent, false);
            Flood(h, Vector3.zero, new Vector3(0f, 0f, 30f), 16f);
            return h.gameObject;
        }

        internal static GameObject BeaconLight(Transform parent)
        {
            var h = new GameObject("Beacon_Holder").transform;
            h.SetParent(parent, false);
            Beacon(h, Vector3.zero, 4f);
            return h.gameObject;
        }

        static GameObject Prefab(string name)
        {
            var guid = AssetDatabase.FindAssets(name + " t:Prefab", new[] { Pack })
                .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            return guid != null ? AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)) : null;
        }

        // Peca posta pela caixa (nao pelo pivo, que varia no pacote): centro em x/z e base, topo ou centro em y.
        internal static Transform Put(Transform parent, string name, Vector3 pos, float yaw = 0f, float scale = 1f, Sit sit = Sit.Bottom)
        {
            var prefab = Prefab(name);
            if (!prefab) { Debug.LogError("[PulseFactor] Peca POLYGON nao encontrada: " + name); return null; }
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = Vector3.one * scale;
            t.localPosition = Vector3.zero;
            var b = KitStationFactory.BoundsOf(t);
            float y = sit == Sit.Bottom ? b.min.y : sit == Sit.Top ? b.max.y : b.center.y;
            t.position += parent.TransformPoint(pos) - new Vector3(b.center.x, y, b.center.z);
            return t;
        }

        // Predio de paredes de 10 m (pecas de 5 m em escala 2): nx x nz modulos, andares, telhado e colunas nos cantos.
        // A face de fora das paredes e +Z da peca.
        internal static void Block(Transform parent, int nx, int nz, int floors)
        {
            string[] walls = { "SM_Bld_Wall_Exterior_03", "SM_Bld_Wall_Exterior_01", "SM_Bld_Wall_Exterior_02", "SM_Bld_Wall_Exterior_01" };
            float hx = nx * 5f, hz = nz * 5f;
            int w = 0;
            for (int f = 0; f < floors; f++)
            {
                float y = f * 10f;
                for (int i = 0; i < nx; i++)
                {
                    float x = -hx + 5f + i * 10f;
                    Put(parent, walls[w++ % walls.Length], new Vector3(x, y, hz), 0f, 2f);
                    Put(parent, walls[w++ % walls.Length], new Vector3(x, y, -hz), 180f, 2f);
                }
                for (int i = 0; i < nz; i++)
                {
                    float z = -hz + 5f + i * 10f;
                    Put(parent, walls[w++ % walls.Length], new Vector3(hx, y, z), 90f, 2f);
                    Put(parent, walls[w++ % walls.Length], new Vector3(-hx, y, z), 270f, 2f);
                }
            }
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                Put(parent, "SM_Bld_Roof_Exterior_01", new Vector3(-hx + 5f + i * 10f, floors * 10f, -hz + 5f + j * 10f), 0f, 2f);
            foreach (var c in new[] { new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz), new Vector3(-hx, 0f, hz), new Vector3(hx, 0f, hz) })
                Put(parent, "SM_Bld_Wall_Exterior_Pillar_01", c, 0f, 2.1f * floors);
        }

        static readonly Color PadAmber = new(1f, 0.72f, 0.35f), FloodWhite = new(0.95f, 0.97f, 1f), BeaconRed = new(1f, 0.12f, 0.08f);

        static Light Lamp(Transform at, LightType type, Color color, float range, float intensity, float spotAngle = 0f)
        {
            var l = new GameObject(type == LightType.Spot ? "FloodLight" : "PadLight").AddComponent<Light>();
            l.transform.SetParent(at, false);
            l.type = type;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            if (type == LightType.Spot) l.spotAngle = spotAngle;
            return l;
        }

        // Luzes da marcacao amarela do pouso (pedido do autor, 2026-11-26): fita de luz em cada canto e no meio de
        // cada lado do anel, com uma luz ambar curta que acende o piso em volta.
        internal static void PadLights(Transform root, Vector3 center, float size)
        {
            float r = size * 0.33f; // logo fora do anel amarelo
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                bool corner = i % 2 == 1;
                float d = corner ? r * 1.414f * 0.86f : r;  // os cantos do anel sao arredondados
                var pos = center + new Vector3(Mathf.Sin(a) * d, 0.1f, Mathf.Cos(a) * d);
                var strip = Put(root, "SM_Prop_Light_Small_06", pos, i * 45f + 90f, size / 16f);
                if (!strip) continue;
                var lamp = new GameObject("PadLamp").transform;
                lamp.SetParent(root, false);
                lamp.localPosition = pos + Vector3.up * 1.5f;
                Lamp(lamp, LightType.Point, PadAmber, size * 0.45f, 45f);
            }
        }

        // Refletor: painel de luz num poste, virado para um ponto do piso, com luz de holofote.
        internal static void Flood(Transform root, Vector3 foot, Vector3 aimAt, float height)
        {
            Put(root, "SM_Prop_Antenna_01", foot, 0f, height / 4.69f); // poste
            var head = new GameObject("Flood").transform;
            head.SetParent(root, false);
            head.localPosition = foot + Vector3.up * height;
            head.localRotation = Quaternion.LookRotation(aimAt - head.localPosition);
            var panel = Put(head, "SM_Prop_Light_Panel_02", Vector3.zero, 0f, 4f, Sit.Center);
            if (panel) panel.localRotation = Quaternion.Euler(-90f, 0f, 0f); // a face de luz para a frente
            Lamp(head, LightType.Spot, FloodWhite, 160f, 3500f, 75f);
        }

        // Giroflex vermelho (lampada do pacote) com luz.
        internal static void Beacon(Transform root, Vector3 pos, float scale)
        {
            Put(root, "SM_Prop_Light_Small_08", pos, 0f, scale);
            var t = new GameObject("BeaconLight").transform;
            t.SetParent(root, false);
            t.localPosition = pos + Vector3.up * scale * 0.3f;
            Lamp(t, LightType.Point, BeaconRed, 25f, 60f);
        }

    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static PulseFactor.EditorTools.KitStationFactory;

namespace PulseFactor.EditorTools
{
    // Estacoes e postos avancados por corporacao (mockup aprovado em 2026-11-25), com pecas do kit:
    // - Magna (industria e carga): laranja queimado e amarelo sujo, conteineres, guindastes, luzes amarelas,
    //   giroflex vermelhos, naves pousadas e asteroides por perto.
    // - Nova (ciencia): branco frio e ciano, cupulas, radares, antenas, aneis de luz.
    // - Atlas (mineracao): ferrugem, preso a um asteroide, perfuratrizes, holofotes brancos.
    // - Federacao (militar): azul-marinho e aco, hangares com naves, torretas, luzes de navegacao.
    // Cada prefab sai pintado, com a casca de colisao (so por fora) e as malhas juntadas por material
    // (poucas malhas por estacao). As malhas juntadas sao do kit (fora do Git, como o kit).
    //   -executeMethod PulseFactor.EditorTools.CorpStationFactory.GenerateAndPreview
    public static class CorpStationFactory
    {
        public const string OutFolder = "Assets/_Project/Prefabs/Stations/Corp";
        const string MeshFolder = OutFolder + "/Meshes";
        const string PaintFolder = "Assets/_Project/Materials/CorpPaint";

        public static string PrefabPath(string id) => $"{OutFolder}/Station_{id}.prefab";

        // ---------- Temas ----------

        public class Theme
        {
            public string id;
            public Color main, accent, light;
            public float smoothness;
            public Color beacon;
            public bool beaconBlink;
        }

        static readonly Theme Magna = new() { id = "magna", main = new Color(0.78f, 0.43f, 0.17f), accent = new Color(0.8f, 0.6f, 0.18f), light = new Color(1f, 0.78f, 0.3f), smoothness = 0.12f, beacon = new Color(1f, 0.15f, 0.08f) };
        static readonly Theme Nova = new() { id = "nova", main = new Color(0.94f, 0.97f, 1f), accent = new Color(0.55f, 0.85f, 0.92f), light = new Color(0.45f, 0.9f, 1f), smoothness = 0.55f, beacon = new Color(0.3f, 0.9f, 1f), beaconBlink = true };
        static readonly Theme Atlas = new() { id = "atlas", main = new Color(0.6f, 0.43f, 0.31f), accent = new Color(0.52f, 0.48f, 0.43f), light = new Color(1f, 0.96f, 0.88f), smoothness = 0.15f, beacon = new Color(1f, 0.55f, 0.1f) };
        static readonly Theme Federation = new() { id = "federation", main = new Color(0.38f, 0.46f, 0.64f), accent = new Color(0.72f, 0.76f, 0.84f), light = new Color(0.9f, 0.94f, 1f), smoothness = 0.35f, beacon = new Color(1f, 0.12f, 0.1f), beaconBlink = true };

        // Os quatro temas de corporacao.
        internal static readonly Theme[] Themes = { Magna, Nova, Atlas, Federation };

        // ---------- Geracao ----------

        [MenuItem("PulseFactor/Generate Corp Stations")]
        public static void Generate()
        {
            if (!KitInstalled) { Debug.LogWarning("[PulseFactor] Kit nao instalado: estacoes por corporacao nao geradas."); return; }
            Directory.CreateDirectory(OutFolder);
            Directory.CreateDirectory(MeshFolder);
            Directory.CreateDirectory(PaintFolder);
            AssetDatabase.Refresh();
            // Grandes
            Save("magna", MagnaStation(), Magna);
            Save("gollner", NovaStation(), Nova);
            Save("cinturao_central", AtlasStation(), Atlas);
            Save("centaurus_ii_yard", FederationStation(), Federation);
            Save("federal_aster", FederalAster(), Federation, paint: false);
            Save(KitStationFactory.RingId, Dress(KitStationFactory.PrefabPath(KitStationFactory.RingId), Federation, 106, 4, 120f), Federation, paint: false);
            Save(KitStationFactory.DepotId, Dress(KitStationFactory.PrefabPath(KitStationFactory.DepotId), Atlas, 107, 2, 60f), Atlas, paint: false);
            Save(KitStationFactory.InstituteId, Dress(KitStationFactory.PrefabPath(KitStationFactory.InstituteId), Nova, 108, 2, 60f), Nova, paint: false);
            // Postos avancados
            Save("halden_foundry", Outpost(Magna, "P_Base_Big_A", 1.1f, 11), Magna);
            Save("ignis_refinery", Outpost(Magna, "P_Base_Biobase_A", 1.6f, 12), Magna);
            Save("apollo", Outpost(Nova, "P_Base_Biobase_A", 1.6f, 21), Nova);
            Save("orion_institute", Outpost(Nova, "P_Base_RadarStation_A", 1.6f, 22), Nova);
            Save("kepler_lab", Outpost(Nova, "P_Base_ComStation_A", 1.5f, 23), Nova);
            Save("atlas7_scrapyard", Outpost(Atlas, "P_Base_Big_A", 1.1f, 31), Atlas);
            Save("vega_observatory", Outpost(Atlas, "P_Base_RadarStation_A", 1.6f, 32), Atlas);
            Save("sentinela_base", Outpost(Federation, "P_Base_RadarStation_A", 1.6f, 41), Federation);
            Save("bastiao_post", Outpost(Federation, "P_Base_ComStation_A", 1.5f, 42), Federation);
            AssetDatabase.SaveAssets();
            Debug.Log("[PulseFactor] Estacoes por corporacao geradas em " + OutFolder);
        }

        public static void GenerateAndPreview()
        {
            Generate();
            Preview(new[] { "magna", "gollner", "cinturao_central", "centaurus_ii_yard", "federal_aster", KitStationFactory.RingId, KitStationFactory.DepotId, KitStationFactory.InstituteId }, "corp_stations.png");
            Preview(new[] { "halden_foundry", "ignis_refinery", "apollo", "orion_institute", "kepler_lab", "atlas7_scrapyard", "vega_observatory", "sentinela_base", "bastiao_post" }, "corp_outposts.png");
        }

        static void Save(string id, GameObject root, Theme theme, bool paint = true) => SaveTo(root, id, theme, paint, PrefabPath(id));

        // Pinta, tira as luzes do kit, faz a casca de colisao, junta as malhas e grava.
        internal static void SaveTo(GameObject root, string id, Theme theme, bool paint, string path)
        {
            Directory.CreateDirectory(MeshFolder);
            root.name = "Station_" + id;
            if (paint && theme != null) Paint(root.transform, theme);
            // As pecas do kit trazem centenas de luzes; ficam so os holofotes e giroflex (desempenho).
            foreach (var l in root.GetComponentsInChildren<Light>(true))
                if (!l.GetComponentInParent<BeaconSpin>() && l.name != "FloodLight") Object.DestroyImmediate(l);
            CollisionShell.Build(root, 6f, 60, immediate: true, clear: PrefabStationBuilder.PadColumns(root));
            Combine(root, id);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ---------- Pintura ----------

        static readonly Dictionary<(Material, string, bool), Material> painted = new();

        // Multiplica a cor das pecas pela do tema (accent = cor secundaria: conteineres, guindastes).
        public static void Paint(Transform t, Theme theme, bool accent = false)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponentInParent<BeaconSpin>()) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Tinted(mats[i], theme, accent);
                r.sharedMaterials = mats;
            }
        }

        static Material Tinted(Material m, Theme theme, bool accent)
        {
            if (!m || IsSpecial(m) || m.name.StartsWith("CP_")) return m;
            if (painted.TryGetValue((m, theme.id, accent), out var done) && done) return done;
            string folder = $"{PaintFolder}/{theme.id}";
            Directory.CreateDirectory(folder);
            string path = $"{folder}/CP_{Safe(m.name)}{(accent ? "_b" : "")}.mat";
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!copy)
            {
                copy = new Material(m) { name = "CP_" + m.name };
                AssetDatabase.CreateAsset(copy, path);
            }
            copy.CopyPropertiesFromMaterial(m);
            var tint = accent ? theme.accent : theme.main;
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", m.GetColor("_Color") * tint);
            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", Mathf.Min(copy.GetFloat("_Smoothness"), theme.smoothness));
            EditorUtility.SetDirty(copy);
            painted[(m, theme.id, accent)] = copy;
            return copy;
        }

        // Vidro, telas, luzes e sprites mantem a cor original.
        static bool IsSpecial(Material m)
        {
            string n = m.name.ToLowerInvariant();
            return n.Contains("glass") || n.Contains("light") || n.Contains("screen") || n.Contains("glow") || n.Contains("emiss")
                   || n.Contains("holo") || n.Contains("sprite") || n.Contains("particle") || m.renderQueue >= 3000;
        }

        static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());

        static Material Emissive(string name, Color c, float intensity)
        {
            string path = $"{PaintFolder}/FX_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- Cenario ----------

        // Giroflex: lampada + farol que gira (ou pisca, nas luzes de navegacao).
        internal static void Beacon(Transform parent, Vector3 pos, Theme theme, float size = 3f, bool? blink = null)
        {
            var root = new GameObject("Beacon").transform;
            root.SetParent(parent, false);
            root.localPosition = pos;
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name = "Bulb";
            bulb.transform.SetParent(root, false);
            bulb.transform.localScale = Vector3.one * size;
            bulb.GetComponent<Renderer>().sharedMaterial = Emissive("Beacon_" + theme.id, theme.beacon, 6f);
            var lightGo = new GameObject("Lamp");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            var light = lightGo.AddComponent<Light>();
            bool isBlink = blink ?? theme.beaconBlink;
            light.type = isBlink ? LightType.Point : LightType.Spot;
            light.color = theme.beacon;
            light.range = size * 30f;
            light.spotAngle = 40f;
            light.intensity = isBlink ? 3f : 8f;
            light.shadows = LightShadows.None;
            var spin = root.gameObject.AddComponent<BeaconSpin>();
            spin.Blink = isBlink;
        }

        // Holofote no chao do conves (poste do kit + luz pontual na cor do tema).
        internal static void Flood(Transform parent, Vector3 pos, Theme theme, float scale = 2.5f, bool withLight = true)
        {
            var post = Add(parent, "P_Light_Exterior_02", pos, default, scale);
            if (!post || !withLight) return;
            var go = new GameObject("FloodLight");
            go.transform.SetParent(post, false);
            go.transform.localPosition = new Vector3(0f, 6f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = theme.light;
            l.range = 70f;
            l.intensity = 3.5f;
            l.shadows = LightShadows.None;
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            lamp.transform.SetParent(post, false);
            lamp.transform.localPosition = new Vector3(0f, 6.1f, 0f);
            lamp.transform.localScale = Vector3.one * 0.9f;
            lamp.GetComponent<Renderer>().sharedMaterial = Emissive("Flood_" + theme.id, theme.light, 5f);
        }

        static readonly string[] Ships = { "P_Spaceship_Akorn_Mark_1", "P_Spaceship_Akorn_Mark_2", "P_Spaceship_Akorn_Mark_3", "P_Spaceship_Akorn_Mark_4", "P_Spaceship_Akorn_Mark_5" };

        // Conves de cenario (nao e plataforma de pouso) com uma nave pousada e carga em volta.
        internal static void ParkingDeck(Transform parent, Vector3 center, float yaw, Theme theme, System.Random rng, bool dropShip = false)
        {
            var deck = Deck(parent, "Scenery_Deck", center, 4, 2f, yaw);
            var ship = Add(deck, dropShip ? "P_Drop_Ship_Mark_01" : Ships[rng.Next(Ships.Length)], new Vector3(0f, 2.5f, 0f), new Vector3(0f, rng.Next(4) * 90f + 15f, 0f), dropShip ? 1f : 1.3f);
            if (ship) Paint(ship, theme, true);
            Cargo(deck, new Vector3(-17f, 0f, -17f), theme, rng, 2);
            Flood(deck, new Vector3(20f, 0f, 20f), theme, 2.2f);
            Flood(deck, new Vector3(-20f, 0f, 20f), theme, 2.2f, withLight: false);
        }

        static readonly string[] Boxes = { "P_Container_02", "P_Container_03", "P_Container_04" };

        // Pilha de conteineres (n de largura) com caixas e barris.
        internal static void Cargo(Transform parent, Vector3 at, Theme theme, System.Random rng, int width, float scale = 1.6f)
        {
            var pile = new GameObject("Cargo").transform;
            pile.SetParent(parent, false);
            pile.localPosition = at;
            for (int x = 0; x < width; x++)
            {
                int height = 1 + rng.Next(3);
                for (int y = 0; y < height; y++)
                {
                    var c = Add(pile, Boxes[rng.Next(Boxes.Length)], new Vector3(x * 4.2f * scale, y * 3.5f * scale, 0f), new Vector3(0f, rng.Next(2) * 180f, 0f), scale);
                    if (c && rng.Next(2) == 0) Paint(c, theme, true);
                }
            }
            for (int i = 0; i < 4; i++)
                Add(pile, rng.Next(2) == 0 ? "P_Barrel_01" : "P_Crate_Simple_01", new Vector3(-4f - rng.Next(4) * 1.6f, 0f, 6f + rng.Next(3) * 1.6f), new Vector3(0f, rng.Next(360), 0f), 1.6f);
        }

        // Guindaste: torre do kit com um braco e um conteiner pendurado.
        internal static void Crane(Transform parent, Vector3 at, float yaw, Theme theme)
        {
            var crane = new GameObject("Crane").transform;
            crane.SetParent(parent, false);
            crane.localPosition = at;
            crane.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Add(crane, "P_Electric_Tower_01", Vector3.zero, default, 0.9f);
            Truss(crane, new Vector3(0f, 48f, 0f), new Vector3(0f, 48f, 46f), 1.4f);
            var box = Add(crane, "P_Container_03", new Vector3(0f, 30f, 42f), default, 1.6f);
            Paint(crane, theme, true);
            if (box) Paint(box, theme, false);
        }

        static void Rocks(Transform parent, System.Random rng, int count, float minR, float maxR, float minScale, float maxScale)
        {
            var field = new GameObject("Asteroids").transform;
            field.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rng.NextDouble() * 360f;
                float r = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
                var pos = Polar(r, a, Mathf.Lerp(-120f, 120f, (float)rng.NextDouble()));
                Add(field, rng.Next(2) == 0 ? "P_Rock_01" : "P_Rock_02", pos, new Vector3(rng.Next(360), rng.Next(360), rng.Next(360)),
                    Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble()));
            }
        }

        // Plataformas de pouso nos bracos: P a leste/oeste (2 de cada lado) e M/G ao norte/sul.
        static void LandingArms(Transform root, float coreHalf, float reachP, float reachMG, Theme theme, float y = 0f)
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                Truss(root, new Vector3(sx * coreHalf, y - 5f, 0f), new Vector3(sx * (reachP - 20f), y - 5f, 0f), 3f);
                foreach (float sz in new[] { -1f, 1f })
                {
                    var c = new Vector3(sx * reachP, y, sz * 30f);
                    PadP(root, c);
                    Beacon(root, c + new Vector3(sx * 28f, 6f, sz * 28f), theme, 2.5f);
                }
            }
            foreach (float sz in new[] { -1f, 1f })
            {
                Truss(root, new Vector3(0f, y - 5f, sz * coreHalf), new Vector3(0f, y - 5f, sz * (reachMG - 40f)), 3f);
                var c = new Vector3(0f, y, sz * reachMG);
                PadMG(root, c);
                Beacon(root, c + new Vector3(46f, 6f, sz * 46f), theme, 3f);
                Beacon(root, c + new Vector3(-46f, 6f, sz * 46f), theme, 3f);
            }
        }

        // Base militar do kit centrada (o pivo fica num canto).
        static Transform MilitaryBase(Transform root, float scale) => Add(root, "P_Big_Base_Military_01", new Vector3(40f * scale, 0.3f * scale, 40f * scale), default, scale);

        // ---------- Grandes ----------

        // Magna: base industrial larga e baixa, torre de energia e chamines no alto, bracos com plataformas,
        // patio de conteineres com guindastes, conveses com naves pousadas e asteroides em volta.
        static GameObject MagnaStation()
        {
            var rng = new System.Random(101);
            var root = new GameObject("Magna").transform;
            Deck(root, "Platform", Vector3.zero, 7, 4f);              // 168 m
            Keel(root, new Vector3(0f, -1.9f, 0f), 92f);
            MilitaryBase(root, 1.2f);
            Add(root, "P_Electric_Tower_01", new Vector3(0f, 44f, 0f), default, 2.6f);   // ~150 m de altura
            Beacon(root, new Vector3(0f, 44f + 56.5f * 2.6f + 4f, 0f), Magna, 4f);
            foreach (var p in new[] { new Vector3(-30f, 44f, -30f), new Vector3(-18f, 44f, -36f), new Vector3(-36f, 44f, -16f) })
                Add(root, "P_Citern_02", p, default, 3f);
            Add(root, "P_Pipe_Line_01", new Vector3(30f, 44f, -30f), default, 3f);
            Add(root, "P_Pipe_Line_01", new Vector3(36f, 44f, -24f), default, 2.5f);
            // Torre de baixo (vertical: a estacao cresce para os dois lados).
            Add(root, "P_Electric_Tower_01", new Vector3(0f, -90f, 0f), new Vector3(180f, 0f, 0f), 1.4f);
            // Patio de conteineres e guindastes nos cantos da plataforma.
            foreach (var (c, yaw) in new[] { (new Vector3(60f, 0f, 60f), 225f), (new Vector3(-60f, 0f, 60f), 135f), (new Vector3(60f, 0f, -60f), 315f) })
            {
                Cargo(root, c + new Vector3(-8f, 0f, -8f), Magna, rng, 3);
                Crane(root, c, yaw, Magna);
                Flood(root, c + new Vector3(10f, 0f, -14f), Magna);
            }
            LandingArms(root, 84f, 210f, 220f, Magna);
            // Conveses externos com naves pousadas nas diagonais.
            for (int k = 0; k < 4; k++)
            {
                float angle = 45f + 90f * k;
                var dir = Polar(1f, angle);
                var deck = dir * 205f + Vector3.up * 10f;
                Truss(root, dir * 110f, deck - dir * 26f - Vector3.up * 5f, 2f);
                ParkingDeck(root, deck, -angle, Magna, rng, dropShip: k % 2 == 0);
            }
            Rocks(root, rng, 9, 420f, 820f, 1.2f, 3.5f);
            return root.gameObject;
        }

        // Gollner (Nova, casa do jogador): disco branco com uma torre de comunicacao, biodomo, anel de luz ciano,
        // radares e antenas; uma antena prato pendurada embaixo; conveses com naves de pesquisa.
        static GameObject NovaStation()
        {
            var rng = new System.Random(102);
            var root = new GameObject("Gollner").transform;
            var dome = Add(root, "P_Circular_Dome_01", new Vector3(0f, -10f, 0f), default, 42f);    // casco de ~170 m
            var db = dome ? BoundsOf(dome) : new Bounds(Vector3.zero, Vector3.one * 160f);
            float top = db.max.y;
            Keel(root, new Vector3(0f, db.min.y + 4f, 0f), 70f);
            Deck(root, "Roof", new Vector3(0f, top, 0f), 6, 4f);                           // tampa de 144 m (a cupula e aberta)
            Add(root, "P_Base_ComStation_A", new Vector3(-9.8f * 2.6f, top, -12f * 2.6f), default, 2.6f); // torre de ~100 m
            Add(root, "P_Biodome_01", new Vector3(40f, top, 30f), default, 2.2f);
            Add(root, "P_Biodome_02", new Vector3(-45f, top, 35f), default, 1.6f);
            Add(root, "P_Light_Ring_01", new Vector3(0f, top + 6f, 0f), default, 26f);
            Add(root, "P_Big_Radar_01", new Vector3(45f, top, -45f), default, 1f);
            Add(root, "P_Radar_Pylon_01", new Vector3(-55f, top, -40f), default, 1.4f);
            foreach (var p in new[] { new Vector3(10f, top, 60f), new Vector3(-12f, top, -62f), new Vector3(62f, top, 4f) })
                Add(root, "P_Antena_03", p, default, 1.8f);
            Add(root, "P_God_Finger_Satelite", new Vector3(0f, db.min.y - 60f, 0f), new Vector3(0f, 0f, 90f), 3f);
            Beacon(root, new Vector3(0f, top + 104f, 0f), Nova, 3f);
            Flood(root, new Vector3(60f, top, 60f), Nova);
            Flood(root, new Vector3(-60f, top, -60f), Nova);
            LandingArms(root, 84f, 200f, 210f, Nova, y: 0f);
            for (int k = 0; k < 4; k++)
            {
                float angle = 45f + 90f * k;
                var dir = Polar(1f, angle);
                var deck = dir * 190f + Vector3.up * 8f;
                Truss(root, dir * 86f, deck - dir * 26f - Vector3.up * 5f, 2f);
                ParkingDeck(root, deck, -angle, Nova, rng);
            }
            return root.gameObject;
        }

        // Central do Cinturao (Atlas): estacao presa a um asteroide grande, perfuratrizes na rocha, esteiras de
        // trelica ate a estacao, holofotes brancos, conteineres de minerio; outras rochas em volta.
        static GameObject AtlasStation()
        {
            var rng = new System.Random(103);
            var root = new GameObject("CinturaoCentral").transform;
            var rock = Add(root, "P_Rock_01", new Vector3(0f, -175f, 0f), new Vector3(0f, 30f, 0f), 5.5f);
            Add(root, "P_Space_Base_01", new Vector3(0f, 95f, 0f), new Vector3(0f, 45f, 0f), 1f);
            Deck(root, "Platform", Vector3.zero, 6, 4f);
            MilitaryBase(root, 0.9f);
            foreach (var (p, s) in new[] { (new Vector3(130f, -40f, 40f), 2.2f), (new Vector3(-120f, -50f, -60f), 2f), (new Vector3(20f, -60f, -140f), 1.8f) })
            {
                Add(root, "P_Drilling_Machine_02", p, default, s);
                Truss(root, p + Vector3.up * 40f * s, new Vector3(p.x * 0.4f, -6f, p.z * 0.4f), 2.4f);
                Flood(root, p + new Vector3(14f, 0f, 14f), Atlas, 3f);
            }
            for (int i = 0; i < 3; i++) Cargo(root, new Vector3(-60f + i * 30f, 0f, 58f), Atlas, rng, 2);
            Flood(root, new Vector3(60f, 0f, -60f), Atlas, 3f);
            Flood(root, new Vector3(-60f, 0f, -60f), Atlas, 3f);
            LandingArms(root, 72f, 190f, 200f, Atlas);
            for (int k = 0; k < 2; k++)
            {
                float angle = 45f + 180f * k;
                var dir = Polar(1f, angle);
                var deck = dir * 180f + Vector3.up * 8f;
                Truss(root, dir * 90f, deck - dir * 26f - Vector3.up * 5f, 2f);
                ParkingDeck(root, deck, -angle, Atlas, rng);
            }
            Beacon(root, new Vector3(0f, 190f, 0f), Atlas, 3.5f);
            Rocks(root, rng, 8, 380f, 700f, 1f, 3f);
            if (rock) Paint(rock, Atlas, true);
            return root.gameObject;
        }

        // Doca Folo (Federacao): base militar com espinha vertical simetrica (torres em cima e embaixo), canhoes
        // nos cantos, hangares com naves de desembarque enfileiradas, radares e luzes de navegacao.
        static GameObject FederationStation()
        {
            var rng = new System.Random(104);
            var root = new GameObject("DocaFolo").transform;
            Deck(root, "Platform", Vector3.zero, 7, 4f);
            Keel(root, new Vector3(0f, -1.9f, 0f), 92f);
            MilitaryBase(root, 1.3f);
            Add(root, "P_Base_ComStation_A", new Vector3(-9.8f * 2.4f, 48f, -12f * 2.4f), default, 2.4f);
            Add(root, "P_Base_ComStation_A", new Vector3(9.8f * 2.4f, -60f, -12f * 2.4f), new Vector3(180f, 0f, 0f), 2.4f);
            foreach (var (p, yaw) in new[] { (new Vector3(72f, 0f, 72f), 45f), (new Vector3(-72f, 0f, 72f), 135f), (new Vector3(-72f, 0f, -72f), 225f), (new Vector3(72f, 0f, -72f), 315f) })
                Add(root, "P_Big_Canon_01", p, new Vector3(0f, -yaw, 0f), 0.9f);
            Add(root, "P_Radar_Pylon_01", new Vector3(30f, 48f, 30f), default, 1.4f);
            Beacon(root, new Vector3(0f, 150f, 0f), Federation, 3.5f, blink: true);
            Beacon(root, new Vector3(-84f, 6f, 0f), Federation, 2.5f, blink: false);
            LandingArms(root, 84f, 215f, 225f, Federation);
            // Hangares: dois conveses largos com tres naves de desembarque cada.
            foreach (float sz in new[] { -1f, 1f })
            {
                var hangar = Deck(root, "Scenery_Hangar", new Vector3(-150f, 12f, sz * 130f), 5, 3f);
                for (int i = 0; i < 3; i++)
                {
                    var s = Add(hangar, "P_Drop_Ship_Mark_01", new Vector3(-20f + i * 26f, 4f, 0f), new Vector3(0f, 90f, 0f), 0.9f);
                    if (s) Paint(s, Federation, true);
                }
                Flood(hangar, new Vector3(30f, 0f, 30f), Federation, 2.5f);
                Flood(hangar, new Vector3(-30f, 0f, 30f), Federation, 2.5f, withLight: false);
                Truss(root, new Vector3(-80f, 7f, sz * 70f), new Vector3(-130f, 7f, sz * 110f), 2f);
            }
            ParkingDeck(root, new Vector3(170f, 10f, 160f), -45f, Federation, rng);
            Truss(root, new Vector3(80f, 5f, 80f), new Vector3(150f, 5f, 140f), 2f);
            return root.gameObject;
        }

        // Estacao Federal de Aster: o prefab feito a mao, mais o entorno (naves pousadas, carga, luzes, giroflex).
        static GameObject FederalAster() => Dress("Assets/_Project/Prefabs/Stations/Large_Station_Federation.prefab", Federation, 105, 3, 90f);

        // Estacao de kit que ja existia, mais viva: pintura da corporacao, conveses com naves pousadas em volta,
        // holofotes e giroflex no alto.
        static GameObject Dress(string prefabPath, Theme theme, int seed, int decks, float inset)
        {
            var rng = new System.Random(seed);
            var root = new GameObject("Dressed").transform;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!source) { Debug.LogWarning("[PulseFactor] Prefab nao encontrado: " + prefabPath); return root.gameObject; }
            var inner = (GameObject)PrefabUtility.InstantiatePrefab(source, root);
            PrefabUtility.UnpackPrefabInstance(inner, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Paint(inner.transform, theme);
            var b = BoundsOf(root);
            float r = Mathf.Max(b.extents.x, b.extents.z) + 70f;
            for (int k = 0; k < decks; k++)
            {
                float angle = 30f + 360f / decks * k;
                var dir = Polar(1f, angle);
                var deck = b.center + dir * r;
                Truss(root, b.center + dir * (r - inset), deck - dir * 26f, 2f);
                ParkingDeck(root, deck, -angle, theme, rng, dropShip: theme == Federation && k == 0);
            }
            Beacon(root, new Vector3(b.center.x, b.max.y + 6f, b.center.z), theme, 3.5f, blink: true);
            foreach (var s in new[] { -1f, 1f })
                Beacon(root, new Vector3(b.center.x + s * b.extents.x * 0.8f, b.center.y + 10f, b.center.z), theme, 3f);
            return root.gameObject;
        }

        // ---------- Postos avancados ----------

        // Conves com o modulo da corporacao no meio, duas plataformas P e duas M/G, uma nave pousada, carga,
        // holofotes e giroflex; Magna e Atlas ganham rochas por perto, Atlas uma perfuratriz, Federacao torretas.
        static GameObject Outpost(Theme theme, string core, float coreScale, int seed)
        {
            var rng = new System.Random(seed);
            var root = new GameObject("Outpost").transform;
            Deck(root, "Platform", Vector3.zero, 4, 4f);                   // 96 m
            Keel(root, new Vector3(0f, -1.9f, 0f), 52f);
            var bounds = new Bounds();
            var module = Add(root, core, Vector3.zero, new Vector3(0f, rng.Next(4) * 90f, 0f), coreScale);
            if (module)
            {
                bounds = BoundsOf(module);
                module.localPosition -= new Vector3(bounds.center.x, 0f, bounds.center.z);
            }
            foreach (float sx in new[] { -1f, 1f })
            {
                Truss(root, new Vector3(sx * 48f, -5f, 0f), new Vector3(sx * 62f, -5f, 0f), 2f);
                PadP(root, new Vector3(sx * 88f, 0f, sx * 28f));
            }
            foreach (float sz in new[] { -1f, 1f })
            {
                Truss(root, new Vector3(0f, -5f, sz * 48f), new Vector3(0f, -5f, sz * 56f), 2f);
                PadMG(root, new Vector3(0f, 0f, sz * 100f));
            }
            Beacon(root, new Vector3(44f, 6f, 44f), theme, 2.5f);
            Beacon(root, new Vector3(-44f, 6f, -44f), theme, 2.5f);
            Flood(root, new Vector3(40f, 0f, -40f), theme, 2.2f);
            Cargo(root, new Vector3(-40f, 0f, 30f), theme, rng, theme == Nova ? 1 : 2, 1.4f);
            ParkingDeck(root, new Vector3(110f, 8f, -110f), 45f, theme, rng, dropShip: theme == Federation);
            Truss(root, new Vector3(46f, 3f, -46f), new Vector3(90f, 3f, -90f), 1.6f);
            if (theme == Magna || theme == Atlas) Rocks(root, rng, 4, 220f, 420f, 0.8f, 2f);
            if (theme == Atlas) Add(root, "P_Drilling_Machine_01", new Vector3(36f, 0f, 36f), default, 1f);
            if (theme == Magna) Crane(root, new Vector3(36f, 0f, 36f), 225f, theme);
            if (theme == Federation)
                foreach (var p in new[] { new Vector3(40f, 0f, 40f), new Vector3(-40f, 0f, -36f) })
                    Add(root, "P_Turret_Mark_01", p, default, 1.4f);
            if (theme == Nova) Add(root, "P_Big_Radar_01", new Vector3(36f, 0f, 36f), default, 0.6f);
            return root.gameObject;
        }

        // ---------- Malhas juntadas ----------

        // Junta as malhas por material (menos pisos de pouso, giroflex e pecas que giram) em poucas malhas.
        static void Combine(GameObject root, string id)
        {
            // Cada plataforma de pouso vira uma malha so, dentro dela (o jogo mede o piso pelos renderers dela).
            int pads = 0;
            foreach (var pad in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Landing_Area")).ToList())
                CombineInto(pad, pad.GetComponentsInChildren<MeshRenderer>(true).ToList(), $"{id}_pad{pads++}");
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var inv = root.transform.worldToLocalMatrix;
            var drop = new List<MeshRenderer>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (Keep(r.transform, root.transform) || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
                var mesh = f.sharedMesh;
                var mats = r.sharedMaterials;
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!mats[s]) continue;
                    if (!groups.TryGetValue(mats[s], out var list)) groups[mats[s]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = inv * r.transform.localToWorldMatrix });
                }
                drop.Add(r);
            }
            foreach (var r in drop)
            {
                var f = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (f) Object.DestroyImmediate(f);
            }
            int n = 0;
            var holder = new GameObject("Combined").transform;
            holder.SetParent(root.transform, false);
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = $"{id}_{n}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                string path = $"{MeshFolder}/{id}_{n}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                BuildSizeOptimizer.Compress(mesh); // malha combinada comprimida (tamanho da build)
                var go = new GameObject("Mesh_" + n);
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key;
                n++;
            }
            Prune(root.transform);
        }

        static void CombineInto(Transform target, List<MeshRenderer> renderers, string name)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var inv = target.worldToLocalMatrix;
            foreach (var r in renderers)
            {
                if (!r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
                var mats = r.sharedMaterials;
                for (int s = 0; s < f.sharedMesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!mats[s]) continue;
                    if (!groups.TryGetValue(mats[s], out var list)) groups[mats[s]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = inv * r.transform.localToWorldMatrix });
                }
            }
            foreach (var r in renderers)
            {
                var f = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (f) Object.DestroyImmediate(f);
            }
            int n = 0;
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = $"{name}_{n}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                string path = $"{MeshFolder}/{name}_{n}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                BuildSizeOptimizer.Compress(mesh); // malha combinada comprimida (tamanho da build)
                var go = new GameObject("PadMesh_" + n);
                go.transform.SetParent(target, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
                n++;
            }
        }

        static bool Keep(Transform t, Transform root)
        {
            for (var p = t; p && p != root; p = p.parent)
            {
                if (p.name.StartsWith("Landing_Area") || p.name.StartsWith("Landing_Bay") || p.name == "Asteroids" || p.GetComponent<BeaconSpin>()) return true;
                foreach (var mb in p.GetComponents<MonoBehaviour>())
                    if (mb && mb.GetType().Name == "Turn_Move") return true;
            }
            return false;
        }

        // Tira os objetos que ficaram vazios (so Transform e sem filhos).
        static void Prune(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Prune(t.GetChild(i));
            if (t.parent && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !t.name.StartsWith("Landing_"))
                Object.DestroyImmediate(t.gameObject);
        }

        // ---------- Fotos ----------

        public static void Preview(string[] ids, string file)
        {
            var (cam, rt, light) = Studio(960, 640);
            var shots = new List<Texture2D>();
            foreach (var id in ids)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(id));
                if (!prefab) continue;
                var go = Object.Instantiate(prefab);
                var rocks = go.transform.Find("Asteroids");
                if (rocks) rocks.SetParent(null, true);
                var b = BoundsOf(go.transform);
                if (rocks) rocks.SetParent(go.transform, true);
                Debug.Log($"[CorpPreview] {id}: size {b.size.ToString("F0")}, renderers {go.GetComponentsInChildren<MeshRenderer>(true).Length}, " +
                          $"colliders {go.GetComponentsInChildren<Collider>(true).Length}, lights {go.GetComponentsInChildren<Light>(true).Length}, pads {string.Join("", PrefabStationBuilder.PadSizes(go))}");
                shots.Add(Render(cam, rt, b, 30f, 30f, 2.2f));
                Object.DestroyImmediate(go);
            }
            SaveSheet(shots, 3, file);
            CloseStudio(cam, rt, light);
        }
    }
}

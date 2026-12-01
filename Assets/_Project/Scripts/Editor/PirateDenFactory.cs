using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Sit = PulseFactor.EditorTools.PolyStationFactory.Sit;

namespace PulseFactor.EditorTools
{
    // Entorno das estacoes piratas (padrao do autor, 2026-11-28): cerco de asteroides e neblina vermelha em volta.
    // Os covis gerados do pre-alpha sairam em 2026-12-01; fica so o que o StationBuild usa ao salvar com o tema "Piratas".
    public static class PirateDenFactory
    {
        // Padrao de estacao pirata (pedido do autor, 2026-11-28): cerco de asteroides e neblina vermelha em volta,
        // do tamanho da estacao. Entra em toda estacao salva com o tema "Piratas" (StationBuild.Save), por cima do
        // prefab ja salvo: as rochas e a neblina ficam soltas, fora da casca e da malha combinada.
        public static void Surroundings(GameObject station, int seed)
        {
            foreach (var old in station.transform.Cast<Transform>().Where(t => t.name is "AsteroidShell" or "RedFog").ToList())
                Object.DestroyImmediate(old.gameObject);
            // Raio livre: a plataforma mais distante e mais uma folga (o covil voador original: 190 m).
            float reach = station.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Landing_Area"))
                .Select(t => new Vector2(t.localPosition.x, t.localPosition.z).magnitude + 60f).DefaultIfEmpty(100f).Max();
            float inner = Mathf.Max(190f, reach + 70f);
            var rng = new System.Random(seed);
            AsteroidShell(station.transform, rng, inner);
            RedFog(station.transform, rng, inner);
        }

        // Por baixo do deck do covil voador: tanques, canos pendurados e motores velhos (o que o segura no lugar).
        static void Underside(Transform root, System.Random rng)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 6; i++)
            {
                var t = PolyStationFactory.Put(root, "SM_Prop_Tank_01", new Vector3(R(-30, 30), -1.5f, R(-30, 30)), R(0, 360), R(2.2f, 3.2f), Sit.Top);
                if (t) t.localRotation *= Quaternion.Euler(R(80, 100), 0f, 0f);
            }
            for (int i = 0; i < 4; i++)
                PolyStationFactory.Put(root, "SM_Prop_CenterTube_01", new Vector3(R(-34, 34), -2f, R(-34, 34)), R(0, 360), R(2f, 3f), Sit.Top);
            foreach (var (x, z) in new[] { (-26f, -26f), (26f, -26f), (-26f, 26f), (26f, 26f) })
            {
                var e = PolyStationFactory.Put(root, "SM_Veh_Part_Engine_05", new Vector3(x, -8f, z), R(0, 360), 4f, Sit.Top);
                if (e) e.localRotation = Quaternion.Euler(90f + R(-8, 8), R(0, 360), 0f); // bocal para baixo
            }
        }

        // Neblina vermelha em volta do covil voador (playtest ALPHA 2): cartoes grandes e suaves virados para a
        // camera (Billboard), de 120 a 320 m, espalhados entre a estacao e o cerco; mais densa embaixo. Fica em
        // "RedFog" (fora da casca e da malha combinada).
        static void RedFog(Transform root, System.Random rng, float inner = 190f)
        {
            float k = inner / 190f; // estacao maior, neblina mais espalhada
            var fog = new GameObject("RedFog").transform;
            fog.SetParent(root, false);
            // Fumaca volumetrica (2026-11-28: os cartoes viravam planos vermelhos de lado): uma esfera percorrida por
            // raios (FogVolume.shader) do tamanho do cerco, um pouco abaixo do deck, com o miolo mais limpo.
            var shader = Shader.Find("PulseFactor/FogVolume");
            if (shader)
            {
                const string matPath = "Assets/_Project/Materials/Ads/FogVolume_Red.mat";
                var vol = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!vol) { vol = new Material(shader); AssetDatabase.CreateAsset(vol, matPath); }
                vol.shader = shader;
                vol.SetColor("_Color", new Color(0.78f, 0.16f, 0.1f, 1f));
                vol.SetColor("_GlowColor", new Color(1.2f, 0.38f, 0.16f, 1f));
                vol.SetFloat("_Density", 0.008f);
                vol.SetFloat("_NoiseScale", 0.007f);
                vol.SetFloat("_Hole", 0.18f);
                vol.SetFloat("_Drift", 5f);
                EditorUtility.SetDirty(vol);
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(sphere.GetComponent<Collider>());
                sphere.name = "FogVolume";
                sphere.transform.SetParent(fog, false);
                sphere.transform.localPosition = new Vector3(0f, -50f * k, 0f);
                sphere.transform.localScale = Vector3.one * (inner + 320f) * 2f;
                var mr = sphere.GetComponent<MeshRenderer>();
                mr.sharedMaterial = vol;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            // Brilho avermelhado no meio da neblina.
            var glow = new GameObject("FogGlow").AddComponent<Light>();
            glow.transform.SetParent(fog, false);
            glow.transform.localPosition = new Vector3(0f, -60f, 0f);
            glow.name = "PadLight"; // nome que o SaveTo mantem
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.18f, 0.1f);
            glow.range = 520f * k;
            glow.intensity = 40f;
            glow.shadows = LightShadows.None;
        }

        // Textura de nuvem (bolha com ruido) e o material transparente vermelho.
        static Material FogMaterial()
        {
            const string texPath = "Assets/_Project/Visuals/Textures/FogBlob.png";
            const string matPath = "Assets/_Project/Materials/Ads/RedFog.mat";
            if (!File.Exists(texPath))
            {
                const int n = 256;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (n - 1f) * 2f - 1f, v = y / (n - 1f) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float noise = 0f, amp = 0.5f, freq = 3f;
                    for (int o = 0; o < 4; o++) { noise += amp * Mathf.PerlinNoise(x / (float)n * freq + 17f, y / (float)n * freq + 5f); amp *= 0.5f; freq *= 2f; }
                    float a = Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) * Mathf.Lerp(0.35f, 1.3f, noise);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
                tex.SetPixels(px);
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                if (AssetImporter.GetAtPath(texPath) is TextureImporter ti)
                {
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(matPath));
                mat = PadBuilder.Transparent(new Color(0.75f, 0.1f, 0.06f, 0.16f));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetColor("_BaseColor", new Color(0.75f, 0.1f, 0.06f, 0.16f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Rocha com o maior lado do tamanho pedido (as pecas do pacote variam muito: o Asteroid_Field tem ~1 km),
        // girada a esmo e centrada no ponto.
        static Transform Fit(Transform parent, string name, Vector3 pos, float size, System.Random rng)
        {
            var t = PolyStationFactory.Put(parent, name, pos, (float)rng.NextDouble() * 360f, 1f, Sit.Center);
            if (!t) return null;
            t.localRotation *= Quaternion.Euler((float)rng.NextDouble() * 360f, 0f, (float)rng.NextDouble() * 360f);
            var b = KitStationFactory.BoundsOf(t);
            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (longest > 0.01f) t.localScale = Vector3.one * (size / longest);
            b = KitStationFactory.BoundsOf(t);
            t.position += parent.TransformPoint(pos) - b.center;
            return t;
        }

        // Cerco de asteroides: anel de 190 a 420 m em volta, de 170 m abaixo ate 40 m acima do deck, com um corredor
        // de 48 graus na direcao de cada plataforma (entra-se reto, na altura do deck) e o ceu aberto por cima. Mais
        // longe, aglomerados do pacote (Asteroid_Field). Ficam em "AsteroidShell" (fora da casca e da malha combinada).
        static void AsteroidShell(Transform root, System.Random rng, float inner = 190f)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            T Pick<T>(T[] list) => list[rng.Next(list.Length)];
            var pads = root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Landing_Area"))
                .Select(p => Mathf.Atan2(p.localPosition.x, p.localPosition.z) * Mathf.Rad2Deg).ToList();
            bool InCorridor(float a, float half) => pads.Any(p => Mathf.Abs(Mathf.DeltaAngle(a, p)) < half);
            var field = new GameObject("AsteroidShell").transform; // fora da casca: cada rocha com o colisor do pacote
            field.SetParent(root, false);
            // Sem os SM_Env_Asteroid_01..07 (2026-11-28): sao quase esferas com o UV do material de planeta; com a rocha
            // do pacote viravam bolas de cores estranhas.
            var small = new[] { "SM_Env_Asteroid_Holes_01", "SM_Env_Asteroid_Holes_02", "SM_Env_Asteroid_Holes_03", "SM_Env_Asteroid_Holes_04",
                "SM_Env_Asteroid_Holes_05", "SM_Env_Asteroid_Rock_01", "SM_Env_Asteroid_Rock_02", "SM_Env_Asteroid_Rock_03",
                "SM_Env_Asteroid_Rock_04", "SM_Env_Asteroid_Rock_05" };
            var big = new[] { "SM_Env_Asteroid_Large_01", "SM_Env_Asteroid_Large_02", "SM_Env_Asteroid_Large_Holes_01", "SM_Env_Asteroid_Large_Holes_02" };
            int placed = 0;
            int target = Mathf.RoundToInt(240f * inner / 190f); // mesma densidade num anel maior
            for (int i = 0; i < 700 * inner / 190f && placed < target; i++)
            {
                float a = R(0, 360);
                if (InCorridor(a, 24f)) continue;
                bool isBig = rng.NextDouble() < 0.12;
                var pos = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad)) * R(inner, inner + 230f) + Vector3.up * R(-170f, 40f);
                var rock = Fit(field, isBig ? Pick(big) : Pick(small), pos, isBig ? R(50f, 90f) : R(10f, 36f), rng);
                if (rock) placed++;
            }
            for (int i = 0; i < 40 && field.childCount < placed + 8; i++)
            {
                float a = R(0, 360);
                if (InCorridor(a, 20f)) continue;
                var pos = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad)) * R(inner + 290f, inner + 430f) + Vector3.up * R(-200f, 50f);
                Fit(field, Pick(new[] { "SM_Env_Asteroid_Field_01", "SM_Env_Asteroid_Field_02" }), pos, R(140f, 220f), rng);
            }
            // Algumas rochas do pacote usam o material de linhas de planeta (borda rosa): todas com a rocha cinza.
            var probe = PolyStationFactory.Put(field, "SM_Env_Asteroid_Large_01", Vector3.zero);
            var rockMat = probe ? probe.GetComponentInChildren<MeshRenderer>().sharedMaterial : null;
            if (probe) Object.DestroyImmediate(probe.gameObject);
            if (rockMat)
                foreach (var r in field.GetComponentsInChildren<MeshRenderer>(true))
                    r.sharedMaterials = r.sharedMaterials.Select(_ => rockMat).ToArray();
            var all = KitStationFactory.BoundsOf(field);
            Debug.Log($"[PirateDen] cerco: {field.childCount} rochas, caixa {all.size:F0}, corredores {pads.Count}");
        }

        static void Pad(Transform root, Vector3 at, bool large, System.Random rng)
        {
            var pad = PolyStationFactory.Pad(root, large).transform;
            pad.localPosition = at;
            // Metade das luzes da marcacao queimadas.
            foreach (var t in pad.GetComponentsInChildren<Transform>(true).Where(t => t.name == "PadLamp").ToList())
                if (rng.NextDouble() < 0.5) Object.DestroyImmediate(t.gameObject);
            foreach (var t in pad.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("SM_Prop_Light_Small_06")).ToList())
                if (rng.NextDouble() < 0.4) Object.DestroyImmediate(t.gameObject);
        }
    }
}

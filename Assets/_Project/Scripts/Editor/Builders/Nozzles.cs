using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Bocais dos motores lidos da malha (2026-11-27): antes o marcador do propulsor usava a caixa da peca de motor
    // inteira (o brilho saia muito maior que a boca, como na Cargox T2). Agora a boca e a parte do motor que brilha no
    // mapa de emissao do pacote, virada para tras (+Z da nave); cada grupo ligado e uma boca. O tamanho guardado na
    // escala do marcador faz o disco de brilho do EngineTrails (tamanho x 0,36) ter o diametro da boca.
    public static class Nozzles
    {
        const float GlowScale = 0.36f;   // EngineTrails.NozzleScale

        public struct Nozzle { public Vector3 center; public float diameter; }

        public static bool Verbose;
        static Texture2D emissive;
        const string EmissivePath = "Assets/PolygonSciFiSpace/PulseFactor/PolygonSciFiSpace_Emissive_Engine.png";

        // Mapa de brilho dos motores do pacote (lido do arquivo, para poder consultar os pixels).
        static Texture2D Emissive()
        {
            if (emissive) return emissive;
            if (!System.IO.File.Exists(EmissivePath)) return null;
            emissive = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            emissive.LoadImage(System.IO.File.ReadAllBytes(EmissivePath));
            return emissive;
        }

        // Bocais = triangulos que brilham no mapa de emissao do pacote e olham para tras (+Z da nave), agrupados por
        // triangulos que se tocam. Motor sem brilho no mapa (alguns do pacote): a face de tras, e a boca fica com 45%
        // do aro de cada grupo.
        public static List<Nozzle> Of(Transform engine, Transform root, bool rearOnly = false)
        {
            var tex = Emissive();
            var glow = new List<Vector3>();   // 3 pontos por triangulo
            var all = new List<Vector3>();
            float partSize = 0f;
            foreach (var mf in engine.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (!mesh) continue;
                var m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var v = mesh.vertices;
                var uv = mesh.uv;
                var tris = mesh.triangles;
                var pts = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) pts[i] = m.MultiplyPoint3x4(v[i]);
                var pb = new Bounds(pts.Length > 0 ? pts[0] : Vector3.zero, Vector3.zero);
                foreach (var p in pts) pb.Encapsulate(p);
                partSize = Mathf.Max(partSize, Mathf.Max(pb.size.x, pb.size.y));
                for (int t = 0; t < tris.Length; t += 3)
                {
                    int a = tris[t], b2 = tris[t + 1], c = tris[t + 2];
                    var n = Vector3.Cross(pts[b2] - pts[a], pts[c] - pts[a]);
                    if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.z) < 0.3f) continue; // so o que olha para tras/frente
                    if (rearOnly && n.normalized.z < 0.5f) continue; // nave inteira: so o que olha para tras
                    all.Add(pts[a]); all.Add(pts[b2]); all.Add(pts[c]);
                    if (!tex || uv.Length != v.Length) continue;
                    var u = (uv[a] + uv[b2] + uv[c]) / 3f;
                    var px = tex.GetPixelBilinear(u.x - Mathf.Floor(u.x), u.y - Mathf.Floor(u.y));
                    if (Mathf.Max(px.r, Mathf.Max(px.g, px.b)) >= 0.3f) { glow.Add(pts[a]); glow.Add(pts[b2]); glow.Add(pts[c]); }
                }
            }
            if (Verbose) Debug.Log($"[Nozzles] {engine.name}: {glow.Count / 3} triangulos de brilho, peca {partSize:0.00}");
            var result = new List<Nozzle>();
            if (glow.Count > 0)
            {
                foreach (var gb in Groups(glow, partSize))
                {
                    float d = (gb.size.x + gb.size.y) * 0.5f;
                    if (Verbose) Debug.Log($"[Nozzles]   brilho {gb.size:F2} em {gb.center:F2}");
                    if (d < partSize * 0.06f) continue;
                    result.Add(new Nozzle { center = new Vector3(gb.center.x, gb.center.y, gb.max.z), diameter = d });
                }
                if (result.Count > 0) return result;
            }
            if (all.Count == 0) return result;
            if (rearOnly)
            {
                // Nave inteira sem brilho: aros virados para tras no terco de tras da nave, redondos e de 0,4 a 4 m.
                float zTop = all.Max(p => p.z), zLow = all.Min(p => p.z);
                foreach (var gb in Groups(all, partSize))
                {
                    float w = gb.size.x, h = gb.size.y, d = Mathf.Min(w, h);
                    bool round = Mathf.Max(w, h) < d * 1.6f;
                    if (Verbose) Debug.Log($"[Nozzles]   traseira {gb.size:F2} em {gb.center:F2} redonda {round}");
                    // Grupo fundo (mais de 1 m de profundidade) e casco, nao boca.
                    if (!round || d < 0.4f || d > 4f || gb.size.z > 1f || gb.center.z < zTop - (zTop - zLow) * 0.35f) continue;
                    result.Add(new Nozzle { center = new Vector3(gb.center.x, gb.center.y, gb.max.z), diameter = d * 0.6f });
                }
                // Aro de fora e de dentro do mesmo motor: fica um so, com a boca de dentro e na ponta de tras.
                var merged = new List<Nozzle>();
                foreach (var nz in result.OrderBy(x => x.diameter))
                {
                    int k = merged.FindIndex(m => Vector2.Distance(m.center, nz.center) < Mathf.Max(m.diameter, nz.diameter) * 0.8f);
                    if (k < 0) { merged.Add(nz); continue; }
                    var m = merged[k];
                    m.center.z = Mathf.Max(m.center.z, nz.center.z);
                    merged[k] = m;
                }
                return merged;
            }
            // Sem brilho: face de tras (triangulos no fim do motor).
            float zMax = all.Max(p => p.z), zMin = all.Min(p => p.z);
            float slice = Mathf.Max(0.03f, (zMax - zMin) * 0.06f);
            var rear = new List<Vector3>();
            for (int i = 0; i < all.Count; i += 3)
                if (all[i].z > zMax - slice && all[i + 1].z > zMax - slice && all[i + 2].z > zMax - slice) { rear.Add(all[i]); rear.Add(all[i + 1]); rear.Add(all[i + 2]); }
            foreach (var gb in Groups(rear, partSize))
            {
                float d = Mathf.Min(gb.size.x, gb.size.y);
                if (Verbose) Debug.Log($"[Nozzles]   aro {gb.size:F2} em {gb.center:F2}");
                if (d < partSize * 0.15f) continue;
                result.Add(new Nozzle { center = new Vector3(gb.center.x, gb.center.y, zMax), diameter = d * 0.3f }); // 45% ainda ficava maior que a saida (Cargox T2, playtest 2026-11-28)
            }
            return result;
        }

        // Triangulos (3 pontos cada) agrupados pelos que dividem um vertice; devolve a caixa de cada grupo.
        static List<Bounds> Groups(List<Vector3> tris, float partSize)
        {
            int n = tris.Count / 3;
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
            float q = Mathf.Max(0.002f, partSize * 0.004f);
            var owner = new Dictionary<(int, int, int), int>();
            for (int i = 0; i < tris.Count; i++)
            {
                var p = tris[i];
                var k = (Mathf.RoundToInt(p.x / q), Mathf.RoundToInt(p.y / q), Mathf.RoundToInt(p.z / q));
                int t = i / 3;
                if (owner.TryGetValue(k, out var o)) parent[Find(t)] = Find(o);
                else owner[k] = t;
            }
            var boxes = new Dictionary<int, Bounds>();
            for (int i = 0; i < tris.Count; i++)
            {
                int r = Find(i / 3);
                if (boxes.TryGetValue(r, out var bb)) { bb.Encapsulate(tris[i]); boxes[r] = bb; }
                else boxes[r] = new Bounds(tris[i], Vector3.zero);
            }
            return boxes.Values.ToList();
        }

        // Escala do marcador para o disco de brilho ter o diametro da saida.
        public static float MarkerScale(float diameter) => diameter / GlowScale;

        // Refaz os marcadores Thruster* de um prefab de nave pelos bocais dos motores.
        public static int Fix(string prefabPath)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var engines = root.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name.StartsWith("SM_Veh_Part_Engine") && t.GetComponentInChildren<MeshFilter>(true)).ToList();
                // So o de cima de cada motor (as pecas filhas nao contam de novo).
                engines = engines.Where(e => !engines.Any(o => o != e && e.IsChildOf(o))).ToList();
                // Nave inteira do pacote (sem pecas de motor): a malha da nave toda, so o brilho virado para tras.
                bool whole = engines.Count == 0;
                if (whole)
                    engines = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && f.sharedMesh.name.StartsWith("SM_Ship_")).Select(f => f.transform).ToList();
                if (engines.Count == 0) return 0;
                var found = engines.SelectMany(e => Of(e, root.transform, rearOnly: whole)).ToList();
                if (found.Count == 0) { Debug.LogWarning($"[Nozzles] {prefabPath}: nenhuma boca achada; marcadores mantidos."); return 0; }
                foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t && t.name.StartsWith("Thruster")).ToList())
                    if (t) Object.DestroyImmediate(t.gameObject);
                int n = 0;
                foreach (var nz in found)
                    {
                        var m = new GameObject($"Thruster_{++n:00}").transform;
                        m.SetParent(root.transform, false);
                        m.localPosition = nz.center + Vector3.forward * 0.02f;
                        m.localScale = Vector3.one * MarkerScale(nz.diameter);
                    }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[Nozzles] {System.IO.Path.GetFileNameWithoutExtension(prefabPath)}: {n} bocais em {engines.Count} motores");
                return n;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("PulseFactor/Fix Thrusters (POLYGON ships)")]
        public static void FixAll()
        {
            foreach (var p in ThrusterCheck.Ships()) Fix(p);
            AssetDatabase.SaveAssets();
        }
    }
}

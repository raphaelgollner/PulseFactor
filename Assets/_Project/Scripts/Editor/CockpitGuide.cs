using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Guia da cabine (pedido do autor, 2026-11-28): copia so as pecas da cabine de uma nave (POV, moldura, paineis,
    // terminais, olho e luzes) e marca a area EXATA de cada tela, com a mesma conta que o jogo usa para por os
    // nossos paineis (ShipModelSetup.Mount): retangulo magenta semitransparente e contorno verde, virados para o piloto.
    // Serve para ajustar o modelo da cabine sem cortar as telas. A nave original nao muda.
    // Uso: selecione o prefab da nave no Project (sem selecao: Heavy Duty Daddy) > PulseFactor > Cockpit Panel Guide.
    public static class CockpitGuide
    {
        const string DefaultShip = "Assets/_Project/Prefabs/Ships/Built/Magna_Heavy_Duty_Daddy.prefab";
        const string Folder = "Assets/_Project/Prefabs/Cockpit/Guides";
        static readonly string[] Keep = { "SM_Veh_POV", "Painel_", "Terminal_", "EyePoint", "CabinLight", "Cockpit_Tech" };

        [MenuItem("PulseFactor/Cockpit Panel Guide (copia com as areas dos paineis)")]
        public static void Make()
        {
            var src = Selection.activeObject as GameObject;
            if (!src || !PrefabUtility.IsPartOfPrefabAsset(src)) src = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultShip);
            var path = Make(src);
            if (path != null) { Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path); EditorGUIUtility.PingObject(Selection.activeObject); }
        }

        public static string Make(GameObject shipPrefab)
        {
            if (!shipPrefab) { Debug.LogWarning("[CockpitGuide] sem nave"); return null; }
            Directory.CreateDirectory(Folder);
            var ship = Object.Instantiate(shipPrefab);
            var guide = new GameObject("CockpitGuide_" + shipPrefab.name).transform;

            // Pecas da cabine (a mais alta da hierarquia leva os filhos junto), na mesma posicao relativa a nave.
            var picked = ship.GetComponentsInChildren<Transform>(true)
                .Where(t => Keep.Any(k => t.name.StartsWith(k)))
                .Where(t => !t.GetComponentsInParent<Transform>(true).Skip(1).Any(p => Keep.Any(k => p.name.StartsWith(k))))
                .ToList();
            foreach (var t in picked) t.SetParent(guide, true);
            Object.DestroyImmediate(ship);

            var eye = guide.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "EyePoint");
            var area = Mat("CockpitGuide_Area", new Color(1f, 0f, 0.85f, 0.45f), true);
            var line = Mat("CockpitGuide_Edge", new Color(0.2f, 1f, 0.3f, 1f), false);
            int n = 0;
            foreach (var r in guide.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool screen = r.name == "Screen" || (r.name is "Screen_A" or "Screen_B" or "Screen_C" or "Screen_D");
                if (!screen || !r.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh) continue;
                Mark(guide, r, mf.sharedMesh, eye, area, line);
                n++;
            }
            if (eye) // olho do piloto: bolinha amarela
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(s.GetComponent<Collider>());
                s.name = "EYE_MARKER";
                s.transform.SetParent(eye, false);
                s.transform.localScale = Vector3.one * 0.08f;
                s.GetComponent<MeshRenderer>().sharedMaterial = Mat("CockpitGuide_Eye", new Color(1f, 0.85f, 0.1f, 1f), false);
            }
            string path = $"{Folder}/{guide.name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(guide.gameObject, path);
            Object.DestroyImmediate(guide.gameObject);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CockpitGuide] {n} areas de tela marcadas -> {path}");
            return path;
        }

        // Mesma conta do ShipModelSetup.Mount: o lado fino da caixa da malha e a espessura; o maior lado "deitado" e a
        // largura; a normal aponta para longe do piloto.
        static void Mark(Transform guide, MeshRenderer screen, Mesh mesh, Transform eye, Material area, Material line)
        {
            var b = mesh.bounds;
            var s = b.size;
            int thin = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;
            var axisA = thin == 0 ? new Vector3(0, s.y, 0) : new Vector3(s.x, 0, 0);
            var axisB = thin == 2 ? new Vector3(0, s.y, 0) : new Vector3(0, 0, s.z);
            var worldA = screen.transform.TransformVector(axisA);
            var worldB = screen.transform.TransformVector(axisB);
            var right = guide.right;
            bool aIsWidth = Mathf.Abs(Vector3.Dot(worldA.normalized, right)) >= Mathf.Abs(Vector3.Dot(worldB.normalized, right));
            var width = aIsWidth ? worldA : worldB;
            var height = aIsWidth ? worldB : worldA;
            if (Vector3.Dot(height, guide.up) < 0f) height = -height;
            var center = screen.transform.TransformPoint(b.center);
            var normal = Vector3.Cross(worldA, worldB).normalized;
            if (eye && Vector3.Dot(normal, center - eye.position) < 0f) normal = -normal; // para longe do piloto

            var holder = new GameObject("AREA_" + screen.transform.parent.name + "_" + screen.name).transform;
            holder.SetParent(screen.transform.parent, true);
            holder.SetPositionAndRotation(center - normal * 0.006f, Quaternion.LookRotation(normal, height));
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = $"Area {width.magnitude:0.000} x {height.magnitude:0.000} m";
            quad.transform.SetParent(holder, false);
            quad.transform.localScale = new Vector3(width.magnitude, height.magnitude, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = area;

            // Contorno: quatro barras finas na borda exata.
            float w = width.magnitude, h = height.magnitude, t = Mathf.Max(0.004f, Mathf.Min(w, h) * 0.015f);
            foreach (var (pos, size) in new[] { (new Vector3(0, h / 2, 0), new Vector3(w + t, t, t)), (new Vector3(0, -h / 2, 0), new Vector3(w + t, t, t)),
                         (new Vector3(w / 2, 0, 0), new Vector3(t, h + t, t)), (new Vector3(-w / 2, 0, 0), new Vector3(t, h + t, t)) })
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(bar.GetComponent<Collider>());
                bar.name = "Edge";
                bar.transform.SetParent(holder, false);
                bar.transform.localPosition = pos - Vector3.forward * 0.002f;
                bar.transform.localScale = size;
                bar.GetComponent<MeshRenderer>().sharedMaterial = line;
            }
        }

        static Material Mat(string name, Color c, bool transparent)
        {
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Universal Render Pipeline/Unlit");
            m.SetColor("_BaseColor", c);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f); // dos dois lados
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}

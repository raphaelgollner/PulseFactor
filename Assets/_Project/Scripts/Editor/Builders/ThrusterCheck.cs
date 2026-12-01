using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Confere a posicao e o tamanho dos propulsores das naves POLYGON com encaixe (2026-11-27): desenha no lugar de
    // cada marcador Thruster* o disco de brilho (mesmo tamanho do EngineTrails: tamanho x 0,36) e uma chama curta, e
    // fotografa de tras, de lado e de perto. Logs/Snapshots/thrusters_<nave>.png.
    //   -executeMethod PulseFactor.EditorTools.ThrusterCheck.Photos
    public static class ThrusterCheck
    {
        const float NozzleScale = 0.36f; // igual ao EngineTrails

        public static IEnumerable<string> Ships() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Ships" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.Contains("/Source/") && !p.Contains("/_PolyTest/"))
            .Where(p => p.Contains("/Built/") || AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith(WeaponRules.IndicatorName)));

        [MenuItem("PulseFactor/Thruster Check Photos")]
        public static void Photos()
        {
            var (cam, rt, light) = KitStationFactory.Studio(800, 560);
            var glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            glow.SetColor("_BaseColor", new Color(0.3f, 1f, 1f));
            var flame = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            flame.SetColor("_BaseColor", new Color(1f, 0.45f, 0.1f));
            foreach (var path in Ships())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var go = Object.Instantiate(prefab);
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // como no jogo (nariz para +Z)
                var markers = go.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Thruster")).ToList();
                foreach (var m in markers)
                {
                    float size = Mathf.Max(0.8f, Mathf.Abs(m.lossyScale.x));
                    var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(disc.GetComponent<Collider>());
                    disc.transform.position = m.position - Vector3.forward * 0.05f;
                    disc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    disc.transform.localScale = new Vector3(size * NozzleScale, 0.02f, size * NozzleScale);
                    disc.GetComponent<MeshRenderer>().sharedMaterial = glow;
                    var plume = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Object.DestroyImmediate(plume.GetComponent<Collider>());
                    plume.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    plume.transform.localScale = new Vector3(size * NozzleScale * 0.6f, size * 0.9f, size * NozzleScale * 0.6f);
                    plume.transform.position = m.position - Vector3.forward * size * 0.9f;
                    plume.GetComponent<MeshRenderer>().sharedMaterial = flame;
                    disc.transform.SetParent(go.transform, true);
                    plume.transform.SetParent(go.transform, true);
                    Debug.Log($"[ThrusterCheck] {prefab.name} {m.name}: pos {go.transform.InverseTransformPoint(m.position):F2} tamanho {size:0.00} -> disco {size * NozzleScale:0.00} m");
                }
                var b = KitStationFactory.BoundsOf(go.transform);
                var shots = new List<Texture2D>
                {
                    KitStationFactory.Render(cam, rt, b, 25f, 14f, 1.5f),
                    KitStationFactory.Render(cam, rt, b, 90f, 8f, 1.3f),
                    KitStationFactory.Render(cam, rt, new Bounds(new Vector3(b.center.x, b.center.y, b.min.z + b.size.z * 0.15f), b.size * 0.45f), 15f, 10f, 1.1f),
                };
                Debug.Log($"[ThrusterCheck] {prefab.name}: {markers.Count} propulsores, nave {b.size:F1}");
                KitStationFactory.SaveSheet(shots, 3, $"thrusters_{prefab.name}.png");
                foreach (var s in shots) Object.DestroyImmediate(s);
                Object.DestroyImmediate(go);
            }
            KitStationFactory.CloseStudio(cam, rt, light);
        }
    }
}

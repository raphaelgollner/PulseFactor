using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PulseFactor.EditorTools
{
    // Ferramentas de foto usadas pelos geradores e testes de imagem (estudio, foto e folha de fotos). As estacoes do
    // kit Creepy Cat que davam nome a esta classe sairam em 2026-12-01.
    public static class KitStationFactory
    {
        // ---------- Ferramentas de previa ----------

        internal static Bounds BoundsOf(Transform t)
        {
            var renderers = t.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static string SnapshotFolder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Snapshots");

        internal static (Camera cam, RenderTexture rt, GameObject light) Studio(int w, int h)
        {
            var lightGo = new GameObject("PreviewLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.7f;
            lightGo.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
            var cam = new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.13f);
            cam.fieldOfView = 35f;
            cam.farClipPlane = 50000f;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.45f);
            return (cam, rt, lightGo);
        }

        internal static Texture2D Render(Camera cam, RenderTexture rt, Bounds b, float yaw, float pitch, float zoom = 1f)
        {
            float dist = Mathf.Max(b.extents.magnitude, 0.5f) * 3.1f / zoom;
            var dir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
            cam.transform.position = b.center + dir * dist;
            cam.transform.LookAt(b.center);
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        // Folha com varias fotos lado a lado (cols por linha).
        internal static void SaveSheet(List<Texture2D> shots, int cols, string file)
        {
            if (shots.Count == 0) return;
            int w = shots[0].width, h = shots[0].height;
            int rows = (shots.Count + cols - 1) / cols;
            var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false);
            sheet.SetPixels(Enumerable.Repeat(Color.black, sheet.width * sheet.height).ToArray());
            for (int i = 0; i < shots.Count; i++)
                sheet.SetPixels((i % cols) * w, (rows - 1 - i / cols) * h, w, h, shots[i].GetPixels());
            sheet.Apply();
            Directory.CreateDirectory(SnapshotFolder);
            File.WriteAllBytes(Path.Combine(SnapshotFolder, file), sheet.EncodeToPNG());
            foreach (var s in shots) Object.DestroyImmediate(s);
            Object.DestroyImmediate(sheet);
        }

        internal static void CloseStudio(Camera cam, RenderTexture rt, GameObject light)
        {
            cam.targetTexture = null;
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(light);
            rt.Release();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PulseFactor
{
    // Camera so da cabine (pedido do autor, 2026-11-28). Na cabine, a nave do jogador vai para a camada
    // "PlayerCockpit" e e desenhada por esta camera sobreposta (pilha do URP), com plano de corte de 2 cm; a camera
    // do mundo nao desenha a nave e usa 0,5 m. Com 5 cm numa camera so, os planetas (desenhados a 40-94 km) perdiam
    // a briga de profundidade com o ceu e sumiam conforme a direcao do olhar.
    // Bonus: a cabine treme sozinha (o mundo fica firme) no boost, na dobra, no portal, ao decolar, pousar e bater.
    // O pos-processamento roda uma vez, no fim da pilha: na cabine, ligado so nesta camera.
    public class CockpitCamera : MonoBehaviour
    {
        public const string LayerName = "PlayerCockpit";
        const float Near = 0.02f, Far = 400f;

        Camera main, cam;
        int layer = -1;
        AssembledShip ship;
        readonly List<(GameObject go, int layer)> saved = new();
        float rumble, rumbleUntil, kick, rescan;

        public bool Available => layer >= 0 && cam;
        public bool Active { get; private set; }
        public int Layer => layer;
        public float Continuous { get; set; } // tremor continuo pedido pela camera (boost, dobra)

        public static CockpitCamera Create(Camera main)
        {
            var go = new GameObject("CockpitCamera");
            go.transform.SetParent(main.transform, false);
            var cc = go.AddComponent<CockpitCamera>();
            cc.main = main;
            cc.layer = LayerMask.NameToLayer(LayerName);
            if (cc.layer < 0) { Debug.LogWarning("[PulseFactor] Camada PlayerCockpit nao existe: cabine com uma camera so."); return cc; }
            cc.cam = go.AddComponent<Camera>();
            cc.cam.cullingMask = 1 << cc.layer;
            cc.cam.nearClipPlane = Near;
            cc.cam.farClipPlane = Far;
            cc.cam.clearFlags = CameraClearFlags.Depth;
            var data = cc.cam.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.dithering = true;
            var mainData = main.GetUniversalAdditionalCameraData();
            if (!mainData.cameraStack.Contains(cc.cam)) mainData.cameraStack.Add(cc.cam);
            FinishPass.AddTarget(cc.cam);
            cc.cam.enabled = false;
            return cc;
        }

        // Liga na cabine: a nave muda de camada e o pos-processamento passa para o fim da pilha.
        public void SetActive(bool on, AssembledShip s)
        {
            if (!Available) return;
            if (ship != s || !on) Restore();
            if (ship != s) { ship = s; Classify(); }
            ship = s;
            Active = on && ship;
            if (Active) Capture();
            cam.enabled = Active;
            var mainData = main.GetUniversalAdditionalCameraData();
            mainData.renderPostProcessing = !Active;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = Active;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Rumble(float strength, float seconds)
        {
            rumble = Mathf.Max(Time.time < rumbleUntil ? rumble : 0f, strength);
            rumbleUntil = Mathf.Max(rumbleUntil, Time.time + seconds);
        }

        public void Kick(float strength) => kick = Mathf.Clamp01(Mathf.Max(kick, strength));

        // Chamado pela CameraRig depois de posicionar a camera do mundo.
        public void Sync(float dt)
        {
            if (!Active) return;
            cam.fieldOfView = main.fieldOfView;
            // Pecas novas na nave (armas trocadas, luzes) entram na camada da cabine.
            if ((rescan -= dt) <= 0f) { rescan = 0.5f; Capture(); }
            kick = Mathf.Max(0f, kick - dt * 2.2f);
            float r = Time.time < rumbleUntil ? rumble * Mathf.Clamp01((rumbleUntil - Time.time) / 0.5f) : 0f;
            float amount = Continuous + r + kick * kick * 1.5f;
            if (amount < 1e-4f)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                return;
            }
            float t = Time.time * 26f;
            float nx = Mathf.PerlinNoise(t, 3.1f) - 0.5f, ny = Mathf.PerlinNoise(9.7f, t) - 0.5f, nz = Mathf.PerlinNoise(t, 15.3f) - 0.5f;
            transform.localRotation = Quaternion.Euler(nx * 1.1f * amount, ny * 1.1f * amount, nz * 0.6f * amount);
            transform.localPosition = new Vector3(ny, nx, nz) * 0.012f * amount;
        }

        // Interior da cabine (pecas POV, paineis, terminais, luzes): sempre na camada da cabine, entao so a camera da
        // cabine desenha; na terceira pessoa ele aparecia por cima do casco nas naves baixas (2026-11-29). Exterior da
        // cabine (modulos SM_Veh_Part_Cockpit do casco): na camada que a primeira pessoa esconde.
        static readonly string[] InteriorNames = { "SM_Veh_POV", "Painel_", "Terminal_", "CabinLight", "ScreenMount_", "Cockpit_Tech" };
        readonly HashSet<GameObject> interior = new();

        void Classify()
        {
            interior.Clear();
            if (!ship) return;
            int exterior = LayerMask.NameToLayer(CameraRig.ExteriorCockpitLayer);
            foreach (var t in ship.GetComponentsInChildren<Transform>(true))
            {
                if (System.Array.Exists(InteriorNames, n => t.name.StartsWith(n)))
                    foreach (var c in t.GetComponentsInChildren<Transform>(true)) { interior.Add(c.gameObject); c.gameObject.layer = layer; }
                else if (exterior >= 0 && t.name.StartsWith("SM_Veh_Part_Cockpit"))
                    foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.gameObject.layer == 0) c.gameObject.layer = exterior;
            }
        }

        void Capture()
        {
            if (!ship) return;
            foreach (var t in ship.GetComponentsInChildren<Transform>(true))
                if (t.gameObject.layer == 0)
                {
                    saved.Add((t.gameObject, 0));
                    t.gameObject.layer = layer;
                }
        }

        // Devolve tudo da nave que estiver na camada da cabine, inclusive o que nasceu nela com a cabine ligada (brilho e
        // jato dos propulsores copiam a camada do bocal): antes ficavam presos e sumiam na terceira pessoa (2026-11-28).
        void Restore()
        {
            foreach (var (go, l) in saved) if (go) go.layer = l;
            saved.Clear();
            if (!ship || layer < 0) return;
            foreach (var t in ship.GetComponentsInChildren<Transform>(true))
                if (t.gameObject.layer == layer && !interior.Contains(t.gameObject)) t.gameObject.layer = 0;
        }

        void OnDestroy() => Restore();
    }
}

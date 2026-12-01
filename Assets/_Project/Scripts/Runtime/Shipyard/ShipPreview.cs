using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Palco fora da cena (camada propria, sem WorldAnchor: a origem flutuante nao mexe nele) que mostra a nave
    // do estaleiro numa RenderTexture e gera miniaturas das pecas.
    // Overhaul de 2026-11-27: a nave fica sempre centralizada; o jogador gira segurando o mouse (Drag) e, ao soltar,
    // ela volta a girar devagar sozinha. Com um loadout, as armas aparecem nos encaixes; Focus(i) aproxima a camera
    // do encaixe i e contorna a arma (ou o marcador vazio) em ambar.
    public class ShipPreview : MonoBehaviour
    {
        public const int Layer = 30; // a camera principal ignora esta camada (CameraRig)
        static readonly Vector3 StagePosition = new(0f, -100000f, 0f);
        static readonly Vector3 ViewDir = Quaternion.Euler(18f, -150f, 0f) * Vector3.forward;

        static ShipPreview instance;
        public static ShipPreview Instance => instance ? instance : instance = Create();

        public RenderTexture Texture { get; private set; }

        Camera cam;
        Transform stage, pivot;
        GameObject model;
        AssembledShip assembled;
        readonly Dictionary<BlockDef, Texture2D> thumbs = new();
        RenderTexture thumbTarget;

        float yaw, pitch, idle;          // giro da nave; "idle" = segundos desde o ultimo arrasto
        float baseDistance, distance;    // camera: distancia da nave inteira e a atual (suavizada)
        Vector3 lookAt;                  // ponto que a camera olha (suavizado)
        int focus = -1;
        readonly List<GameObject> outlines = new();
        static Material outlineMaterial;

        const float AutoSpin = 12f, ResumeAfter = 1.2f;

        static ShipPreview Create()
        {
            var go = new GameObject("ShipPreview");
            DontDestroyOnLoad(go);
            return go.AddComponent<ShipPreview>();
        }

        void Awake()
        {
            stage = new GameObject("Stage").transform;
            stage.SetParent(transform, false);
            stage.position = StagePosition;
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(stage, false);

            Texture = new RenderTexture(1200, 760, 24) { name = "ShipPreview", antiAliasing = 4 };
            thumbTarget = new RenderTexture(192, 128, 24) { name = "ShipThumb", antiAliasing = 4 };

            cam = new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.transform.SetParent(stage, false);
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.07f, 0.1f, 1f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 2000f;
            cam.targetTexture = Texture;
            cam.enabled = false;

            Light(new Vector3(40, -30, 0), 1.3f, new Color(1f, 0.96f, 0.9f));
            Light(new Vector3(-20, 150, 0), 0.6f, new Color(0.6f, 0.75f, 1f));
        }

        void Light(Vector3 euler, float intensity, Color color)
        {
            var l = new GameObject("PreviewLight").AddComponent<Light>();
            l.transform.SetParent(stage, false);
            l.transform.localRotation = Quaternion.Euler(euler);
            l.type = LightType.Directional;
            l.intensity = intensity;
            l.color = color;
            l.cullingMask = 1 << Layer;
            l.shadows = LightShadows.None;
        }

        // Mostra a nave; com loadout, poe as armas nos encaixes (encaixe vazio mostra o marcador).
        public void Show(ShipBlueprint bp, WeaponLoadout loadout = null, bool keepAngle = true)
        {
            if (model) Destroy(model);
            model = null;
            assembled = null;
            outlines.Clear();
            focus = -1;
            if (bp == null || !BlockRules.IsValid(bp, out _)) return;
            pivot.localRotation = Quaternion.identity;
            model = ShipAssembler.Build(bp, pivot);
            assembled = model.GetComponent<AssembledShip>();
            if (loadout != null && assembled) Arm(loadout);
            Prepare(model);
            // Sempre centralizada: o centro da caixa da nave fica no pivo (que e o que gira).
            var b = BoundsOf(model);
            model.transform.position += pivot.position - b.center;
            float radius = Mathf.Max(b.extents.magnitude, 0.5f) * 1.12f;
            float aspect = (float)Texture.width / Texture.height;
            float fov = cam.fieldOfView * Mathf.Deg2Rad * 0.5f;
            baseDistance = radius / Mathf.Sin(Mathf.Min(fov, Mathf.Atan(Mathf.Tan(fov) * aspect)));
            if (!keepAngle) { yaw = 0f; pitch = 0f; }
            distance = baseDistance;
            lookAt = pivot.position;
            Place();
            cam.enabled = true;
        }

        void Arm(WeaponLoadout loadout)
        {
            var forward = model.transform.forward;
            for (int i = 0; i < loadout.slots.Length && i < assembled.WeaponMounts.Count; i++)
            {
                var s = loadout.slots[i];
                var mount = assembled.WeaponMounts[i];
                if (!mount || s.Empty) continue;
                var prefab = WeaponCatalog.Model(s.kind, s.size, s.tier);
                if (!prefab && WeaponCatalog.Get(s) is { } d) prefab = d.visualPrefab;
                if (!prefab) continue;
                var go = WeaponSystem.Attach(prefab, mount, forward, null, out _, out _);
                go.name = "PreviewWeapon" + i;
            }
        }

        public void Hide()
        {
            cam.enabled = false;
            if (model) Destroy(model);
            model = null;
            assembled = null;
            outlines.Clear();
            focus = -1;
        }

        // Arrasto do mouse sobre a previa (pixels): gira a nave; a rotacao automatica espera um pouco para voltar.
        public void Drag(Vector2 delta)
        {
            yaw += delta.x * 0.4f;
            pitch = Mathf.Clamp(pitch + delta.y * 0.25f, -35f, 35f);
            idle = 0f;
        }

        // Aproxima a camera do encaixe e contorna em ambar o que estiver nele; -1 volta para a nave inteira.
        public void Focus(int slot)
        {
            foreach (var o in outlines) if (o) Destroy(o);
            outlines.Clear();
            focus = slot;
            if (!assembled || slot < 0 || slot >= assembled.WeaponMounts.Count) { focus = -1; return; }
            var mount = assembled.WeaponMounts[slot];
            if (!mount) return;
            outlineMaterial ??= Resources.Load<Shader>("Outline") is { } sh ? new Material(sh) : null;
            if (!outlineMaterial) return;
            float width = Mathf.Clamp(baseDistance * 0.0012f, 0.02f, 0.12f);
            foreach (var r in mount.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
                var o = new GameObject("Outline");
                o.layer = Layer;
                o.transform.SetParent(r.transform, false);
                o.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                var mr = o.AddComponent<MeshRenderer>();
                var mpb = new MaterialPropertyBlock();
                mpb.SetFloat("_Width", width / Mathf.Max(0.01f, r.transform.lossyScale.x));
                mr.sharedMaterial = outlineMaterial;
                mr.SetPropertyBlock(mpb);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                outlines.Add(o);
            }
        }

        void Update()
        {
            if (!cam.enabled || !model) return;
            float dt = Time.unscaledDeltaTime;
            idle += dt;
            if (idle > ResumeAfter) yaw += AutoSpin * dt * Mathf.Clamp01((idle - ResumeAfter) * 0.8f);
            pivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            Place(dt);
        }

        // Camera: olha o centro (ou o encaixe focado, mais perto, sem colar nele).
        void Place(float dt = 0f)
        {
            var target = pivot.position;
            float wantDistance = baseDistance;
            if (focus >= 0 && assembled && focus < assembled.WeaponMounts.Count && assembled.WeaponMounts[focus])
            {
                target = Vector3.Lerp(pivot.position, assembled.WeaponMounts[focus].position, 0.7f);
                wantDistance = baseDistance * 0.6f;
            }
            float k = dt > 0f ? 1f - Mathf.Exp(-6f * dt) : 1f;
            lookAt = Vector3.Lerp(lookAt, target, k);
            distance = Mathf.Lerp(distance, wantDistance, k);
            cam.transform.position = lookAt - ViewDir * distance;
            cam.transform.rotation = Quaternion.LookRotation(ViewDir);
        }

        // Miniatura de uma peca com as cores do fabricante (cache).
        public Texture2D Thumbnail(BlockDef block)
        {
            if (!block || !block.prefab) return null;
            if (thumbs.TryGetValue(block, out var tex) && tex) return tex;

            var go = block.wholeShip ? ShipModelSetup.SpawnClean(block.prefab, pivot) : Instantiate(block.prefab, pivot, false);
            go.SetActive(true);
            if (block.wholeShip) go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            go.name = block.type.ToString(); // ApplyPaint procura por nome
            if (block.type == BlockType.Wing) go.name = "WingL";
            var holder = new GameObject("Holder");
            holder.transform.SetParent(pivot, false);
            go.transform.SetParent(holder.transform, false);
            if (!block.wholeShip)
                ShipAssembler.ApplyPaint(holder, PaintScheme.FromManufacturers(new ShipBlueprint
                {
                    cockpit = block, body = block, tail = block, wing = block,
                }));
            Prepare(holder);

            var savedRotation = pivot.localRotation;
            pivot.localRotation = Quaternion.identity;
            bool wasEnabled = cam.enabled;
            if (model) model.SetActive(false);
            var b = BoundsOf(holder);
            float radius = Mathf.Max(b.extents.magnitude, 0.5f) * 1.1f;
            float aspect = (float)thumbTarget.width / thumbTarget.height;
            float fov = cam.fieldOfView * Mathf.Deg2Rad * 0.5f;
            float dist = radius / Mathf.Sin(Mathf.Min(fov, Mathf.Atan(Mathf.Tan(fov) * aspect)));
            var dir = Quaternion.Euler(22f, -140f, 0) * Vector3.forward;
            cam.transform.position = b.center - dir * dist;
            cam.transform.rotation = Quaternion.LookRotation(dir);
            cam.targetTexture = thumbTarget;
            cam.Render();
            if (model) model.SetActive(true);

            var prev = RenderTexture.active;
            RenderTexture.active = thumbTarget;
            tex = new Texture2D(thumbTarget.width, thumbTarget.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, thumbTarget.width, thumbTarget.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            holder.SetActive(false);
            Destroy(holder);
            cam.targetTexture = Texture;
            pivot.localRotation = savedRotation;
            if (model) Place();
            cam.enabled = wasEnabled;
            thumbs[block] = tex;
            return tex;
        }

        static void Prepare(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        void OnDestroy()
        {
            if (Texture) Texture.Release();
            if (thumbTarget) thumbTarget.Release();
            foreach (var t in thumbs.Values) if (t) Destroy(t);
        }
    }
}

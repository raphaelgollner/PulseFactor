using UnityEngine;

namespace PulseFactor
{
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        // Dock: camera de fora, olhando a nave pousar e parada na plataforma (menus da estacao).
        public enum Mode { Cockpit, ThirdPerson, Showcase, Dock }

        public const string ExteriorCockpitLayer = "ShipExteriorCockpit";

        [SerializeField] float rotationFollow = 6.5f; // quanto maior, mais rapido a camera alcanca a rotacao da nave
        [SerializeField] float showcaseSpeed = 12f; // graus/s

        [Header("Terceira pessoa")]
        [SerializeField] float distanceFactor = 1.6f; // distancia = tamanho visto de tras x isto (2026-11-28: mais perto, era 2,0)
        [SerializeField] float minDistance = 8f;
        [SerializeField] float heightFactor = 0.34f;   // altura sobre a nave, em fracao da distancia
        [SerializeField] float offsetFollow = 4.5f;    // rapidez do recuo / deslize da camera
        [SerializeField] float baseFov = 60f;
        [SerializeField] float speedFov = 5f;          // graus a mais na velocidade maxima
        [SerializeField] float boostFov = 11f;         // graus a mais no boost

        [Header("Docagem")]
        [SerializeField] float dockBlendSeconds = 2.6f;
        [SerializeField] float dockAzimuth = -38f;     // graus em volta da nave (0 = de frente)
        [SerializeField] float dockElevation = 13f;
        [SerializeField] float dockSway = 9f;          // vai e vem lento em volta da nave
        [SerializeField] float dockFrameShift = 0.62f; // nave deslocada para a direita (fracao do meio campo de visao)

        public Mode CurrentMode { get; private set; } = Mode.ThirdPerson;

        // Olhar livre (Z): yaw/pitch em graus somados a camera, em qualquer modo de voo.
        public PlayerShipInput LookSource;

        // Painel lateral aberto (cockpit): a camera vira ate a tela e fecha o campo de visao para ler.
        public CockpitPanels Panels;
        Quaternion Look => LookSource ? Quaternion.Euler(LookSource.LookAngles.y, LookSource.LookAngles.x, 0f) : Quaternion.identity;

        Camera cam;
        CockpitCamera cockpit;
        AssembledShip ship;
        ShipController controller;
        BoostController boost;
        WarpController warp;
        Quaternion followRotation = Quaternion.identity;
        float shipSize = 10f;
        float followSize = 8f; // tamanho visto de tras: largura, altura e so um pouco do comprimento
        Vector3 shipCenter; // centro da nave, no referencial dela
        float showcaseAngle;
        int fullMask = ~0;

        // Terceira pessoa: deslocamento extra (no referencial da camera) e intensidade do boost, suavizados.
        Vector3 drift;
        float rush;
        float trauma;

        // Docagem: de onde a camera saiu (no referencial da nave) e quanto ja andou ate o enquadramento.
        Vector3 blendFromPos;
        Quaternion blendFromRot;
        float dockBlend = 1f, dockTime;

        void Awake() => Init();

        void Init()
        {
            if (cam) return;
            cam = GetComponent<Camera>();
            cam.farClipPlane = 100000f;
            fullMask = cam.cullingMask & ~(1 << ShipPreview.Layer); // palco do estaleiro
            cockpit = CockpitCamera.Create(cam);
            if (cockpit.Available) fullMask &= ~(1 << cockpit.Layer);
        }

        // Efeitos da cabine (2026-11-28): tranco curto e ronco por alguns segundos (so a cabine treme).
        public void CockpitKick(float amount) { Init(); if (cockpit) cockpit.Kick(amount); }
        public void CockpitRumble(float amount, float seconds) { Init(); if (cockpit) cockpit.Rumble(amount, seconds); }

        public void Attach(GameObject shipObject)
        {
            Init();
            if (ship) ship.HideGlass(false);
            ship = shipObject.GetComponent<AssembledShip>();
            controller = shipObject.GetComponent<ShipController>();
            boost = shipObject.GetComponent<BoostController>();
            warp = shipObject.GetComponent<WarpController>();
            var bounds = ship.LocalBounds();
            shipSize = bounds.size.magnitude;
            // Terceira pessoa (playtest 2026-11-28): pela diagonal, a Cargox T2 (42 m de comprido) ficava a 70 m e
            // parecia minuscula. A camera vem de tras, entao o comprimento pesa pouco. Pioneer e Duval ficam iguais.
            followSize = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y * 1.5f, bounds.size.z * 0.45f));
            shipCenter = bounds.center;
            SetMode(CurrentMode);
        }

        public void Toggle() => SetMode(CurrentMode == Mode.Cockpit ? Mode.ThirdPerson : Mode.Cockpit);

        // Tranco na camera (tiro levado, colisao): 0..1, some sozinho.
        public void AddShake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        public void SetMode(Mode mode) => SetMode(mode, false);

        // blend: a camera viaja da posicao atual ate o enquadramento novo (so para Dock).
        public void SetMode(Mode mode, bool blend)
        {
            Init();
            if (ship && mode == Mode.Dock && blend)
            {
                blendFromPos = ship.transform.InverseTransformPoint(transform.position);
                blendFromRot = Quaternion.Inverse(ship.transform.rotation) * transform.rotation;
                dockBlend = 0f;
            }
            else dockBlend = 1f;
            if (mode == Mode.Dock && CurrentMode != Mode.Dock) dockTime = 0f;

            CurrentMode = mode;
            int layer = LayerMask.NameToLayer(ExteriorCockpitLayer);
            cam.cullingMask = mode == Mode.Cockpit && layer >= 0 ? fullMask & ~(1 << layer) : fullMask;
            // Com a camera da cabine, a do mundo nao desenha a nave e fica com o corte de longe (precisao dos planetas).
            bool split = mode == Mode.Cockpit && cockpit && cockpit.Available;
            cam.nearClipPlane = split ? 0.5f : mode == Mode.Cockpit ? 0.05f : 0.3f;
            if (cockpit) cockpit.SetActive(split, ship);
            PostFx.SetCockpit(mode == Mode.Cockpit);
            drift = Vector3.zero;
            if (ship)
            {
                followRotation = ship.transform.rotation;
                ship.HideGlass(mode == Mode.Cockpit);
            }
            Snap();
        }

        void LateUpdate()
        {
            if (!ship) return;
            float dt = Time.deltaTime;
            UpdateRush(dt);
            switch (CurrentMode)
            {
                case Mode.Cockpit:
                    PlaceCockpit(dt, false);
                    if (cockpit)
                    {
                        // Tremor continuo da cabine: boost leve, dobra carregando e ativa mais forte.
                        var ws = warp && warp.Drive != null ? warp.Drive.State : WarpState.Idle;
                        cockpit.Continuous = ws switch { WarpState.Charging => 0.35f, WarpState.Active => 0.45f, WarpState.Exiting => 0.7f, _ => 0f }
                                             + (boost && boost.Active ? 0.25f : 0f);
                        cockpit.Sync(dt);
                    }
                    break;
                case Mode.ThirdPerson:
                    // Rotacao com leve atraso (peso); posicao presa a nave para nao tremer em alta velocidade.
                    float k = 1f - Mathf.Exp(-rotationFollow * dt);
                    followRotation = Quaternion.Slerp(followRotation, ship.transform.rotation, k);
                    drift = Vector3.Lerp(drift, DriftTarget(), 1f - Mathf.Exp(-offsetFollow * dt));
                    var orbit = followRotation * Look;
                    transform.SetPositionAndRotation(ThirdPersonPosition(orbit), orbit * Shake());
                    break;
                case Mode.Showcase:
                    showcaseAngle += showcaseSpeed * Time.unscaledDeltaTime;
                    PlaceShowcase();
                    break;
                case Mode.Dock:
                    dockTime += dt;
                    if (dockBlend < 1f) dockBlend = Mathf.Min(1f, dockBlend + dt / Mathf.Max(0.1f, dockBlendSeconds));
                    PlaceDock();
                    break;
            }
        }

        void Snap()
        {
            if (!ship) return;
            switch (CurrentMode)
            {
                case Mode.Cockpit:
                    focusMount = Panels ? Panels.FocusMount : null;
                    PlaceCockpit(0f, true);
                    break;
                case Mode.ThirdPerson:
                    followRotation = ship.transform.rotation;
                    transform.SetPositionAndRotation(ThirdPersonPosition(followRotation), followRotation);
                    break;
                case Mode.Showcase:
                    PlaceShowcase();
                    break;
                case Mode.Dock:
                    PlaceDock();
                    break;
            }
        }

        // ---------- Terceira pessoa ----------

        float Distance => Mathf.Max(minDistance, followSize * distanceFactor);

        Vector3 ThirdPersonPosition(Quaternion rotation)
        {
            float d = Distance;
            return ship.transform.position + rotation * (new Vector3(0f, d * heightFactor, -d) + drift);
        }

        // A camera "fica para tras": recua com a velocidade e o boost, e a nave desliza para o lado da manobra.
        Vector3 DriftTarget()
        {
            if (!controller || controller.Flight == null) return Vector3.zero;
            float d = Distance;
            float max = Mathf.Max(1f, controller.Flight.EffectiveMaxSpeed(controller.Cargo != null ? controller.Cargo.LoadFraction : 0f));
            var local = Quaternion.Inverse(followRotation) * controller.Velocity / max;
            local = Vector3.ClampMagnitude(local, 1.5f);
            return new Vector3(-local.x * d * 0.16f, -local.y * d * 0.12f, -Mathf.Max(0f, local.z) * d * 0.12f - rush * d * 0.22f);
        }

        void UpdateRush(float dt)
        {
            bool flying = CurrentMode == Mode.Cockpit || CurrentMode == Mode.ThirdPerson;
            bool warping = warp && warp.Drive != null && warp.Drive.State == WarpState.Active;
            float target = flying && (warping || boost && boost.Active) ? 1f : 0f;
            rush = Mathf.Lerp(rush, target, 1f - Mathf.Exp(-(target > rush ? 5f : 2.2f) * dt));
            trauma = Mathf.Max(0f, trauma - dt * 1.6f);
            PostFx.SetRush(rush);

            float speed = 0f;
            if (flying && controller && controller.Flight != null)
                speed = Mathf.Clamp01(controller.Velocity.magnitude / Mathf.Max(1f, controller.Flight.EffectiveMaxSpeed(0f)));
            float third = CurrentMode == Mode.ThirdPerson ? 1f : 0.5f; // no cockpit o efeito e mais contido
            float fov = baseFov + (speed * speedFov + rush * boostFov) * third;
            if (CurrentMode == Mode.Cockpit && focusMount)
            {
                // Indo para um painel: o campo de visao acompanha a mesma animacao da posicao.
                cam.fieldOfView = focusBlend < 1f ? Mathf.Lerp(fromFov, FocusFov, Mathf.SmoothStep(0f, 1f, focusBlend)) : FocusFov;
                return;
            }
            if (CurrentMode == Mode.Cockpit && focusBlend < 1f) fov = Mathf.Lerp(fromFov, fov, Mathf.SmoothStep(0f, 1f, focusBlend));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-(CurrentMode == Mode.Cockpit && focusBlend < 1f ? 30f : 6f) * dt));
        }

        // ---------- Foco nos paineis (cockpit) ----------
        // A camera sai do olho do piloto e desliza ate ficar de frente para a tela escolhida, na distancia em
        // que ela ocupa ~85% da largura com campo de visao fixo. Trocar de painel anima de onde a camera
        // esta ate o proximo; soltar o foco volta ao olho. Pose guardada no referencial da nave.
        const float FocusFov = 50f, FocusSeconds = 0.65f, FocusFill = 0.97f; // mais perto da tela (2026-11-24)
        Transform focusMount;
        Vector3 fromLocalPos;
        Quaternion fromLocalRot = Quaternion.identity;
        float focusBlend = 1f, fromFov, focusWeight;

        void EyePose(out Vector3 pos, out Quaternion rot)
        {
            var eye = ship.EyePoint ? ship.EyePoint : ship.transform;
            pos = ship.transform.InverseTransformPoint(eye.position);
            rot = Quaternion.Euler(ship.EyePitchDeg, 0f, 0f) * Look;
        }

        void PanelPose(Transform mount, out Vector3 pos, out Quaternion rot)
        {
            float w = Mathf.Abs(mount.lossyScale.x), h = Mathf.Abs(mount.lossyScale.y);
            float aspect = cam ? Mathf.Max(0.5f, cam.aspect) : 16f / 9f;
            float tanV = Mathf.Tan(FocusFov * 0.5f * Mathf.Deg2Rad);
            float d = Mathf.Max(w * 0.5f / (FocusFill * tanV * aspect), h * 0.5f / (FocusFill * tanV), 0.12f);
            var world = mount.position - mount.forward * d;
            pos = ship.transform.InverseTransformPoint(world);
            rot = Quaternion.Inverse(ship.transform.rotation) * Quaternion.LookRotation(mount.forward, mount.up);
        }

        void PlaceCockpit(float dt, bool instant)
        {
            var mount = Panels ? Panels.FocusMount : null;
            if (mount != focusMount)
            {
                // Comeca a animacao a partir da pose atual da camera (mesmo vindo de outro painel).
                fromLocalPos = ship.transform.InverseTransformPoint(transform.position);
                fromLocalRot = Quaternion.Inverse(ship.transform.rotation) * transform.rotation;
                fromFov = cam.fieldOfView;
                focusMount = mount;
                focusBlend = 0f;
            }
            Vector3 pos;
            Quaternion rot;
            if (mount) PanelPose(mount, out pos, out rot);
            else EyePose(out pos, out rot);
            focusBlend = instant ? 1f : Mathf.Min(1f, focusBlend + dt / FocusSeconds);
            float k = Mathf.SmoothStep(0f, 1f, focusBlend);
            if (k < 1f)
            {
                pos = Vector3.Lerp(fromLocalPos, pos, k);
                rot = Quaternion.Slerp(fromLocalRot, rot, k);
            }
            focusWeight = mount ? k : 1f - k;
            transform.SetPositionAndRotation(ship.transform.TransformPoint(pos), ship.transform.rotation * rot * (mount ? Quaternion.identity : Shake()));
        }

        // Tremor: ruido suave, mais forte no boost e logo depois de um tranco.
        Quaternion Shake()
        {
            float amount = trauma * trauma * 1.6f + rush * 0.12f;
            if (amount < 1e-4f) return Quaternion.identity;
            float t = Time.time * 22f;
            return Quaternion.Euler(
                (Mathf.PerlinNoise(t, 1.3f) - 0.5f) * 2f * amount,
                (Mathf.PerlinNoise(7.1f, t) - 0.5f) * 2f * amount,
                (Mathf.PerlinNoise(t, 19.7f) - 0.5f) * amount);
        }

        // ---------- Vitrine e docagem ----------

        void PlaceShowcase()
        {
            float d = Mathf.Max(8f, shipSize * 1.4f);
            var t = ship.transform;
            var dir = Quaternion.AngleAxis(showcaseAngle, t.up) * (t.forward + t.up * 0.35f).normalized;
            transform.position = t.position + dir * d;
            transform.LookAt(t.position, t.up);
        }

        // Tres quartos de frente, nave do lado direito da tela (os menus ficam a esquerda), balancando devagar.
        void PlaceDock()
        {
            var t = ship.transform;
            var center = t.TransformPoint(shipCenter);
            float az = dockAzimuth + Mathf.Sin(dockTime * 0.17f) * dockSway;
            var dir = Quaternion.AngleAxis(az, t.up) * Quaternion.AngleAxis(-dockElevation, t.right) * t.forward;
            float d = Mathf.Max(8f, shipSize * 0.95f);
            // Parede ou teto do hangar no caminho: a camera chega mais perto em vez de atravessar.
            if (Physics.Raycast(center, dir, out var hit, d + 1f, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(t))
                d = Mathf.Max(shipSize * 0.6f, hit.distance - 1f);
            var pos = center + dir * d;
            float shift = Mathf.Atan(Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect) * Mathf.Rad2Deg * dockFrameShift;
            var rot = Quaternion.LookRotation(center - pos, t.up) * Quaternion.Euler(0f, -shift, 0f);

            if (dockBlend < 1f)
            {
                float k = Mathf.SmoothStep(0f, 1f, dockBlend);
                pos = Vector3.Lerp(t.TransformPoint(blendFromPos), pos, k);
                rot = Quaternion.Slerp(t.rotation * blendFromRot, rot, k);
            }
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}

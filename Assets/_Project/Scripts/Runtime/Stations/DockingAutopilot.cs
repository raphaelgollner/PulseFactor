using UnityEngine;

namespace PulseFactor
{
    // Pedido de docagem (L), pouso automatico perto da doca e decolagem.
    [RequireComponent(typeof(ShipController))]
    public class DockingAutopilot : MonoBehaviour
    {
        public const string PlayerId = "player";

        public enum Phase { Free, Queued, Authorized, Landing, Docked, Undocking }

        [SerializeField] float landingSeconds = 6f;
        [SerializeField] float undockSeconds = 4f;

        public PlayerShipInput Input;
        public WarpController Warp;
        public TargetSelector Targets;

        public Phase Current { get; private set; }
        public Station Station { get; private set; }
        public Dock Dock { get; private set; }

        public event System.Action Docked, Undocked;
        // Comeco do pouso automatico e da decolagem (a camera troca de enquadramento).
        public event System.Action LandingStarted, UndockStarted;

        ShipController ship;
        Rigidbody body;
        float t, moveSeconds;
        Vector3 fromLocal, viaLocal, toLocal;   // no referencial da plataforma (a estacao gira)
        Quaternion fromRotLocal, toRotLocal;

        void Awake()
        {
            ship = GetComponent<ShipController>();
            body = GetComponent<Rigidbody>();
        }

        void Start()
        {
            if (Input) Input.OnRequestDock += RequestDock;
        }

        // Em cima da plataforma (dentro do quadrado dela, com folga) e a ate ~250 m de altura.
        public static bool IsAbovePad(Vector3 localToPad, float padSize, float maxHeight = 250f)
        {
            float half = padSize * 0.6f;
            return Mathf.Abs(localToPad.x) < half && Mathf.Abs(localToPad.z) < half
                && localToPad.y > 5f && localToPad.y < maxHeight;
        }

        public Station NearestStation(out float distance)
        {
            Station best = null;
            distance = float.MaxValue;
            foreach (var t in TargetRegistry.All)
            {
                if (t is not Station s) continue;
                float d = s.DistanceTo(transform.position);
                if (d < distance) { distance = d; best = s; }
            }
            return best;
        }

        public void RequestDock()
        {
            if (Current != Phase.Free && Current != Phase.Authorized && Current != Phase.Queued) return;
            if (Warp && Warp.Drive.State != WarpState.Idle) return;
            var s = NearestStation(out float dist);
            if (!s) { GameMessages.Post("msg.dock_no_station"); return; }

            if (dist > s.Docking.RequestRange)
            {
                // Fora da zona de influencia: aviso em destaque com a distancia atual.
                HudNotice.Show("notice.dock_too_far", 4f, HudModel.FormatDistance(s.Docking.RequestRange), HudModel.FormatDistance(dist));
                return;
            }
            var shipSize = ship.ClassDef ? ship.ClassDef.dockSize : DockSize.P;
            var r = s.Docking.Request(PlayerId, dist, shipSize, Time.time);
            if (r.reason == DockDenyReason.Queued)
            {
                EnterQueue(s, r);
                return;
            }
            if (!r.granted)
            {
                GameMessages.Post(r.reason switch
                {
                    DockDenyReason.OutOfRange => "msg.dock_out_of_range",
                    DockDenyReason.NoDockOfSize => "msg.dock_no_size",
                    _ => "msg.dock_denied",
                });
                return;
            }
            Grant(s, r.dockIndex);
        }

        void Grant(Station s, int dockIndex)
        {
            if (queuedAt) queuedAt.DockGranted -= OnDockGranted;
            queuedAt = null;
            SetDock(s, s.Docks[dockIndex]);
            Current = Phase.Authorized;
            HudNotice.Show("notice.dock_granted", 7f, Dock.Number.ToString("00"));
            if (Targets) Targets.Select(new DockTarget(Dock));
        }

        // Sem vaga do nosso tamanho: fila, com previsao no feed (atualizada a cada 10 s).
        Station queuedAt;
        float queueNoticeTimer;

        void EnterQueue(Station s, DockRequestResult r)
        {
            if (queuedAt != s)
            {
                if (queuedAt) queuedAt.DockGranted -= OnDockGranted;
                queuedAt = s;
                s.DockGranted += OnDockGranted;
            }
            Station = s;
            Current = Phase.Queued;
            queueNoticeTimer = 0f;
            ShowQueueNotice(r);
        }

        static void ShowQueueNotice(DockRequestResult r)
        {
            if (double.IsNaN(r.etaSeconds)) HudNotice.Show("notice.dock_queue_unknown", 6f, r.queuePosition);
            else HudNotice.Show("notice.dock_queue", 6f, r.queuePosition, System.Math.Ceiling(r.etaSeconds));
        }

        void OnDockGranted(DockGrant g)
        {
            if (g.shipId == PlayerId && queuedAt) Grant(queuedAt, g.dockIndex);
        }

        void SetDock(Station s, Dock d)
        {
            if (Dock) Dock.SetHighlighted(false);
            Station = s;
            Dock = d;
            if (Dock) Dock.SetHighlighted(true);
        }

        void Update()
        {
            switch (Current)
            {
                case Phase.Queued:
                    float qd = Station.DistanceTo(transform.position);
                    Station.Docking.Tick(PlayerId, qd);
                    if (Station.Docking.QueuePosition(PlayerId) == 0 && !Station.Docking.AssignedDock(PlayerId).HasValue)
                    {
                        if (queuedAt) queuedAt.DockGranted -= OnDockGranted;
                        queuedAt = null;
                        Current = Phase.Free;
                        GameMessages.Post("msg.dock_queue_left");
                        break;
                    }
                    queueNoticeTimer += Time.deltaTime;
                    if (queueNoticeTimer >= 10f)
                    {
                        queueNoticeTimer = 0f;
                        ShowQueueNotice(Station.Docking.Request(PlayerId, qd, ship.ClassDef ? ship.ClassDef.dockSize : DockSize.P, Time.time));
                    }
                    break;
                case Phase.Authorized:
                    float dist = Station.DistanceTo(transform.position);
                    Station.Docking.Tick(PlayerId, dist);
                    if (!Station.Docking.AssignedDock(PlayerId).HasValue)
                    {
                        SetDock(null, null);
                        Current = Phase.Free;
                        GameMessages.Post("msg.dock_lost");
                    }
                    else if (IsAbovePad(Dock.transform.InverseTransformPoint(transform.position), Dock.padSize))
                    {
                        BeginMove(Phase.Landing);
                    }
                    break;
                case Phase.Landing:
                    if (Move())
                    {
                        Current = Phase.Docked;
                        Station.Docking.MarkDocked(PlayerId);
                        Dock.SetHighlighted(false);
                        Docked?.Invoke();
                    }
                    break;
                case Phase.Docked:
                    transform.SetPositionAndRotation(Dock.LandingPoint.position, Dock.LandingPoint.rotation);
                    break;
                case Phase.Undocking:
                    if (Move())
                    {
                        Station.Docking.Release(PlayerId);
                        body.isKinematic = false;
                        ship.ControlsLocked = false;
                        if (Targets && Targets.Current is DockTarget) Targets.Select(null); // a doca deixa de ser o alvo
                        SetDock(null, null);
                        Current = Phase.Free;
                        Undocked?.Invoke();
                    }
                    break;
            }
        }

        // Morte/volta pelo seguro: larga pedido, fila ou doca e volta ao voo livre.
        public void ResetToFree()
        {
            if (queuedAt) queuedAt.DockGranted -= OnDockGranted;
            queuedAt = null;
            if (Station) Station.Docking.Release(PlayerId);
            if (Targets && Targets.Current is DockTarget) Targets.Select(null);
            SetDock(null, null);
            Current = Phase.Free;
            body.isKinematic = false;
            ship.ControlsLocked = false;
        }

        // Save feito docado: volta docado na mesma estacao (na doca salva, se ainda estiver livre).
        public bool RestoreDocked(Station s, int preferredDock)
        {
            if (!s || Current != Phase.Free) return false;
            var size = ship.ClassDef ? ship.ClassDef.dockSize : DockSize.P;
            int index = s.Docking.OccupyNow(PlayerId, preferredDock, size);
            if (index < 0) return false;
            SetDock(s, s.Docks[index]);
            Dock.SetHighlighted(false);
            Current = Phase.Docked;
            ship.ControlsLocked = true;
            ship.Stop();
            body.isKinematic = true;
            transform.SetPositionAndRotation(Dock.LandingPoint.position, Dock.LandingPoint.rotation);
            Docked?.Invoke();
            return true;
        }

        // Troca de nave com outro tamanho: o jogador aparece docado na nova plataforma.
        public void MoveToDock(Dock dock)
        {
            if (Current != Phase.Docked || !dock) return;
            SetDock(Station, dock);
            Dock.SetHighlighted(false);
            transform.SetPositionAndRotation(Dock.LandingPoint.position, Dock.LandingPoint.rotation);
        }

        public void Undock()
        {
            if (Current != Phase.Docked) return;
            GameMessages.Post("msg.undock_cleared");
            BeginMove(Phase.Undocking);
        }

        void BeginMove(Phase phase)
        {
            Current = phase;
            ship.ControlsLocked = true;
            ship.Stop();
            body.isKinematic = true;
            t = 0f;
            PlanMove(phase);
            if (phase == Phase.Landing)
            {
                GameMessages.Post("msg.dock_autopilot");
                LandingStarted?.Invoke();
            }
            else if (phase == Phase.Undocking) UndockStarted?.Invoke();
        }

        // Pouso (2026-11-24): em vez de subir ate o ponto de aproximacao e descer de novo, a nave faz uma curva
        // so: desliza ate ficar sobre a plataforma enquanto desce e encosta reto no fim. A decolagem sobe reto e
        // sai para o ponto de aproximacao. Tudo no referencial da doca, que gira com a estacao.
        void PlanMove(Phase phase)
        {
            var pad = Dock.transform;
            var land = pad.InverseTransformPoint(Dock.LandingPoint.position);
            var landRot = Quaternion.Inverse(pad.rotation) * Dock.LandingPoint.rotation;
            if (phase == Phase.Landing)
            {
                fromLocal = pad.InverseTransformPoint(transform.position);
                fromRotLocal = Quaternion.Inverse(pad.rotation) * transform.rotation;
                toLocal = land;
                toRotLocal = landRot;
                // Ponto de controle sobre a plataforma, numa altura entre a da nave e o pouso: a descida fica
                // vertical so no final.
                float height = Mathf.Max(land.y + 6f, Mathf.Lerp(land.y, fromLocal.y, 0.45f));
                viaLocal = new Vector3(land.x, height, land.z);
                // Hangar: o ponto de controle fica do lado de fora da porta, na altura do piso: o fim da curva
                // entra reto pela porta.
                if (Dock.Mouth) viaLocal = pad.InverseTransformPoint(Dock.Mouth.position + Dock.Mouth.forward * 70f);
                float dist = Vector3.Distance(fromLocal, land);
                moveSeconds = Mathf.Clamp(dist / 28f, 3f, landingSeconds);
            }
            else
            {
                var approach = pad.InverseTransformPoint(Dock.ApproachPoint.position);
                fromLocal = land;
                fromRotLocal = landRot;
                toLocal = approach;
                toRotLocal = landRot;
                viaLocal = new Vector3(land.x, approach.y, land.z); // sobe reto e depois avanca
                if (Dock.Mouth) viaLocal = pad.InverseTransformPoint(Dock.Mouth.position + Dock.Mouth.forward * 30f); // sai de re pela porta
                moveSeconds = undockSeconds;
            }
        }

        bool Move()
        {
            t += Time.deltaTime / Mathf.Max(0.1f, moveSeconds);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            // Bezier quadratica: de onde a nave esta, pelo ponto sobre a plataforma, ate o pouso.
            var a = Vector3.Lerp(fromLocal, viaLocal, k);
            var b = Vector3.Lerp(viaLocal, toLocal, k);
            var local = Vector3.Lerp(a, b, k);
            // Gira cedo (nos primeiros 60% ja esta alinhada) para a descida final ser limpa.
            var rotLocal = Quaternion.Slerp(fromRotLocal, toRotLocal, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.6f)));
            var pad = Dock.transform;
            transform.SetPositionAndRotation(pad.TransformPoint(local), pad.rotation * rotLocal);
            return t >= 1f;
        }
    }
}

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Velocidade de Dobra.
    // Guiada (padrao, como o Quantum Travel): J com alvo marcado -> alinhar (mira no alvo, 5 s) -> carregar (10 s)
    // -> a nave viaja sozinha, contorna planetas e sai a uma distancia segura do alvo. So a camera se move;
    // segurar J cancela. Dentro do setor: alvo em outro setor = vai ate o portal do caminho.
    // Manual (desligada no painel da nave): J aquece/cancela/sai; W/S trocam o nivel; o mouse continua pilotando.
    [RequireComponent(typeof(ShipController), typeof(WorldAnchor))]
    public class WarpController : MonoBehaviour
    {
        const float HeadingDot = 0.9f;
        const float AlignDot = 0.992f;      // cone de alinhamento (~7 graus)
        const float CancelHoldSeconds = 0.6f;
        const double ObstacleMinRadius = 5e5; // o Grande Asteroide do Cinturao (com estacao colada) nao conta
        const string GuidedPrefKey = "pulse.guided_warp";

        public WarpSettings settings = new();
        public PlayerShipInput Input;
        public TargetSelector Targets;
        public RouteService Route;

        // Liga/desliga no painel da nave (aba Sistemas). Ligada por padrao.
        public static bool GuidedEnabled
        {
            get => PlayerPrefs.GetInt(GuidedPrefKey, 1) == 1;
            set { PlayerPrefs.SetInt(GuidedPrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // Alvo da dobra: o selecionado com T ou, se nenhum, o proximo ponto da rota. Na guiada fica travado.
        public ITargetable Target => locked ?? (Targets ? Targets.Current : null) ?? (Route ? Route.Waypoint : null);

        public WarpDrive Drive { get; private set; }
        public bool MassLocked { get; private set; }
        public double DistanceToTarget { get; private set; }

        // Dobra guiada em andamento (alinhando, carregando ou viajando).
        public bool GuidedBusy => Drive.Guided && Drive.State != WarpState.Idle;
        public bool Aligned { get; private set; }
        public double RemainingDistance { get; private set; }
        public ITargetable LockedTarget => locked;

        public event System.Action<WarpState> StateChanged;

        ShipController ship;
        WorldAnchor anchor;
        WarpState lastState;
        float lastThrottle;
        ITargetable locked;
        GuidedPath path;
        double travelled;
        float holdTime;
        bool holdArmed;
        readonly List<MassSource> lockSources = new();
        readonly List<MassSource> bodies = new();
        readonly List<(double3 center, double radius)> obstacles = new();
        readonly List<MassSource> artificial = new();   // estacoes e portais (bloqueio de 2 km)
        readonly List<string> artificialIds = new();

        void Awake()
        {
            ship = GetComponent<ShipController>();
            anchor = GetComponent<WorldAnchor>();
            Drive = new WarpDrive(settings);
        }

        void Start()
        {
            if (Input) Input.OnWarp += OnWarpPressed;
        }

        public void OnDamage() => Drive.OnDamage();

        void OnWarpPressed()
        {
            // Dobra guiada em andamento: o toque nao faz nada; segurar cancela (ver UpdateCancelHold).
            if (GuidedBusy) { holdArmed = true; holdTime = 0f; return; }
            switch (Drive.State)
            {
                case WarpState.Idle:
                    if (GuidedEnabled) StartGuided();
                    else if (Drive.TryStartCharge(MassLocked, Target != null, out var reason)) GameMessages.Post("msg.warp_charging");
                    else PostFail(reason);
                    break;
                case WarpState.Charging:
                    Drive.Cancel();
                    GameMessages.Post("msg.warp_cancelled");
                    break;
                case WarpState.Active:
                    ExitWarp("msg.warp_exit");
                    break;
            }
        }

        void PostFail(WarpFailReason reason)
        {
            if (reason == WarpFailReason.Cooldown) GameMessages.Post("msg.warp_cooldown", Mathf.CeilToInt(Drive.Cooldown));
            else GameMessages.Post(reason == WarpFailReason.NoTarget ? "msg.warp_no_target" : "msg.warp_masslocked");
        }

        public void StartGuided()
        {
            var target = Target;
            if (!Drive.TryStartAlign(MassLocked, target != null, out var reason))
            {
                PostFail(reason);
                return;
            }
            locked = target;
            holdArmed = false;
            GameMessages.Post("msg.guided_align", Loc.T("target." + target.DisplayId));
        }

        // Cancela a dobra guiada (segurar J, alvo sumiu, morte...). O HUD mostra "Dobra cancelada".
        public void CancelGuided(bool notify = true)
        {
            if (!GuidedBusy) return;
            bool travelling = Drive.State == WarpState.Active;
            Drive.Cancel();
            ReleaseShip();
            if (travelling) ship.SetVelocity(transform.forward * ship.Flight.EffectiveMaxSpeed(ship.Cargo.LoadFraction) * 0.5f);
            locked = null;
            path = null;
            if (notify)
            {
                GameMessages.Post("msg.warp_cancelled");
                GuidedCancelledAt = Time.unscaledTime;
            }
        }

        // Para o HUD: quando foi o ultimo cancelamento (mostra "DOBRA CANCELADA" por alguns segundos).
        public float GuidedCancelledAt { get; private set; } = -100f;

        void Update()
        {
            var origin = FloatingOrigin.Instance;
            if (!origin) return;
            Drive.TickCooldown(Time.deltaTime);
            var shipWorld = origin.ToWorld(transform.position);

            lockSources.Clear();
            bodies.Clear();
            obstacles.Clear();
            artificial.Clear();
            artificialIds.Clear();
            foreach (var t in TargetRegistry.All)
            {
                if (t is CelestialBody b)
                {
                    var m = b.AsMassSource();
                    lockSources.Add(m);
                    bodies.Add(m);
                    if (b.Radius >= ObstacleMinRadius) obstacles.Add((b.Position.value, b.Radius));
                    continue;
                }
                if (t.Kind != TargetKind.Station && t.Kind != TargetKind.Gate) continue;
                var src = t.Kind == TargetKind.Station ? MassSource.Station(t) : MassSource.Gate(t.Position.value);
                lockSources.Add(src);
                artificial.Add(src);
                artificialIds.Add(t.DisplayId);
            }
            MassLocked = MassLock.IsLocked(shipWorld.value, lockSources);
            double nearestBody = MassLock.NearestDistance(shipWorld.value, bodies);

            if (locked is Object lo && !lo) locked = null; // alvo destruido / setor trocado
            var target = Target;
            bool heading = false;
            DistanceToTarget = double.PositiveInfinity;
            if (target != null)
            {
                var delta = target.Position - shipWorld;
                DistanceToTarget = math.length(delta);
                if (DistanceToTarget > 1)
                    heading = Vector3.Dot(transform.forward, (Vector3)(float3)(delta / DistanceToTarget)) > HeadingDot;
            }

            if (Drive.Guided) UpdateGuided(origin, shipWorld, target);
            else UpdateManual(origin, shipWorld, target, nearestBody, heading);
            // Carregando ou viajando na guiada: o jogador so move a camera.
            if (Input) Input.CameraOnly = Drive.Guided && Drive.State is WarpState.Charging or WarpState.Active or WarpState.Exiting;

            if (Drive.State != lastState)
            {
                lastState = Drive.State;
                StateChanged?.Invoke(lastState);
            }
        }

        // ---------- Manual (a de antes) ----------

        void UpdateManual(FloatingOrigin origin, WorldPosition shipWorld, ITargetable target, double nearestBody, bool heading)
        {
            if (Drive.State == WarpState.Charging && target == null) { Drive.Cancel(); GameMessages.Post("msg.warp_cancelled"); }
            if (Drive.State == WarpState.Charging && MassLocked) { Drive.Cancel(); GameMessages.Post("msg.warp_masslocked"); }

            if (Drive.State == WarpState.Active) ReadGearShift();
            // Fora da dobra o W so e lembrado: segurar W no aquecimento nao vira um toque ao entrar (revisao 10-31).
            else lastThrottle = Input ? Input.Controls.Throttle.ReadValue<float>() : 0f;
            ship.Flight.SteeringScale = Drive.State == WarpState.Active ? WarpDrive.SteeringFactor(Drive.Level) : 1f;
            double speed = Drive.Tick(Time.deltaTime, nearestBody, DistanceToTarget, heading);

            // Passou dentro do bloqueio de massa de uma estacao/portal: sai da dobra e diz por que no feed.
            if (Drive.State == WarpState.Active)
            {
                int locking = MassLock.LockingIndex(shipWorld.value, artificial);
                if (locking >= 0)
                {
                    ExitWarp("msg.warp_drop_masslock", Loc.T("target." + artificialIds[locking]));
                    return;
                }
            }

            if (Drive.State == WarpState.Active)
            {
                ship.TranslationLocked = true;
                ship.Stop();
                double3 dir = (float3)transform.forward;
                anchor.MoveWorld(dir * speed * Time.deltaTime);
                origin.Rebase(anchor.World);
            }
            else if (Drive.State == WarpState.Exiting)
            {
                ExitWarp("msg.warp_arrived", target != null ? Loc.T("target." + target.DisplayId) : "");
            }
        }

        // W/S em dobra: um toque sobe/desce um nivel.
        void ReadGearShift()
        {
            float t = Input ? Input.Controls.Throttle.ReadValue<float>() : 0f;
            if (t > 0.5f && lastThrottle <= 0.5f) { Drive.ShiftUp(); GameMessages.Post("msg.warp_level", Drive.Level); }
            if (t < -0.5f && lastThrottle >= -0.5f) { Drive.ShiftDown(); GameMessages.Post("msg.warp_level", Drive.Level); }
            lastThrottle = t;
        }

        // ---------- Guiada ----------

        void UpdateGuided(FloatingOrigin origin, WorldPosition shipWorld, ITargetable target)
        {
            UpdateCancelHold();
            if (!GuidedBusy) return;
            if (target == null) { CancelGuided(); return; }
            float dt = Time.deltaTime;
            ship.Flight.SteeringScale = 1f;

            switch (Drive.State)
            {
                case WarpState.Aligning:
                {
                    // O jogador mira; a barra so enche com o nariz no alvo e fora do bloqueio de massa.
                    var dir = (Vector3)(float3)math.normalizesafe(target.Position.value - shipWorld.value);
                    Aligned = Vector3.Dot(transform.forward, dir) > AlignDot && !MassLocked;
                    Drive.TickAlign(dt, Aligned);
                    if (Drive.State == WarpState.Charging) GameMessages.Post("msg.guided_charge");
                    break;
                }
                case WarpState.Charging:
                {
                    // Carregando: a nave segura a mira no alvo e para; o jogador so mexe a camera.
                    var dir = (Vector3)(float3)math.normalizesafe(FirstLegTarget(shipWorld, target) - shipWorld.value);
                    ship.AimOverride = dir;
                    ship.ThrottleOverride = 0f;
                    Drive.Tick(dt, double.PositiveInfinity, double.PositiveInfinity, false);
                    if (Drive.State == WarpState.Active) BeginTravel(shipWorld, target);
                    break;
                }
                case WarpState.Active:
                    Travel(origin, dt);
                    break;
                case WarpState.Exiting:
                    ReleaseShip();
                    ship.SetVelocity(transform.forward * ship.Flight.EffectiveMaxSpeed(ship.Cargo.LoadFraction) * 0.5f);
                    string name = Loc.T("target." + target.DisplayId);
                    bool gate = target.Kind == TargetKind.Gate;
                    Drive.Complete();
                    locked = null;
                    path = null;
                    GameMessages.Post(gate ? "msg.guided_gate" : "msg.warp_arrived", name);
                    break;
            }
        }

        // Segurar J por um instante cancela (o toque que comecou a dobra nao conta).
        void UpdateCancelHold()
        {
            bool held = Input && Input.Controls.Warp.IsPressed();
            if (!held) { holdArmed = false; holdTime = 0f; return; }
            if (!holdArmed) return;
            holdTime += Time.unscaledDeltaTime;
            if (holdTime >= CancelHoldSeconds)
            {
                holdArmed = false;
                CancelGuided();
            }
        }

        public float CancelHoldProgress => holdArmed ? Mathf.Clamp01(holdTime / CancelHoldSeconds) : 0f;

        double3 FirstLegTarget(WorldPosition shipWorld, ITargetable target)
        {
            var p = GuidedPath.Build(shipWorld.value, target.Position.value, ExitDistance(target), obstacles);
            return p.Points[1];
        }

        // Onde o alvo estava quando o caminho foi tracado: estacoes e luas andam em orbita (2026-11-25).
        WorldPosition targetAtStart;

        void BeginTravel(WorldPosition shipWorld, ITargetable target)
        {
            targetAtStart = target.Position;
            path = GuidedPath.Build(shipWorld.value, target.Position.value, ExitDistance(target), obstacles);
            travelled = 0;
            ship.ControlsLocked = true;
            ship.TranslationLocked = true;
            ship.Stop();
            GameMessages.Post("msg.guided_travel", Loc.T("target." + target.DisplayId));
        }

        void Travel(FloatingOrigin origin, float dt)
        {
            if (path == null) { CancelGuided(false); return; }
            ship.ControlsLocked = true;
            ship.TranslationLocked = true;
            ship.Stop();
            RemainingDistance = math.max(0, path.Length - travelled);
            double speed = Drive.TickGuided(dt, path.Length, RemainingDistance);
            travelled = math.min(path.Length, travelled + speed * dt);
            var (pos, dir) = path.At(travelled);
            // O caminho acompanha o alvo em orbita: o quanto ele andou desde o inicio entra aos poucos, inteiro no
            // fim (senao a nave chegava onde a lua/estacao estava, a centenas de km).
            if (locked != null && path.Length > 0)
                pos += (locked.Position.value - targetAtStart.value) * (travelled / path.Length);
            anchor.SetWorld(new WorldPosition(pos));
            origin.Rebase(anchor.World);
            // O nariz acompanha o caminho (vira suave nas curvas de desvio).
            var want = Quaternion.LookRotation((Vector3)(float3)dir, transform.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-3f * dt));
        }

        void ReleaseShip()
        {
            ship.AimOverride = null;
            ship.ThrottleOverride = null;
            ship.ControlsLocked = false;
            ship.TranslationLocked = false;
            Aligned = false;
        }

        // Onde a viagem termina: fora do bloqueio de massa e da zona de perigo dos corpos.
        public static double ExitDistance(ITargetable t) => t switch
        {
            CelestialBody b => b.Radius * 1.3 + 2000,
            // A dobra termina no limite do bloqueio de massa (pedido do autor, 2026-11-28): estacao 7 km, portal 2 km. O
            // resto e voando, vendo o trafego chegar e sair.
            _ when t.Kind == TargetKind.Station => MassSource.StationLock(t) + 100, // pirata: 3 km
            _ when t.Kind == TargetKind.Gate => MassSource.GateLockRadius + 100,
            _ when t.Kind == TargetKind.Field => 6000,
            _ => 3000,
        };

        // Saida forcada (ex.: perto demais de um planeta).
        public void ForceExit()
        {
            if (Drive.State == WarpState.Idle) return;
            // So aquecendo (ainda nao entrou em dobra): e um cancelamento, nao uma saida de emergencia (revisao 10-31).
            bool warping = Drive.State is WarpState.Active or WarpState.Exiting;
            if (GuidedBusy)
            {
                CancelGuided(false);
                GameMessages.Post(warping ? "msg.warp_emergency" : "msg.warp_cancelled");
                return;
            }
            bool wasActive = Drive.State != WarpState.Charging;
            Drive.Complete();
            ship.TranslationLocked = false;
            if (wasActive) ship.SetVelocity(transform.forward * ship.Flight.EffectiveMaxSpeed(ship.Cargo.LoadFraction) * 0.5f);
            GameMessages.Post(wasActive ? "msg.warp_emergency" : "msg.warp_cancelled");
        }

        void ExitWarp(string messageKey, params object[] args)
        {
            Drive.Complete();
            ship.TranslationLocked = false;
            ship.SetVelocity(transform.forward * ship.Flight.EffectiveMaxSpeed(ship.Cargo.LoadFraction));
            GameMessages.Post(messageKey, args);
        }
    }
}

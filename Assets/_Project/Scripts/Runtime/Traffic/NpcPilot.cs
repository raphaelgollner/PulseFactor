using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace PulseFactor
{
    // Piloto NPC: viaja entre estacoes (dobra simplificada nas distancias longas), pede doca no tamanho certo,
    // espera na fila, pousa, fica um tempo e decola para o proximo destino. Destino em outro setor: entra no
    // portal e some. Escoltas seguem o lider e orbitam a estacao enquanto ele esta docado.
    [RequireComponent(typeof(ShipController), typeof(WorldAnchor), typeof(NpcShip))]
    public class NpcPilot : MonoBehaviour
    {
        public enum Role { Patrol, Trader, Escort }

        // Economia viva (ALPHA 2): comerciante docou (id da estacao) ou foi destruido indo para uma estacao.
        public static event System.Action<string> TraderDocked, TraderLost;
        enum State { Travel, Warp, Queue, Approach, Glide, Landing, Docked, Undocking }

        const double WarpAbove = 25000; // abaixo disso vai em subluz
        const float OrbitRadius = 1500f, LandSeconds = 5f, UndockSeconds = 4f;

        public Role role;
        public NpcPilot Leader;
        public Vector3 FormationOffset;
        public SectorManager Sectors;
        public System.Random Rng = new();
        public string FirstStationId;   // nasce chegando a esta estacao (estacoes vivas desde o inicio)
        public int WarpLevel = 2;       // nivel de dobra que o NPC usa (mesmas regras do jogador)

        ShipController ship;
        WorldAnchor anchor;
        NpcShip info;
        Rigidbody body;
        State state;
        TrafficPlanner.Destination dest;
        string currentStationId;
        Station station;
        Dock dock;
        float timer, orbitAngle;
        Vector3 moveFrom;
        Quaternion rotFrom;

        // Nave presa (2026-11-24): os postos ficam sobre asteroides enormes e o voo em linha reta ate a estacao ou a
        // doca batia na rocha e parava a 1-5 km; a doca reservada ficava presa e a fila nao andava. Sem progresso por
        // alguns segundos, a nave plana (cinematica, por cima da estacao) ate o ponto que queria alcancar.
        const float StallSeconds = 6f, StallProgress = 25f;
        float stallTimer, stallBest = float.PositiveInfinity;
        Vector3 glideFrom, glideCtrl, glideTo; // no espaco da estacao (imune a troca de origem)
        float glideTime, glideSeconds;
        bool glideToDock;

        // Dobra com as mesmas regras do jogador: bloqueio de massa, aquecimento, niveis, freio e saida a 3 km.
        readonly WarpDrive drive = new(new WarpSettings());
        readonly List<MassSource> lockSources = new(), bodies = new(), artificial = new();
        float massTimer;
        bool massLocked;
        double nearestBody = double.PositiveInfinity;

        bool Busy => state is State.Queue or State.Approach or State.Glide or State.Landing or State.Docked or State.Undocking;
        public Station DockingStation => Busy ? station : null;
        public bool Warping => state == State.Warp;
        public bool ChargingWarp => drive.State == WarpState.Charging;

        void Awake()
        {
            ship = GetComponent<ShipController>();
            anchor = GetComponent<WorldAnchor>();
            info = GetComponent<NpcShip>();
            body = GetComponent<Rigidbody>();
            orbitAngle = UnityEngine.Random.value * 360f;
        }

        void Start()
        {
            if (TryGetComponent<ShipHealth>(out var hp))
                hp.Destroyed += _ => { if (role == Role.Trader && station) TraderLost?.Invoke(station.DisplayId); };
            if (role == Role.Escort) return;
            var first = string.IsNullOrEmpty(FirstStationId) ? null : Sectors.Stations.Find(s => s && s.DisplayId == FirstStationId);
            if (first)
            {
                dest = new TrafficPlanner.Destination { id = FirstStationId };
                station = first;
                state = State.Travel;
            }
            else PickDestination();
        }

        void OnDestroy() => ReleaseDock();

        DockSize Size => ship.ClassDef ? ship.ClassDef.dockSize : DockSize.P;

        void PickDestination()
        {
            var stations = new List<string>();
            foreach (var s in Sectors.Stations)
                if (s && (role != Role.Patrol || PatrolsAt(s))) stations.Add(s.DisplayId);
            var gates = new List<string>();
            foreach (var g in Sectors.Gates) if (g) gates.Add(g.DisplayId);
            dest = TrafficPlanner.NextDestination(Rng, currentStationId, stations, gates, role == Role.Trader);
            station = dest.isGate ? null : Sectors.Stations.Find(s => s && s.DisplayId == dest.id);
            ResetStall();
            state = State.Travel;
        }

        // Estacao pirata so recebe patrulha da faccao dela; as das corporacoes ficam longe (autor, 2026-12-01).
        bool PatrolsAt(Station s)
        {
            string corp = info ? info.Corp : null;
            bool pirate = MassSource.IsPirateStation(s);
            return pirate ? s.Def && s.Def.factionId == corp : !ShipHealth.IsDenFaction(corp);
        }

        WorldPosition DestinationPosition()
        {
            if (dest.isGate)
            {
                var gate = Sectors.FindGate(dest.id);
                return gate ? gate.Position : anchor.World;
            }
            return station ? station.Position : anchor.World;
        }

        CombatBrain brain;

        // Patrulha/escolta so entra em combate em voo normal (nao em dobra, fila ou pouso).
        public bool CanFight => role == Role.Escort || (state == State.Travel && drive.State == WarpState.Idle);

        void Update()
        {
            if (!Sectors || FloatingOrigin.Instance == null) return;
            drive.TickCooldown(Time.deltaTime);
            if (!brain && TryGetComponent(out brain)) brain.CanEngage = () => CanFight;
            if (brain && brain.Engaged) return; // em combate a IA de combate pilota
            if (role == Role.Escort) { UpdateEscort(); return; }

            switch (state)
            {
                case State.Travel: Travel(); break;
                case State.Warp: Warp(); break;
                case State.Queue: Orbit(station ? station.transform.position : transform.position); WaitInQueue(); break;
                case State.Approach: Approach(); break;
                case State.Glide: Glide(); break;
                case State.Landing:
                    if (Move(dock.ApproachPoint.position, dock.LandingPoint, LandSeconds)) Docked();
                    break;
                case State.Docked:
                    transform.SetPositionAndRotation(dock.LandingPoint.position, dock.LandingPoint.rotation);
                    timer -= Time.deltaTime;
                    if (timer <= 0f) { BeginMove(); state = State.Undocking; }
                    break;
                case State.Undocking:
                    if (Move(dock.LandingPoint.position, dock.ApproachPoint, UndockSeconds)) Undocked();
                    break;
            }
        }

        // ---------- Viagem ----------

        void UpdateMass(WorldPosition world)
        {
            massTimer -= Time.deltaTime;
            if (massTimer > 0f) return;
            massTimer = 0.25f;
            lockSources.Clear(); bodies.Clear(); artificial.Clear();
            foreach (var t in TargetRegistry.All)
            {
                if (t is CelestialBody b) { var m = b.AsMassSource(); lockSources.Add(m); bodies.Add(m); }
                else if (t.Kind == TargetKind.Station) { var m = MassSource.Station(t); lockSources.Add(m); artificial.Add(m); }
                else if (t.Kind == TargetKind.Gate) { var m = MassSource.Gate(t.Position.value); lockSources.Add(m); artificial.Add(m); }
            }
            massLocked = MassLock.IsLocked(world.value, lockSources);
            nearestBody = MassLock.NearestDistance(world.value, bodies);
        }

        void Travel()
        {
            var target = DestinationPosition();
            var world = anchor.World;
            double dist = WorldPosition.Distance(world, target);
            UpdateMass(world);

            // Longe do destino: voa em subluz na direcao do alvo ate sair do bloqueio de massa (7 km nas estacoes,
            // 2026-11-28: da para ver as naves saindo) e so carrega a dobra ja apontada para ele.
            if (dist > WarpAbove)
            {
                var toTarget = (Vector3)(float3)math.normalize(target - world);
                bool facing = Vector3.Dot(transform.forward, toTarget) > 0.95f;
                if (drive.State == WarpState.Idle && !massLocked && facing) drive.TryStartCharge(false, true, out _);
                if (drive.State == WarpState.Charging && massLocked) drive.Cancel();
                drive.Tick(Time.deltaTime, nearestBody, dist, true);
                if (drive.State == WarpState.Active)
                {
                    for (int i = 1; i < WarpLevel; i++) drive.ShiftUp();
                    state = State.Warp;
                    ship.TranslationLocked = true;
                    return;
                }
            }
            else if (drive.State == WarpState.Charging) drive.Cancel();

            Steer(FloatingOrigin.Instance.ToLocal(target), 1f);
            if (dest.isGate)
            {
                if (dist < 600) Destroy(gameObject); // atravessou o portal para outro setor
                return;
            }
            if (station && dist < station.Docking.RequestRange * 0.9f) { ResetStall(); RequestDock((float)dist); return; }
            // Perto da estacao e sem avancar: plana ate um ponto acima dela, dentro do alcance de pedido de doca.
            if (station && dist < WarpAbove && Stalled((float)dist))
                StartGlide(station.transform.position + station.transform.up * station.Docking.RequestRange * 0.5f, false);
        }

        void Warp()
        {
            var target = DestinationPosition();
            var world = anchor.World;
            double dist = WorldPosition.Distance(world, target);
            UpdateMass(world);
            double3 dir = math.normalize(target - world);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation((float3)dir), 20f * Time.deltaTime);
            double speed = drive.Tick(Time.deltaTime, nearestBody, dist, true);

            // Tocou o bloqueio de massa de uma estacao/portal (o do destino tambem: a dobra termina no limite dele,
            // 2026-11-28) ou chegou perto: sai da dobra e segue em subluz.
            bool crossedLock = MassLock.LockingIndex(world.value, artificial) >= 0;
            if (drive.State != WarpState.Active || crossedLock)
            {
                drive.Complete();
                ship.TranslationLocked = false;
                ship.SetVelocity(transform.forward * ship.Flight.EffectiveMaxSpeed(ship.Cargo.LoadFraction));
                state = State.Travel;
                return;
            }
            anchor.SetWorld(world + (double3)(float3)transform.forward * speed * Time.deltaTime);
        }

        void Steer(Vector3 goalLocal, float throttle)
        {
            var to = goalLocal - transform.position;
            var input = ship.Input;
            input.aimDirection = to.sqrMagnitude > 1f ? to.normalized : transform.forward;
            input.throttle = throttle;
            ship.Input = input;
        }

        void Orbit(Vector3 center)
        {
            orbitAngle += 6f * Time.deltaTime;
            var goal = center + Quaternion.Euler(0, orbitAngle, 0) * Vector3.forward * OrbitRadius;
            Steer(goal, 0.5f);
        }

        // ---------- Docagem ----------

        void RequestDock(float dist)
        {
            var r = station.Docking.Request(info.Id, dist, Size, Time.time);
            if (r.granted) { Assign(r.dockIndex); return; }
            if (r.reason == DockDenyReason.Queued)
            {
                state = State.Queue;
                station.DockGranted += OnGranted;
            }
            else PickDestination(); // estacao sem doca do nosso tamanho: segue viagem
        }

        void OnGranted(DockGrant g)
        {
            if (g.shipId != info.Id || !station) return;
            station.DockGranted -= OnGranted;
            Assign(g.dockIndex);
        }

        void WaitInQueue()
        {
            if (!station) { PickDestination(); return; }
        }

        void Assign(int index)
        {
            dock = station.Docks[index];
            ResetStall();
            state = State.Approach;
        }

        void Approach()
        {
            // Reserva expirada (demorou demais): segue para outro destino.
            if (!station || !dock || station.Docking.AssignedDock(info.Id) != dock.index) { dock = null; PickDestination(); return; }
            // Desacelera chegando perto (com 300 m/s a nave dava voltas sem nunca entrar no raio de pouso).
            float d = Vector3.Distance(transform.position, dock.ApproachPoint.position);
            Steer(dock.ApproachPoint.position, Mathf.Clamp(d / 900f, 0.12f, 0.7f));
            if (Stalled(d)) { StartGlide(dock.ApproachPoint.position, true); return; }
            if (d < 150f)
            {
                ResetStall();
                BeginMove();
                state = State.Landing;
            }
        }

        bool Stalled(float distance)
        {
            if (distance < stallBest - StallProgress) { stallBest = distance; stallTimer = 0f; return false; }
            stallTimer += Time.deltaTime;
            return stallTimer > StallSeconds;
        }

        void ResetStall()
        {
            stallTimer = 0f;
            stallBest = float.PositiveInfinity;
        }

        // Curva cinematica do ponto atual ao alvo, subindo por cima da estacao (a rocha fica embaixo).
        void StartGlide(Vector3 target, bool toDock)
        {
            ResetStall();
            BeginMove();
            var st = station.transform;
            glideFrom = st.InverseTransformPoint(transform.position);
            glideTo = st.InverseTransformPoint(target);
            float length = Vector3.Distance(glideFrom, glideTo);
            glideCtrl = (glideFrom + glideTo) * 0.5f + Vector3.up * Mathf.Max(400f, length * 0.6f);
            glideSeconds = Mathf.Clamp(length / 160f, 4f, 30f);
            glideTime = 0f;
            glideToDock = toDock;
            state = State.Glide;
        }

        void Glide()
        {
            if (!station || (glideToDock && (!dock || station.Docking.AssignedDock(info.Id) != dock.index)))
            {
                body.isKinematic = false;
                ship.ControlsLocked = false;
                dock = null;
                PickDestination();
                return;
            }
            glideTime += Time.deltaTime / glideSeconds;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(glideTime));
            var st = station.transform;
            var a = Vector3.Lerp(glideFrom, glideCtrl, k);
            var b = Vector3.Lerp(glideCtrl, glideTo, k);
            var p = st.TransformPoint(Vector3.Lerp(a, b, k));
            var dir = st.TransformDirection(b - a);
            var rot = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir, st.up) : transform.rotation;
            transform.SetPositionAndRotation(p, Quaternion.RotateTowards(transform.rotation, rot, 90f * Time.deltaTime));
            if (glideTime < 1f) return;
            if (glideToDock)
            {
                BeginMove();
                state = State.Landing;
            }
            else
            {
                body.isKinematic = false;
                ship.ControlsLocked = false;
                state = State.Travel;
            }
        }

        void Docked()
        {
            state = State.Docked;
            if (role == Role.Trader && station) TraderDocked?.Invoke(station.DisplayId);
            float stay = TrafficPlanner.NpcStay(Rng, Size);
            timer = stay;
            station.Docking.MarkDocked(info.Id);
            station.Docking.SetStayUntil(info.Id, Time.time + stay);
        }

        void Undocked()
        {
            ReleaseDock();
            body.isKinematic = false;
            ship.ControlsLocked = false;
            currentStationId = station ? station.DisplayId : null;
            dock = null;
            PickDestination();
        }

        void ReleaseDock()
        {
            if (station && station.Docking != null)
            {
                station.DockGranted -= OnGranted;
                station.Docking.Release(info.Id);
            }
        }

        void BeginMove()
        {
            ship.Stop();
            ship.ControlsLocked = true;
            body.isKinematic = true;
            timer = 0f;
            moveFrom = transform.position;
            rotFrom = transform.rotation;
        }

        bool Move(Vector3 from, Transform to, float seconds)
        {
            timer += Time.deltaTime / seconds;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(timer));
            transform.SetPositionAndRotation(Vector3.Lerp(moveFrom, to.position, k), Quaternion.Slerp(rotFrom, to.rotation, k));
            return timer >= 1f;
        }

        // ---------- Escolta ----------

        void UpdateEscort()
        {
            if (!Leader) { Destroy(gameObject); return; } // lider entrou no portal ou sumiu
            var leaderStation = Leader.DockingStation;
            if (leaderStation)
            {
                ship.TranslationLocked = false;
                Orbit(leaderStation.transform.position); // nao doca: orbita ate o lider decolar
                return;
            }
            if (Leader.Warping)
            {
                ship.TranslationLocked = true;
                var offset = (double3)(float3)(Leader.transform.rotation * FormationOffset);
                anchor.SetWorld(Leader.GetComponent<WorldAnchor>().World + offset);
                transform.rotation = Leader.transform.rotation;
                return;
            }
            ship.TranslationLocked = false;
            var goal = Leader.transform.TransformPoint(FormationOffset);
            float d = Vector3.Distance(transform.position, goal);
            Steer(goal, Mathf.Clamp01(d / 300f));
        }
    }
}

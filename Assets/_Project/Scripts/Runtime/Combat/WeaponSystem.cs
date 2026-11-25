using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Armas de uma nave (jogador ou NPC): grupos de fogo, carga de energia, municao, projeteis e raio continuo.
    // Quem controla diz quando cada grupo esta pressionado (Trigger) e para onde mirar (AimPoint).
    [RequireComponent(typeof(ShipController))]
    public class WeaponSystem : MonoBehaviour
    {
        public WeaponLoadout Loadout;
        public EnergyPool Energy = new(100f, 25f, 0.6f);
        public bool Armed;                      // travamento de armas (jogador: tecla U)
        public float DamageScale = 1f;          // NPCs batem mais fraco
        public bool InfiniteAmmo;               // NPCs e piratas (fase 5)
        bool ammoWarned;
        public float AimErrorDeg;               // imprecisao dos NPCs
        public Func<FireGroup, bool> Trigger;
        public Func<WeaponDef, Vector3> AimPoint;
        public Func<bool> Suppressed = () => false; // em dobra / docado

        public event Action Fired;

        // Zona de armisticio (fase 5): dentro do bloqueio de estacoes e portais ninguem atira.
        public bool InArmistice { get; private set; }
        float armisticeCheck, armisticeWarned = -10f;

        // Modelo 3D das armas nos encaixes (jogador; os NPCs ficam sem, por desempenho).
        public bool ShowVisuals;
        readonly List<GameObject> weaponModels = new();
        readonly Dictionary<int, Transform> muzzles = new();

        ShipController ship;
        ShipHealth health;
        AssembledShip visual;
        readonly Dictionary<int, LineRenderer> beams = new();
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            ship = GetComponent<ShipController>();
            health = GetComponent<ShipHealth>();
            visual = GetComponent<AssembledShip>();
        }

        public void Configure(ShipClassDef def)
        {
            Energy.Configure(def ? def.energyCapacity : 100f, def ? def.energyRecharge : 25f, 0.6f);
            Energy.Fill();
        }

        // Primeira arma de projetil equipada (velocidade usada no ponto de antecipacao).
        public WeaponDef PrimaryProjectileWeapon()
        {
            if (Loadout == null) return null;
            foreach (var s in Loadout.slots)
            {
                var d = WeaponCatalog.Get(s.kind);
                if (d && !d.beam) return d;
            }
            return null;
        }

        public bool HasCombatWeapon()
        {
            if (Loadout == null) return false;
            foreach (var s in Loadout.slots) if (WeaponCatalog.Get(s.kind)) return true;
            return false;
        }

        // Qualquer coisa nos encaixes (inclui o laser de mineracao, que tambem respeita o travamento).
        public bool HasAnyWeapon() => Loadout != null && System.Array.Exists(Loadout.slots, s => s.kind != WeaponKind.None);

        public Vector3 MountPosition(int index) => Mount(Mathf.Max(0, index));

        void Update()
        {
            float dt = Time.deltaTime;
            Energy.Tick(dt);
            if (Loadout == null) return;
            armisticeCheck -= dt;
            if (armisticeCheck <= 0f) { armisticeCheck = 0.25f; InArmistice = Armistice.Contains(transform.position); }
            bool blocked = !Armed || Suppressed() || InArmistice;
            if (InArmistice && Armed && !Suppressed() && health && health.IsPlayer && Trigger != null
                && (Trigger(FireGroup.Primary) || Trigger(FireGroup.Secondary)) && Time.unscaledTime - armisticeWarned > 3f)
            {
                armisticeWarned = Time.unscaledTime;
                GameMessages.Post("msg.armistice_fire");
            }
            bool fired = false, beaming = false;
            for (int i = 0; i < Loadout.slots.Length; i++)
            {
                var slot = Loadout.slots[i];
                var def = WeaponCatalog.Get(slot.kind);
                if (!def) { Beam(i, false); continue; } // vazio ou laser de mineracao
                bool pressed = !blocked && Trigger != null && Trigger(slot.group);
                if (!pressed) { WeaponLogic.Idle(slot, dt); Beam(i, false); continue; }
                if (def.UsesAmmo && !InfiniteAmmo && slot.ammo <= 0)
                {
                    // Sem municao: avisa uma vez (volta a avisar depois de recarregar).
                    if (!ammoWarned && health && health.IsPlayer) GameMessages.Post("msg.out_of_ammo");
                    ammoWarned = true;
                    continue;
                }
                if (def.UsesAmmo) ammoWarned = false;

                var mount = Mount(i);
                var target = AimPoint != null ? AimPoint(def) : mount + transform.forward * def.range;
                var dir = (target - mount).normalized;
                if (dir == Vector3.zero) dir = transform.forward;

                if (def.beam)
                {
                    bool on = WeaponLogic.Beam(def, Energy, dt);
                    Beam(i, on, mount, dir, def, dt);
                    fired |= on;
                    beaming |= on;
                }
                else if (WeaponLogic.Fire(def, slot, Energy, dt, InfiniteAmmo) > 0)
                {
                    float spread = def.spreadDeg + AimErrorDeg;
                    if (spread > 0f)
                        dir = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread), 0f) * dir;
                    var velocity = dir * def.projectileSpeed + ship.Velocity;
                    Projectile.Spawn(mount + dir * 2f, velocity, def.damage * DamageScale, def.Lifetime, def.color, health,
                        def.kind == WeaponKind.Autocannon ? 1.6f : def.kind == WeaponKind.Gatling ? 0.6f : 1f, def.DamageType);
                    ShotSound(def.kind, mount);
                    fired = true;
                }
            }
            BeamSound(beaming, dt);
            if (fired) Fired?.Invoke();
        }

        // ---------- Som ----------

        AudioSource beamLoop;
        float beamLevel;
        bool IsPlayer => health && health.IsPlayer;

        // Jogador: som sem posicao; NPC: som no espaco, na posicao do encaixe.
        void ShotSound(WeaponKind kind, Vector3 at)
        {
            string name = kind switch
            {
                WeaponKind.Autocannon => "autocannon",
                WeaponKind.Gatling => "gatling",
                _ => "laser_pulse",
            };
            float pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            if (IsPlayer) Sfx.Play(name, 0.55f, pitch);
            else Sfx.PlayAt(name, at, 0.6f, pitch);
        }

        void BeamSound(bool on, float dt)
        {
            if (!on && !beamLoop) return;
            if (!beamLoop) beamLoop = Sfx.Loop(gameObject, "laser_beam_loop", !IsPlayer);
            beamLevel = Mathf.Lerp(beamLevel, on ? 0.45f : 0f, 1f - Mathf.Exp(-18f * dt));
            Sfx.SetLoop(beamLoop, beamLevel);
        }

        public void RefreshVisuals()
        {
            foreach (var m in weaponModels) if (m) Destroy(m);
            weaponModels.Clear();
            muzzles.Clear();
            if (!ShowVisuals || !visual || Loadout == null || !visual.Body) return;
            for (int i = 0; i < Loadout.slots.Length && i < visual.WeaponMounts.Count; i++)
            {
                var def = WeaponCatalog.Get(Loadout.slots[i].kind);
                if (!def || !def.visualPrefab || !visual.WeaponMounts[i]) continue;
                PlaceModel(i, def.visualPrefab, visual.WeaponMounts[i]);
            }
        }

        // Ajusta qualquer modelo: o eixo horizontal mais comprido, do lado mais longe do pivo, e o cano.
        void PlaceModel(int slot, GameObject prefab, Transform mount)
        {
            var go = ShipModelSetup.SpawnClean(prefab, visual.Body);
            go.name = "Weapon" + slot;
            var t = go.transform;
            t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            t.localScale = Vector3.one;
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) { Destroy(go); return; }
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);

            bool alongX = b.size.x > b.size.z;
            float near = alongX ? b.min.x : b.min.z, far = alongX ? b.max.x : b.max.z;
            float reach = Mathf.Abs(far) >= Mathf.Abs(near) ? far : near;
            var barrel = (alongX ? Vector3.right : Vector3.forward) * Mathf.Sign(reach);
            float length = alongX ? b.size.x : b.size.z;
            float target = ship.ClassDef && ship.ClassDef.dockSize != DockSize.P ? 6f : 3.2f;
            float scale = target / Mathf.Max(length, 0.01f);

            t.localScale = Vector3.one * scale;
            t.rotation = Quaternion.LookRotation(transform.forward, mount.up) * Quaternion.Inverse(Quaternion.LookRotation(barrel, Vector3.up));
            t.position = mount.position;

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(t, false);
            muzzle.localPosition = alongX ? new Vector3(reach, b.center.y, b.center.z) : new Vector3(b.center.x, b.center.y, reach);
            muzzles[slot] = muzzle;
            weaponModels.Add(go);
        }

        Vector3 Mount(int index)
        {
            if (muzzles.TryGetValue(index, out var muzzle) && muzzle) return muzzle.position;
            if (visual && visual.WeaponMounts.Count > 0)
            {
                var m = visual.WeaponMounts[index % visual.WeaponMounts.Count];
                if (m) return m.position;
            }
            return transform.position + transform.forward * 4f - transform.up * 0.6f;
        }

        void Beam(int index, bool on, Vector3 from = default, Vector3 dir = default, WeaponDef def = null, float dt = 0f)
        {
            beams.TryGetValue(index, out var line);
            if (!on)
            {
                if (line) line.enabled = false;
                return;
            }
            if (!line)
            {
                line = new GameObject("Beam" + index).AddComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.startWidth = 0.5f;
                line.endWidth = 0.25f;
                line.sharedMaterial = PadBuilder.Emissive(def.color, 3f);
                beams[index] = line;
            }
            var end = from + dir * def.range;
            if (RaycastIgnoringSelf(from, dir, def.range, out var hit))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<ShipHealth>();
                if (target) target.TakeDamage(def.damage * DamageScale * dt, health, def.DamageType);
            }
            line.enabled = true;
            line.SetPosition(0, from);
            line.SetPosition(1, end);
        }

        bool RaycastIgnoringSelf(Vector3 from, Vector3 dir, float range, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(from, dir, hits, range, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = hits[i]; }
            }
            return bestDist < float.MaxValue;
        }

        void OnDisable()
        {
            foreach (var b in beams.Values) if (b) b.enabled = false;
            beamLevel = 0f;
            Sfx.SetLoop(beamLoop, 0f);
        }
    }
}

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
        readonly Dictionary<int, List<Transform>> muzzles = new();   // bocas de cano de cada encaixe (objetos "Muzzle")
        readonly Dictionary<int, float> weaponLength = new();         // comprimento do modelo (tamanho do tiro)
        readonly List<Renderer> hiddenIndicators = new();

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
                var d = WeaponCatalog.Get(s);
                if (d && !d.beam) return d;
            }
            return null;
        }

        public bool HasCombatWeapon()
        {
            if (Loadout == null) return false;
            foreach (var s in Loadout.slots) if (WeaponCatalog.Get(s)) return true;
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
                && (Trigger(FireGroup.Primary) || Trigger(FireGroup.Secondary) || Trigger(FireGroup.Tertiary)) && Time.unscaledTime - armisticeWarned > 3f)
            {
                armisticeWarned = Time.unscaledTime;
                GameMessages.Post("msg.armistice_fire");
            }
            bool fired = false, beaming = false;
            for (int i = 0; i < Loadout.slots.Length; i++)
            {
                var slot = Loadout.slots[i];
                var def = WeaponCatalog.Get(slot);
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

                var mount = Mount(i, slot.barrel);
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
                    // O tiro sai da boca do cano, com o tamanho da arma (2026-11-27): nem minusculo, nem maior que ela.
                    Projectile.Spawn(mount + dir * 0.2f, velocity, def.damage * DamageScale, def.Lifetime, def.color, health,
                        BoltSize(i, def), def.DamageType);
                    slot.barrel++;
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

        // Tamanho visivel do tiro em metros: comprimento ~70% da arma (metralhadora mais curta) e largura
        // proporcional. Sem modelo (NPC), o tamanho de uma arma P ou M.
        Vector3 BoltSize(int slot, WeaponDef def)
        {
            if (!weaponLength.TryGetValue(slot, out float len) || len <= 0f)
                len = Loadout.slots[slot].size == DockSize.M ? 5f : 3.2f;
            // Minimos baixos (2026-11-28): com o marcador P reduzido, o tiro nao pode passar do tamanho da arma.
            float length = Mathf.Clamp(len * 0.7f, 0.3f, 7f) * (def.UsesAmmo ? 0.6f : 1f);
            float width = Mathf.Clamp(len * 0.07f, 0.04f, 0.6f);
            return new Vector3(width, width, length);
        }

        // Modelos das armas nos encaixes (marcadores Hardpoint_Indicator): a arma entra no lugar do marcador, que
        // fica escondido; encaixe vazio mostra o marcador. O laser de mineracao tambem tem modelo.
        public void RefreshVisuals()
        {
            foreach (var m in weaponModels) if (m) Destroy(m);
            weaponModels.Clear();
            muzzles.Clear();
            weaponLength.Clear();
            foreach (var r in hiddenIndicators) if (r) r.enabled = true;
            hiddenIndicators.Clear();
            if (!ShowVisuals || !visual || Loadout == null || !visual.Body) return;
            for (int i = 0; i < Loadout.slots.Length && i < visual.WeaponMounts.Count; i++)
            {
                var slot = Loadout.slots[i];
                var mount = visual.WeaponMounts[i];
                if (!mount || slot.Empty) continue;
                var prefab = WeaponCatalog.Model(slot.kind, slot.size, slot.tier);
                if (!prefab && WeaponCatalog.Get(slot) is { } d) prefab = d.visualPrefab;
                if (!prefab) continue;
                PlaceModel(i, prefab, mount);
            }
        }

        // A arma fica filha do marcador (mesma posicao, giro e escala que o autor deu a ele) e o cano aponta para a
        // frente da nave. As bocas de cano sao os objetos "Muzzle" do prefab.
        void PlaceModel(int slot, GameObject prefab, Transform mount)
        {
            var go = Attach(prefab, mount, transform.forward, hiddenIndicators, out var list, out float len);
            go.name = "Weapon" + slot;
            weaponLength[slot] = len;
            muzzles[slot] = list;
            weaponModels.Add(go);
        }

        // Poe o modelo de arma no marcador (tambem usado na previa do estaleiro): esconde o marcador, deixa a arma
        // filha dele e vira o cano para "forward". Devolve as bocas de cano e o comprimento ao longo do tiro.
        public static GameObject Attach(GameObject prefab, Transform mount, Vector3 forward, List<Renderer> hidden, out List<Transform> tips, out float length)
        {
            foreach (var r in mount.GetComponentsInChildren<Renderer>(true))
                if (r.enabled) { r.enabled = false; hidden?.Add(r); }
            var go = ShipModelSetup.SpawnClean(prefab, mount);
            var t = go.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            tips = new List<Transform>();
            foreach (var c in go.GetComponentsInChildren<Transform>(true)) if (c.name == "Muzzle") tips.Add(c);
            // Cano para tras? Gira meia volta em torno do "cima" do encaixe.
            if (tips.Count > 0)
            {
                var avg = Vector3.zero;
                foreach (var m in tips) avg += m.position;
                avg /= tips.Count;
                if (Vector3.Dot(avg - t.position, forward) < 0f) t.localRotation = Quaternion.AngleAxis(180f, Vector3.up);
            }
            length = 0f;
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length > 0)
            {
                var b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                var f = forward.normalized;
                float len = Mathf.Abs(f.x) * b.size.x + Mathf.Abs(f.y) * b.size.y + Mathf.Abs(f.z) * b.size.z;
                length = len > 0.05f ? len : b.size.magnitude * 0.5f;
            }
            return go;
        }

        // Boca do cano: alterna entre os canos da arma; sem modelo, o marcador do encaixe.
        Vector3 Mount(int index, int barrel = 0)
        {
            if (muzzles.TryGetValue(index, out var list) && list.Count > 0)
            {
                var m = list[Mathf.Abs(barrel) % list.Count];
                if (m) return m.position;
            }
            if (visual && visual.WeaponMounts.Count > 0)
            {
                var m = visual.WeaponMounts[index % visual.WeaponMounts.Count];
                if (m) return m.position;
            }
            return transform.position + transform.forward * 4f - transform.up * 0.6f;
        }

        // Comprimento do modelo da arma no encaixe (0 sem modelo).
        public float WeaponLength(int index) => weaponLength.TryGetValue(index, out var l) ? l : 0f;

        // Todas as bocas de cano de um encaixe (o laser de mineracao sai de todas).
        public IReadOnlyList<Transform> Muzzles(int index) => muzzles.TryGetValue(index, out var l) ? l : (IReadOnlyList<Transform>)System.Array.Empty<Transform>();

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
                if (target)
                {
                    bool shielded = target.State.Shield > 0f;
                    target.TakeDamage(def.damage * DamageScale * dt, health, def.DamageType);
                    if (shielded) ShieldShell.Hit(target, hit.point);
                }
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

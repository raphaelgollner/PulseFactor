using System;
using UnityEngine;

namespace PulseFactor
{
    // Laser de mineracao: com o grupo de fogo pressionado, raycast pela mira ate o alcance. Desde 2026-11-27 e
    // comprado (MK-I a MK-III, so P) e cada laser com o grupo apertado soma a sua velocidade (dois iguais = 2x).
    [RequireComponent(typeof(ShipController))]
    public class MiningLaser : MonoBehaviour
    {
        [SerializeField] float range = MiningSpec.Range;
        [SerializeField] float beamWidth = 0.6f;

        public PlayerShipInput Input;
        public WarpController Warp;
        public WeaponLoadout Loadout;
        public WeaponSystem Weapons;          // travamento (U) e posicao do encaixe
        public Material BeamMaterial;

        public bool Firing { get; private set; }
        public Asteroid CurrentAsteroid { get; private set; }

        ShipController ship;
        readonly MiningProgress progress = new();
        LineRenderer beam;
        readonly System.Collections.Generic.List<LineRenderer> extraBeams = new();
        bool cargoFullWarned, barrenWarned;

        void Awake() => ship = GetComponent<ShipController>();

        void Start()
        {
            beam = new GameObject("MiningBeam").AddComponent<LineRenderer>();
            beam.transform.SetParent(transform, false);
            beam.positionCount = 2;
            beam.startWidth = beamWidth;
            beam.endWidth = beamWidth * 0.4f;
            beam.useWorldSpace = true;
            if (BeamMaterial) beam.sharedMaterial = BeamMaterial;
            beam.enabled = false;
        }

        bool TriggerHeld() => ActiveRate() > 0f;

        // Feed da mineracao (2026-11-28): o que esta sendo coletado, somado a cada 2 s (sem uma linha por unidade).
        AsteroidDeposit collectedFrom;
        int collected;
        float collectedTimer;

        void LateUpdate()
        {
            if (collected <= 0) return;
            collectedTimer += Time.deltaTime;
            if (collectedTimer >= 2f) FlushCollected();
        }

        void FlushCollected()
        {
            collectedTimer = 0f;
            if (collected <= 0 || collectedFrom == null || !collectedFrom.Resource) { collected = 0; return; }
            GameMessages.Post("msg.mining_collected", collected, Loc.T("target." + collectedFrom.Resource.id), collectedFrom.Remaining);
            collected = 0;
        }

        // Asteroide marcado: o conteudo dele no feed (recurso e quantidade, ou "sem recursos").
        public static void Announce(ITargetable target)
        {
            if (target is not Asteroid a || !a) return;
            if (!a.HasResource) { GameMessages.Post("msg.asteroid_barren"); return; }
            GameMessages.Post("msg.asteroid_scan", Loc.T("target." + a.Deposit.Resource.id), a.Deposit.Remaining);
        }

        // Soma da velocidade dos lasers de mineracao cujo grupo esta apertado.
        float ActiveRate()
        {
            if (!Input || Loadout == null || (Weapons && !Weapons.Armed)) return 0f;
            float rate = 0f;
            foreach (var s in Loadout.slots)
                if (s.kind == WeaponKind.MiningLaser && Input.FireHeld(s.group))
                    rate += MiningSpec.Rate(s.tier);
            return rate;
        }

        void Update()
        {
            bool inWarp = Warp && Warp.Drive.State != WarpState.Idle;
            float rate = ActiveRate();
            Firing = rate > 0f && !inWarp && !ship.ControlsLocked;
            CurrentAsteroid = null;
            if (!Firing) { beam.enabled = false; foreach (var b in extraBeams) b.enabled = false; cargoFullWarned = barrenWarned = false; FlushCollected(); return; }
            progress.rate = rate;

            var cam = Camera.main;
            Vector3 origin = Weapons ? Weapons.MountPosition(Loadout.IndexOf(WeaponKind.MiningLaser))
                : transform.position + transform.forward * 4f - transform.up * 0.8f;
            Ray ray = cam && Input ? new Ray(cam.transform.position, Input.AimDirection) : new Ray(origin, transform.forward);
            Vector3 end = ray.origin + ray.direction * range;

            if (RaycastIgnoringSelf(ray, out var hit))
            {
                end = hit.point;
                CurrentAsteroid = hit.collider.GetComponentInParent<Asteroid>();
                if (CurrentAsteroid && !CurrentAsteroid.HasResource)
                {
                    if (!barrenWarned) GameMessages.Post("msg.asteroid_barren");
                    barrenWarned = true;
                }
                else if (CurrentAsteroid)
                {
                    if (ship.Cargo.Free <= 0)
                    {
                        if (!cargoFullWarned) GameMessages.Post("msg.cargo_full");
                        cargoFullWarned = true;
                    }
                    else
                    {
                        int got = progress.Tick(Time.deltaTime, CurrentAsteroid.Deposit, ship.Cargo);
                        if (got > 0)
                        {
                            if (collectedFrom != CurrentAsteroid.Deposit) FlushCollected();
                            collectedFrom = CurrentAsteroid.Deposit;
                            collected += got;
                            CurrentAsteroid.OnMined();
                        }
                    }
                }
            }

            // Um raio por boca de cano de cada laser apertado (o primeiro reaproveita "beam").
            int n = 0;
            for (int i = 0; i < Loadout.slots.Length; i++)
            {
                var s = Loadout.slots[i];
                if (s.kind != WeaponKind.MiningLaser || !Input.FireHeld(s.group)) continue;
                var tips = Weapons ? Weapons.Muzzles(i) : null;
                // Largura do raio proporcional a arma (2026-11-28); sem modelo, a largura padrao.
                float len = Weapons ? Weapons.WeaponLength(i) : 0f;
                float width = len > 0f ? Mathf.Clamp(len * 0.12f, 0.06f, beamWidth) : beamWidth;
                if (tips == null || tips.Count == 0) { Ray(n++, Weapons ? Weapons.MountPosition(i) : origin, end, width); continue; }
                foreach (var tip in tips) if (tip) Ray(n++, tip.position, end, width);
            }
            if (n == 0) Ray(n++, origin, end, beamWidth);
            for (int k = n - 1; k < extraBeams.Count; k++) if (k >= 0) extraBeams[k].enabled = false;
        }

        void Ray(int index, Vector3 from, Vector3 to, float width)
        {
            LineRenderer line = beam;
            if (index > 0)
            {
                while (extraBeams.Count < index)
                {
                    var l = Instantiate(beam, transform);
                    l.name = "MiningBeam" + (extraBeams.Count + 1);
                    extraBeams.Add(l);
                }
                line = extraBeams[index - 1];
            }
            line.enabled = true;
            line.startWidth = width;
            line.endWidth = width * 0.4f;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        readonly RaycastHit[] hits = new RaycastHit[16];

        bool RaycastIgnoringSelf(Ray ray, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(ray, hits, range);
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = hits[i]; }
            }
            return bestDist < float.MaxValue;
        }
    }
}

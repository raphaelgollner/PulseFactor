using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Conteiner de saque: fica girando onde a nave explodiu; o jogador recolhe passando perto (cabe o que couber).
    [RequireComponent(typeof(WorldAnchor))]
    public class LootCrate : MonoBehaviour, ITargetable
    {
        public const float PickupRange = 35f;
        public const float LifetimeSeconds = 300f;

        public static PlayerContext Player; // definido pelo GameBootstrap

        static Material body, stripe;

        readonly List<LootItem> items = new();
        WorldAnchor anchor;
        float life = LifetimeSeconds;

        public WorldPosition Position => anchor.World;
        public string DisplayId => "loot_crate";
        public TargetKind Kind => TargetKind.Loot;

        public static void Spawn(Vector3 localPosition, List<LootItem> contents)
        {
            if (contents == null || contents.Count == 0 || !FloatingOrigin.Instance) return;
            body ??= PadBuilder.Tint(null, new Color(0.35f, 0.38f, 0.42f));
            stripe ??= PadBuilder.Emissive(new Color(1f, 0.6f, 0.15f), 2.5f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "LootCrate";
            go.transform.localScale = Vector3.one * 3f;
            go.GetComponent<Renderer>().sharedMaterial = body;
            var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(band.GetComponent<Collider>());
            band.transform.SetParent(go.transform, false);
            band.transform.localScale = new Vector3(1.05f, 0.25f, 1.05f);
            band.GetComponent<Renderer>().sharedMaterial = stripe;
            var crate = go.AddComponent<LootCrate>();
            crate.items.AddRange(contents);
            go.GetComponent<WorldAnchor>().SetWorld(FloatingOrigin.Instance.ToWorld(localPosition));
        }

        void Awake() => anchor = GetComponent<WorldAnchor>();
        void OnEnable() => TargetRegistry.Register(this);
        void OnDisable() => TargetRegistry.Unregister(this);

        void Update()
        {
            transform.Rotate(20f * Time.deltaTime, 35f * Time.deltaTime, 0f);
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }

            var ship = Player?.Ship;
            if (!ship || Vector3.Distance(ship.transform.position, transform.position) > PickupRange) return;
            Collect(ship.Cargo);
        }

        void Collect(CargoHold cargo)
        {
            bool full = false;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                var res = Player.Contracts ? Player.Contracts.Res(item.resourceId) : null;
                if (!res) { items.RemoveAt(i); continue; }
                int added = cargo.Add(res, item.count);
                if (added > 0) GameMessages.Post("msg.loot_collected", added, Loc.T("target." + res.id));
                if (added < item.count)
                {
                    item.count -= added;
                    items[i] = item;
                    full = true;
                }
                else items.RemoveAt(i);
            }
            if (items.Count == 0) Destroy(gameObject);
            else if (full && !warnedFull) { GameMessages.Post("msg.cargo_full"); warnedFull = true; }
        }

        bool warnedFull;
    }
}

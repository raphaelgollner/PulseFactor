using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    public enum ShipyardError { None, NotEnoughCredits, FleetFull, NoDockOfSize, CargoTooBig, NotHere, Invalid, Busy }

    // Frota do jogador em jogo: compra, modificacao e troca de nave. A nave do jogador e sempre o mesmo
    // GameObject; trocar de nave remonta as pecas, a classe e a carga. Se a nova nave for de outro tamanho,
    // o jogador vai para uma doca livre desse tamanho; sem vaga, espera na fila ("preparando sua nave").
    public class FleetService : MonoBehaviour
    {
        const string SwapId = "player_swap";

        public PlayerContext Player;
        public List<BlockDef> Catalog = new();
        public CockpitPanels Panels;

        public Fleet Fleet { get; } = new();

        // Troca esperando doca livre.
        public bool Preparing => pendingStation;
        public int PreparingQueuePosition => pendingStation ? Math.Max(1, pendingStation.Docking.QueuePosition(SwapId)) : 0;
        public event Action PreparingChanged;

        readonly Dictionary<string, BlockDef> blocks = new();
        Station pendingStation;
        Action pendingCommit;
        Func<ShipyardError> pendingCheck;

        public BlockDef Block(string id)
        {
            if (blocks.Count == 0) foreach (var b in Catalog) if (b) blocks[b.id] = b;
            return id != null && blocks.TryGetValue(id, out var block) ? block : null;
        }

        public ShipBlueprint ActiveBlueprint => Player.Visual.Blueprint;

        // Inicio de jogo / save: registra a nave em uso.
        public void Init(ShipRecord active, IEnumerable<ShipRecord> stored)
        {
            if (active == null)
            {
                active = ShipRecord.From(ActiveBlueprint, Fleet.NewId(), Player.ShipName);
                active.customPaint = ActiveBlueprint.paint != null;
            }
            // Saves antigos: naves com pecas que nao existem mais saem da frota.
            var valid = new List<ShipRecord>();
            if (stored != null)
                foreach (var s in stored) if (Block(s.body)) valid.Add(s);
            Fleet.Restore(active, valid);
        }

        // ---------- Compra ----------

        public ShipyardError Buy(ShipBlueprint bp, string name, Station station)
        {
            if (Preparing) return ShipyardError.Busy;
            if (!BlockRules.IsValid(bp, out _)) return ShipyardError.Invalid;
            if (!Fleet.CanAdd) return ShipyardError.FleetFull;
            int price = ShipPricing.ShipPrice(bp) + (bp.paint != null ? ShipPricing.PaintPrice(bp.body.size) : 0);
            ShipyardError Check() => Player.Wallet.Credits < price ? ShipyardError.NotEnoughCredits
                : !Fleet.CanAdd ? ShipyardError.FleetFull : ShipyardError.None;
            var e = Check();
            if (e != ShipyardError.None) return e;

            var record = ShipRecord.From(bp, Fleet.NewId(), PlayerContext.CleanShipName(string.IsNullOrWhiteSpace(name) ? "PULSE" : name));
            return Transfer(station, bp.body.size, Check, () =>
            {
                Player.Wallet.TrySpend(price);
                StoreCargo();
                Fleet.Add(record, station.DisplayId);
                Activate(record);
                GameMessages.Post("msg.ship_bought", record.name, price);
            });
        }

        // ---------- Modificacao (mesmo tamanho; paga so o que mudou) ----------

        public int ModifyPrice(ShipBlueprint next, bool paintChanged) => ShipPricing.ModifyPrice(ActiveBlueprint, next, paintChanged);

        public ShipyardError Modify(ShipBlueprint next, bool paintChanged)
        {
            if (Preparing) return ShipyardError.Busy;
            if (!BlockRules.IsValid(next, out _)) return ShipyardError.Invalid;
            if (next.body.size != ActiveBlueprint.body.size) return ShipyardError.Invalid;
            if (Player.Ship.Cargo.Used > next.body.classDef.cargoCapacity) return ShipyardError.CargoTooBig;
            int price = ModifyPrice(next, paintChanged);
            if (Player.Wallet.Credits < price) return ShipyardError.NotEnoughCredits;

            Player.Wallet.TrySpend(price);
            var record = Fleet.Active;
            var updated = ShipRecord.From(next, record.id, Player.ShipName);
            record.cockpit = updated.cockpit; record.body = updated.body; record.tail = updated.tail; record.wing = updated.wing;
            record.customPaint = updated.customPaint; record.paint = updated.paint;
            Apply(next, CopyCargo(Player.Ship.Cargo, next.body.classDef.cargoCapacity));
            GameMessages.Post("msg.ship_modified", price);
            return ShipyardError.None;
        }

        // ---------- Troca por nave guardada ----------

        public ShipyardError Swap(string shipId, Station station)
        {
            if (Preparing) return ShipyardError.Busy;
            ShipRecord target = null;
            foreach (var s in Fleet.Stored) if (s.id == shipId) target = s;
            if (target == null || target.stationId != station.DisplayId) return ShipyardError.NotHere;

            return Transfer(station, target.Size(Block), () => ShipyardError.None, () =>
            {
                StoreCargo();
                Fleet.Swap(shipId, station.DisplayId);
                Activate(target);
                GameMessages.Post("msg.ship_swapped", target.name);
            });
        }

        // ---------- Transporte de nave guardada em outra estacao ----------

        public int TransportFee(ShipRecord ship, Station station, GalaxyDef galaxy) =>
            ship == null || !station ? -1 : ShipTransport.FeeBetween(galaxy, ship.stationId, station.DisplayId);

        public ShipyardError Transport(string shipId, Station station, GalaxyDef galaxy)
        {
            ShipRecord ship = null;
            foreach (var s in Fleet.Stored) if (s.id == shipId) ship = s;
            if (ship == null || !station) return ShipyardError.NotHere;
            if (ship.stationId == station.DisplayId) return ShipyardError.None;
            int fee = TransportFee(ship, station, galaxy);
            if (fee < 0) return ShipyardError.Invalid;
            if (!Player.Wallet.TrySpend(fee)) return ShipyardError.NotEnoughCredits;
            Fleet.Move(ship.id, station.DisplayId);
            GameMessages.Post("msg.ship_transported", ship.name, Loc.T("target." + station.DisplayId), fee.ToString("N0"));
            return ShipyardError.None;
        }

        public void CancelPreparing()
        {
            if (!pendingStation) return;
            pendingStation.Docking.Release(SwapId);
            pendingStation.DockGranted -= OnSwapDockGranted;
            pendingStation = null;
            pendingCommit = null;
            pendingCheck = null;
            PreparingChanged?.Invoke();
        }

        // Mesmo tamanho de doca: troca na hora. Outro tamanho: reserva uma doca (ou entra na fila).
        ShipyardError Transfer(Station station, DockSize size, Func<ShipyardError> check, Action commit)
        {
            var dock = Player.Docking.Dock;
            if (dock && dock.size == size)
            {
                commit();
                return ShipyardError.None;
            }
            var r = station.Docking.Request(SwapId, 0f, size, Time.time);
            if (r.reason == DockDenyReason.NoDockOfSize) return ShipyardError.NoDockOfSize;
            pendingStation = station;
            pendingCommit = commit;
            pendingCheck = check;
            if (r.granted) Finish(r.dockIndex);
            else
            {
                station.DockGranted += OnSwapDockGranted;
                PreparingChanged?.Invoke();
            }
            return ShipyardError.None;
        }

        void OnSwapDockGranted(DockGrant g)
        {
            if (g.shipId == SwapId) Finish(g.dockIndex);
        }

        void Finish(int dockIndex)
        {
            var station = pendingStation;
            var commit = pendingCommit;
            var check = pendingCheck;
            station.DockGranted -= OnSwapDockGranted;
            pendingStation = null;
            pendingCommit = null;
            pendingCheck = null;

            var error = check != null ? check() : ShipyardError.None;
            if (error != ShipyardError.None)
            {
                station.Docking.Release(SwapId);
                GameMessages.Post("shipyard." + error);
                PreparingChanged?.Invoke();
                return;
            }
            station.Docking.Release(DockingAutopilot.PlayerId);
            station.Docking.Rename(SwapId, DockingAutopilot.PlayerId);
            station.Docking.MarkDocked(DockingAutopilot.PlayerId);
            commit();
            Player.Docking.MoveToDock(station.Docks[dockIndex]);
            HudNotice.Show("notice.ship_ready", 6f, station.Docks[dockIndex].Number.ToString("00"));
            PreparingChanged?.Invoke();
        }

        // ---------- Montagem da nave ativa ----------

        // A carga da nave que vai ser guardada fica nela.
        void StoreCargo()
        {
            var record = Fleet.Active;
            if (record == null) return;
            record.name = Player.ShipName;
            record.cargo = Snapshot(Player.Ship.Cargo);
            SyncWeapons();
        }

        // Armas da nave em uso -> registro (antes de guardar ou salvar).
        public void SyncWeapons()
        {
            if (Fleet.Active != null && Player.Weapons?.Loadout != null) Fleet.Active.weapons = Player.Weapons.Loadout.ToList();
            if (Fleet.Active != null && Player.Fuel && Player.Fuel.Tank != null) Fleet.Active.fuel = Player.Fuel.Tank.Amount;
        }

        // Valor da nave em uso (pecas + pintura), base do seguro.
        public int ActiveValue() => ShipPricing.ShipPrice(ActiveBlueprint)
            + (ActiveBlueprint.paint != null ? ShipPricing.PaintPrice(ActiveBlueprint.body.size) : 0);

        // Seguro sem dinheiro: troca a nave destruida pela inicial (sem carga).
        public void ReplaceWithStarter(ShipModelDef starter)
        {
            var bp = starter.ToBlueprint();
            var record = ShipRecord.From(bp, Fleet.NewId(), Player.ShipName);
            Fleet.ReplaceActive(record);
            Activate(record);
        }

        // Seguro pago: mesma nave, sem carga.
        public void ClearCargo()
        {
            Apply(ActiveBlueprint, new CargoHold(ActiveBlueprint.body.classDef.cargoCapacity), Player.Weapons.Loadout);
        }

        void Activate(ShipRecord record)
        {
            var bp = record.ToBlueprint(Block);
            var cargo = new CargoHold(bp.body.classDef.cargoCapacity);
            foreach (var e in record.cargo)
            {
                var res = Player.Contracts ? Player.Contracts.Res(e.resourceId) : null;
                if (!res) continue;
                cargo.Add(res, e.count);
                cargo.Reserve(res, e.reserved);
            }
            record.cargo = new List<SaveData.CargoEntry>();
            Player.ShipName = record.name;
            int slots = ShipSlots.Count(bp);
            var sizes = ShipSlots.Sizes(bp);
            var loadout = record.weapons != null && record.weapons.Count > 0
                ? WeaponLoadout.From(record.weapons, slots, sizes) : WeaponLoadout.PlayerDefault(slots, sizes);
            Apply(bp, cargo, loadout);
            if (Player.Fuel) Player.Fuel.Configure(bp.body.classDef.dockSize, record.fuel);
        }

        void Apply(ShipBlueprint bp, CargoHold cargo, WeaponLoadout loadout = null)
        {
            var go = Player.Ship.gameObject;
            ShipAssembler.Rebuild(Player.Visual, bp);
            Player.Ship.Initialize(bp.body.classDef, cargo);

            var box = go.GetComponent<BoxCollider>();
            if (box)
            {
                var bounds = Player.Visual.LocalBounds();
                box.center = bounds.center;
                box.size = bounds.size;
            }
            if (Player.Boost) Player.Boost.ResetTank();
            if (Player.Fuel) Player.Fuel.Configure(bp.body.classDef.dockSize, Player.Fuel.Tank != null ? Player.Fuel.Tank.Amount : -1f);
            // Armas: as da nave (ou as atuais redimensionadas, na modificacao).
            loadout ??= WeaponLoadout.From(Player.Weapons?.Loadout?.ToList(), ShipSlots.Count(bp), ShipSlots.Sizes(bp));
            if (Player.Laser) Player.Laser.Loadout = loadout;
            if (Player.Weapons)
            {
                Player.Weapons.Loadout = loadout;
                Player.Weapons.Configure(bp.body.classDef);
                Player.Weapons.Armed = false;
            }
            if (Player.Visual) Player.Weapons?.RefreshVisuals();
            if (Player.Health) Player.Health.Setup(bp.body.classDef);
            ApplyModules(false);
            Player.CameraRig.Attach(go);
            if (go.TryGetComponent<EngineTrails>(out var trails)) { trails.FlameColor = ShipPaint.Thruster(bp); trails.Refresh(); } // propulsores das pecas novas
            if (Panels) Panels.Build(Player.Visual);
            Player.RaiseShipChanged();
        }

        // ---------- Venda de nave guardada (ALPHA 2) ----------

        public int SellPrice(ShipRecord ship) => ShipPricing.SellPrice(ship.ToBlueprint(Block), ship);

        public ShipyardError Sell(string shipId, Station station)
        {
            if (Preparing) return ShipyardError.Busy;
            ShipRecord target = null;
            foreach (var s in Fleet.Stored) if (s.id == shipId) target = s;
            if (target == null || target.stationId != station.DisplayId) return ShipyardError.NotHere;
            if (target.cargo != null && target.cargo.Exists(c => c.count > 0)) return ShipyardError.CargoTooBig;
            int price = SellPrice(target);
            Fleet.Remove(shipId);
            Player.Wallet.Add(price);
            GameMessages.Post("msg.ship_sold", target.name, price);
            return ShipyardError.None;
        }

        // ---------- Modulos e skills (ALPHA 2) ----------

        public event Action ModulesChanged;

        // Atributos da nave em uso com os modulos dela (escudo e casco mantem a fracao atual).
        public void ApplyModules() => ApplyModules(true);

        public void ApplyModules(bool raiseShipChanged)
        {
            var rec = Fleet.Active;
            var bp = ActiveBlueprint;
            if (rec == null || bp == null || !bp.body || !Player.Ship) return;
            var eff = ShipModules.Effective(bp.body.classDef, rec);
            var hp = Player.Health ? Player.Health.State : null;
            float hullF = hp != null ? hp.HullFraction : 1f, shieldF = hp != null ? hp.ShieldFraction : 1f;
            var cargo = Player.Ship.Cargo;
            if (cargo == null || cargo.Capacity != eff.cargoCapacity) cargo = CopyCargo(Player.Ship.Cargo ?? new CargoHold(eff.cargoCapacity), eff.cargoCapacity);
            bool newCargo = cargo != Player.Ship.Cargo;
            Player.Ship.Initialize(eff, cargo);
            if (Player.Boost) Player.Boost.ResetTank();
            if (Player.Weapons) Player.Weapons.Configure(eff);
            if (Player.Health)
            {
                Player.Health.Setup(eff);
                Player.Health.State.SetHull(Player.Health.State.MaxHull * hullF);
                Player.Health.State.SetShield(Player.Health.State.MaxShield * shieldF);
            }
            if (Player.Skills) Player.Skills.Refresh(rec, eff);
            if (newCargo && raiseShipChanged) Player.RaiseShipChanged(); // o porao novo precisa dos mesmos ouvintes
            ModulesChanged?.Invoke();
        }

        public ShipyardError BuyModule(ModuleKind kind, int tier)
        {
            var rec = Fleet.Active;
            if (rec == null || Preparing) return ShipyardError.Busy;
            var size = ActiveBlueprint.body.size;
            int current = ShipModules.Tier(rec, kind);
            if (tier == current || tier < 0 || tier > ShipModules.MaxTier) return ShipyardError.Invalid;
            if (kind == ModuleKind.Cargo && Player.Ship.Cargo.Used > ShipModules.CargoWith(ActiveBlueprint.body.classDef, tier))
                return ShipyardError.CargoTooBig;
            int price = ShipModules.Price(tier, size) - ShipModules.Refund(current, size);
            if (price > 0 && !Player.Wallet.TrySpend(price)) return ShipyardError.NotEnoughCredits;
            if (price < 0) Player.Wallet.Add(-price);
            ShipModules.SetTier(rec, kind, tier);
            ApplyModules();
            GameMessages.Post(tier > 0 ? "msg.module_installed" : "msg.module_removed",
                Loc.T("module." + kind.ToString().ToLowerInvariant()), tier, Math.Abs(price));
            return ShipyardError.None;
        }

        public ShipyardError BuySkill(SkillId skill)
        {
            var rec = Fleet.Active;
            if (rec == null || Preparing) return ShipyardError.Busy;
            if (ShipModules.HasSkill(rec, skill)) return ShipyardError.Invalid;
            int price = ShipModules.SkillCost(ActiveBlueprint.body.size);
            if (!Player.Wallet.TrySpend(price)) return ShipyardError.NotEnoughCredits;
            rec.skills ??= new List<string>();
            rec.skills.Add(skill.ToString());
            ApplyModules();
            GameMessages.Post("msg.skill_bought", Loc.T("skill." + skill), price);
            return ShipyardError.None;
        }

        // Ordem das teclas: a skill sobe uma posicao (a primeira vai para o fim).
        public void MoveSkillUp(SkillId skill)
        {
            var list = Fleet.Active?.skills;
            if (list == null) return;
            int i = list.IndexOf(skill.ToString());
            if (i < 0) return;
            list.RemoveAt(i);
            list.Insert(i == 0 ? list.Count : i - 1, skill.ToString());
            ApplyModules();
        }

        public static List<SaveData.CargoEntry> Snapshot(CargoHold hold)
        {
            var list = new List<SaveData.CargoEntry>();
            foreach (var kv in hold.Contents)
                list.Add(new SaveData.CargoEntry { resourceId = kv.Key.id, count = kv.Value, reserved = hold.Reserved(kv.Key) });
            return list;
        }

        static CargoHold CopyCargo(CargoHold from, int capacity)
        {
            var to = new CargoHold(capacity);
            foreach (var kv in from.Contents)
            {
                to.Add(kv.Key, kv.Value);
                to.Reserve(kv.Key, from.Reserved(kv.Key));
            }
            return to;
        }

        void OnDestroy() => CancelPreparing();
    }
}

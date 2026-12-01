using UnityEngine;
using UnityEngine.UIElements;

namespace PulseFactor
{
    // Aba MODULOS do terminal (so em estacao com estaleiro, ALPHA 2): os 6 modulos da nave em uso com os tiers
    // (fabrica, T1, T2, T3) e o preco de cada troca (o tier antigo devolve 50%), e as skills: comprar, a tecla de
    // cada uma (1/2/3) e subir na ordem. A nave so liga tantas skills quanto os encaixes da classe.
    public class ModulesView
    {
        readonly PlayerContext player;
        readonly System.Action refresh;

        public ModulesView(PlayerContext player, System.Action refresh)
        {
            this.player = player;
            this.refresh = refresh;
        }

        public void Build(VisualElement content)
        {
            var fleet = player.Fleet;
            var rec = fleet ? fleet.Fleet.Active : null;
            var bp = fleet ? fleet.ActiveBlueprint : null;
            if (rec == null || bp == null || !bp.body) return;
            var size = bp.body.size;
            var baseDef = bp.body.classDef;
            var eff = ShipModules.Effective(baseDef, rec);

            Title(content, Loc.T("modules.title", player.ShipName));
            foreach (var kind in ShipModules.Kinds)
            {
                int tier = ShipModules.Tier(rec, kind);
                var row = Row(content, "module-row");
                var info = new VisualElement();
                info.AddToClassList("module-info");
                row.Add(info);
                Lbl(info, "label module-name").text = Loc.T("module." + kind.ToString().ToLowerInvariant());
                Lbl(info, "label-small module-desc").text = Loc.T("module.desc_" + kind.ToString().ToLowerInvariant(), Stat(kind, eff));
                for (int t = 0; t <= ShipModules.MaxTier; t++)
                {
                    int target = t;
                    int cost = ShipModules.Price(t, size) - ShipModules.Refund(tier, size);
                    string label = t == 0 ? Loc.T("modules.stock") : $"T{t}  +{Mathf.RoundToInt(ShipModules.Bonus(kind, t) * 100)}%";
                    string price = t == tier ? Loc.T("modules.installed") : cost >= 0 ? $"{cost:N0} cr" : $"+{-cost:N0} cr";
                    var b = new Button(() => Report(fleet.BuyModule(kind, target))) { text = label + "\n" + price };
                    b.AddToClassList("btn");
                    b.AddToClassList("module-tier");
                    b.EnableInClassList("module-tier-on", t == tier);
                    b.SetEnabled(t != tier && (cost <= 0 || player.Wallet.Credits >= cost));
                    row.Add(b);
                }
            }

            int slots = Mathf.Clamp(baseDef.skillSlots, 1, 3);
            Title(content, Loc.T("modules.skills_title", slots));
            var equipped = ShipModules.Equipped(rec, baseDef);
            int skillCost = ShipModules.SkillCost(size);
            foreach (var skill in ShipModules.Skills)
            {
                var row = Row(content, "module-row");
                var info = new VisualElement();
                info.AddToClassList("module-info");
                row.Add(info);
                Lbl(info, "label module-name").text = Loc.T("skill." + skill);
                Lbl(info, "label-small module-desc").text = Loc.T("skill.desc_" + skill);
                bool owned = ShipModules.HasSkill(rec, skill);
                int key = equipped.IndexOf(skill);
                var state = Lbl(row, "label module-state");
                state.text = !owned ? $"{skillCost:N0} cr" : key >= 0 ? Loc.T("modules.skill_key", key + 1) : Loc.T("modules.skill_spare");
                if (!owned)
                {
                    var buy = new Button(() => Report(fleet.BuySkill(skill))) { text = Loc.T("terminal.buy") };
                    buy.AddToClassList("btn");
                    buy.SetEnabled(player.Wallet.Credits >= skillCost);
                    row.Add(buy);
                }
                else
                {
                    var up = new Button(() => { fleet.MoveSkillUp(skill); refresh(); }) { text = Loc.T("modules.skill_up") };
                    up.AddToClassList("btn");
                    up.SetEnabled(rec.skills.Count > 1);
                    row.Add(up);
                }
            }
        }

        // Valor atual do atributo, ja com o modulo (para a descricao).
        static string Stat(ModuleKind kind, ShipClassDef d) => kind switch
        {
            ModuleKind.Generator => $"{d.energyCapacity:0} / {d.energyRecharge:0.#}/s",
            ModuleKind.Shield => $"{d.shieldCapacity:0} / {d.shieldRegen:0.#}/s",
            ModuleKind.Hull => $"{(d.startingHull ? d.startingHull.baseHp : 100f) * d.hullMultiplier:0}",
            ModuleKind.Engine => $"{d.maxSpeed:0} m/s",
            ModuleKind.Cargo => $"{d.cargoCapacity} t",
            _ => $"{d.scannerRange / 1000.0:0.#} km",
        };

        void Report(ShipyardError e)
        {
            if (e == ShipyardError.NotEnoughCredits) GameMessages.Post("trade.NotEnoughCredits");
            else if (e == ShipyardError.CargoTooBig) GameMessages.Post("modules.cargo_too_big");
            else if (e == ShipyardError.Busy) GameMessages.Post("shipyard.Busy");
            refresh();
        }

        static void Title(VisualElement parent, string text) => Lbl(parent, "section-title").text = text;

        static VisualElement Row(VisualElement parent, string cls)
        {
            var e = new VisualElement();
            e.AddToClassList(cls);
            parent.Add(e);
            return e;
        }

        static Label Lbl(VisualElement parent, string classes)
        {
            var l = new Label();
            foreach (var c in classes.Split(' ')) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }
    }
}

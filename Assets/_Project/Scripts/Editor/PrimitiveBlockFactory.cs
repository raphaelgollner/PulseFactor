using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PulseFactor.EditorTools
{
    // Gera os blocos provisorios (primitivas) das 6 naves e todos os dados de naves.
    // Idempotente: rodar de novo sobrescreve. Convencoes de sockets: ver plano, Task 2.
    public static class PrimitiveBlockFactory
    {
        public const string ExteriorCockpitLayer = "ShipExteriorCockpit";

        const string DataRoot = "Assets/_Project/Data";
        const string ShipsData = DataRoot + "/Ships";
        const string BlocksData = ShipsData + "/Blocks";
        const string ResourcesData = DataRoot + "/Resources";
        const string WeaponsData = DataRoot + "/Weapons";
        const string PrefabRoot = "Assets/_Project/Prefabs/Blocks";
        const string MaterialRoot = "Assets/_Project/Materials";



        [MenuItem("PulseFactor/Generate Primitive Blocks")]
        public static void Generate()
        {
            EnsureFolders();
            EnsureLayer(ExteriorCockpitLayer);

            var standard = Hull("hull_standard", 100);
            var military = Hull("hull_military", 200);
            var scout = Class(ShipClass.Scout, 40, 220, 90, 50, 1, standard);
            var cargo = Class(ShipClass.Cargo, 15, 130, 45, 500, 2, standard);
            var assault = Class(ShipClass.Assault, 30, 180, 75, 10, 3, military);

            // As naves antigas do pre-alpha (Razzor, Cybertech, Master Hauling e as do pacote HiRez) sairam em 2026-12-01.
            var std = standard; var mil = military;
            var reinforcedHull = Hull("hull_reinforced", 200);
            // Naves POLYGON (fabricantes decididos pelo autor em 2026-11-28). Prefabs renomeados com o fabricante na
            // frente; os ids continuam os antigos (saves). Cargox com a pintura de fabrica laranja e amarela.
            var magna = Manufacturer("magna", new Color(0.93f, 0.45f, 0.1f), new Color(0.98f, 0.78f, 0.16f), new Color(0.16f, 0.14f, 0.12f));
            var atlas = Manufacturer("atlas", new Color(0.36f, 0.40f, 0.26f), new Color(0.22f, 0.23f, 0.25f), new Color(1f, 0.62f, 0.17f));
            MagnaShips.Livery();
            void Poly(string id, string file, ManufacturerDef maker, ShipClass cls, DockSize size, int cargo, float maxSpeed, float accel, float turn,
                HullTypeDef hull, float shield, float energy, float recharge, double scanner, float boost, int price)
            {
                if (System.IO.File.Exists($"{ShipPrefabs}/Built/{file}.prefab"))
                    WholeShip(id, "Built/" + file, maker, cls, size, cargo, maxSpeed, accel, turn, hull, shield, energy, recharge, scanner, boost, price);
            }
            // Prefabs com o fabricante na frente (2026-11-30); Cargox refeitas pelo autor com os assets novos.
            Poly("cargox_t1", "Magna_Cargox_T1", magna, ShipClass.Cargo, DockSize.P, 220, 175, 26, 64, std, 120, 150, 32, 5000, 150, 14000);
            Poly("cargox_t2", "Magna_Cargox_T2", magna, ShipClass.Cargo, DockSize.M, 750, 270, 34, 32, reinforcedHull, 280, 220, 42, 6000, 200, 98000);
            // Numeros provisorios [Claude]: Duval caca leve; Heavy Duty Daddy (SM_Ship_Bomber_02) caca pesado P.
            Poly("duval_light", "Atlas_Duval_Light", atlas, ShipClass.Assault, DockSize.P, 40, 300, 36, 86, std, 110, 160, 34, 5000, 160, 16000);
            Poly("heavy_duty_daddy", "Magna_Heavy_Duty_Daddy", magna, ShipClass.Assault, DockSize.P, 30, 300, 28, 62, mil, 170, 210, 40, 5000, 140, 24000);
            // Duval Heavy (2026-11-29): variante pesada da Duval Light, seis motores. Numeros provisorios [Claude]:
            // mais carga, casco militar e escudo, um pouco mais lenta e menos agil.
            Poly("duval_heavy", "Atlas_Duval_Heavy", atlas, ShipClass.Assault, DockSize.P, 50, 270, 32, 72, mil, 160, 190, 36, 5000, 150, 26000);
            // Naves novas do autor (2026-11-30). Numeros provisorios [Claude]: Killmonger e um Assault M grande (59 m);
            // Venon, um Assault P rapido; Cargox Mule (feita pelo Claude a partir da T1), cargueira P com prateleira.
            Poly("killmonger", "Atlas_Killmonger", atlas, ShipClass.Assault, DockSize.M, 120, 240, 24, 40, mil, 380, 300, 50, 6000, 160, 140000);
            Poly("venon", "Atlas_Venon", atlas, ShipClass.Assault, DockSize.P, 25, 330, 40, 95, std, 120, 170, 36, 5000, 180, 21000);
            Poly("cargox_mule", "Magna_Cargox_Mule", magna, ShipClass.Cargo, DockSize.P, 360, 160, 22, 50, std, 140, 150, 32, 5000, 140, 32000);
            // Naves modulares (PulseFactor/Generate Modular Ships); so entram se os prefabs existirem.
            // Pioneer: nave inicial da Atlas, Scout (2026-11-28; numeros da Rapid Fire Starter, que ela substitui).
            ModularShip("pioneer", atlas, ShipClass.Scout, 60, 190, 32, 78, std, 90, 130, 30, 5000, 150, 6000);
            RemoveOldShips();

            // Minerios (autor, 2026-12-01): preco base e quanto um asteroide rende. O carvao saiu do jogo.
            Resource("iron", 50, 30); Resource("ice", 30, 15); Resource("titanium", 90, 10); Resource("copper", 30, 30);
            Resource("platinum", 180, 5); Resource("gold", 120, 10); Resource("cobalt", 95, 5); Resource("liborium", 620, 3);
            AssetDatabase.DeleteAsset($"{ResourcesData}/Resource_coal.asset");

            // Escudo e gerador por classe (fase 4: combate).
            Combat(scout, 80, 10, 150, 35);
            Combat(cargo, 120, 10, 150, 32);
            Combat(assault, 150, 14, 200, 45);

            // Armas (fase 4A): energia gasta o anel; balistica usa municao.
            Weapon("pulse_laser", WeaponKind.PulseLaser, beam: false, damage: 9, rate: 4, energy: 3, ammo: 0, speed: 1100, range: 1500, spread: 0, price: 1500, ammoPrice: 0, new Color(0.3f, 0.85f, 1f));
            // Metralhadora (playtest 2026-11-28): cadencia 1,5 -> 5 tiros/s (dano por tiro menor: 45 -> 60 dano/s) e 5000 balas.
            Weapon("autocannon", WeaponKind.Autocannon, beam: false, damage: 12, rate: 5f, energy: 0, ammo: 5000, speed: 900, range: 1800, spread: 0.4f, price: 2500, ammoPrice: 1, new Color(1f, 0.75f, 0.3f));
            // Overhaul de 2026-11-27: Laser de Plasma (pulse_laser) e Metralhadora (autocannon); laser continuo e gatling
            // sairam. Os modelos por tamanho e tier vem da pasta Hardpoints (WeaponCatalog.Model); aqui fica o P MK-I.
            foreach (var old in new[] { "beam_laser", "gatling" }) AssetDatabase.DeleteAsset($"{WeaponsData}/Weapon_{old}.asset");
            WeaponModel("pulse_laser", "Laser_Plasma_MKI_P.prefab");
            WeaponModel("autocannon", "Metralhadora_MKI_P.prefab");
            // Produtos de comercio entre estacoes (fase 2E).
            Resource("medical", 55); Resource("construction", 95); Resource("ship_parts", 140);
            Resource("scrap", 15); Resource("rations", 35); Resource("processors", 120);
            Resource("energy_cells", 75); Resource("solid_fuel", 80); Resource("alloys", 95); Resource("water", 50);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PulseFactor] Blocos primitivos e dados de naves gerados.");
        }

        // ---------- Dados ----------

        // Fase 5 (2026-11-25): +50% de escudo e casco em todas as naves (o pirata matava rapido demais).
        const float DurabilityBoost = 1.5f;

        static HullTypeDef Hull(string id, int hp)
        {
            var h = Asset<HullTypeDef>($"{ShipsData}/Hull_{id}.asset");
            h.id = id; h.baseHp = Mathf.RoundToInt(hp * DurabilityBoost);
            EditorUtility.SetDirty(h);
            return h;
        }

        static ShipClassDef Class(ShipClass c, float accel, float maxSpeed, float turn, int cargo, int weapons, HullTypeDef hull, string assetName = null)
        {
            var d = Asset<ShipClassDef>($"{ShipsData}/Class_{assetName ?? c.ToString()}.asset");
            // 2026-11-24 (autor): todas as naves P e M chegam a 300 m/s; a aceleracao continua de cada modelo.
            d.shipClass = c; d.acceleration = accel; d.maxSpeed = Mathf.Max(maxSpeed, 300f); d.turnRateDeg = turn;
            d.cargoCapacity = cargo; d.weaponSlots = weapons; d.skillSlots = 1; d.startingHull = hull;
            d.fullCargoSpeedPenalty = 0.15f; d.releaseDecelFactor = 0.3f; d.cruiseAdjustRate = 60f;
            EditorUtility.SetDirty(d);
            return d;
        }

        static ManufacturerDef Manufacturer(string id, Color primary, Color secondary, Color accent)
        {
            var m = Asset<ManufacturerDef>($"{ShipsData}/Manufacturer_{id}.asset");
            m.id = id; m.primary = primary; m.secondary = secondary; m.accent = accent;
            EditorUtility.SetDirty(m);
            return m;
        }

        const string ShipPrefabs = "Assets/_Project/Prefabs/Ships";

        // Nave inteira: classe propria (para balancear uma a uma), bloco de corpo e modelo.
        static void WholeShip(string id, string prefabPath, ManufacturerDef maker, ShipClass shipClass, DockSize size, int cargo, float maxSpeed,
            float accel, float turn, HullTypeDef hull, float shield, float energy, float recharge, double scanner, float boost, int price)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ShipPrefabs}/{prefabPath}.prefab");
            if (!prefab) { Debug.LogError("[PulseFactor] Prefab de nave nao encontrado: " + prefabPath); return; }
            int hardpoints = ShipModelSetup.CountHardpoints(prefab);

            var c = Class(shipClass, accel, maxSpeed, turn, cargo, hardpoints, hull, id);
            c.dockSize = size;
            c.scannerRange = scanner;
            c.boostCapacity = boost;
            Combat(c, shield, shipClass == ShipClass.Assault ? 14 : 10, energy, recharge);

            var def = Asset<BlockDef>($"{BlocksData}/Block_{id}_body.asset");
            def.id = id + "_body";
            def.type = BlockType.Body;
            def.manufacturer = maker;
            def.originClass = shipClass;
            def.multiclass = false;
            def.size = size;
            def.prefab = prefab;
            def.classDef = c;
            def.wholeShip = true;
            def.hardpoints = hardpoints;
            def.hardpointSizes = ShipModelSetup.HardpointSizes(prefab, size);
            def.price = price;
            EditorUtility.SetDirty(def);

            var model = Asset<ShipModelDef>($"{ShipsData}/Model_{id}.asset");
            model.id = id;
            model.body = def;
            model.cockpit = model.tail = model.wing = null;
            EditorUtility.SetDirty(model);
        }

        static void ModularShip(string id, ManufacturerDef maker, ShipClass shipClass, int cargo, float maxSpeed, float accel, float turn,
            HullTypeDef hull, float shield, float energy, float recharge, double scanner, float boost, int price)
        {
            string name = char.ToUpperInvariant(id[0]) + id.Substring(1);
            if (!System.IO.File.Exists($"{ModularShipFactory.OutFolder}/{name}.prefab")) return;
            WholeShip(id, name, maker, shipClass, DockSize.P, cargo, maxSpeed, accel, turn, hull, shield, energy, recharge, scanner, boost, price);
        }

        // Tira do jogo as naves antigas de blocos (assets gerados; os prefabs novos nao sao tocados).
        static void RemoveOldShips()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:BlockDef", new[] { BlocksData }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!AssetDatabase.LoadAssetAtPath<BlockDef>(path).wholeShip) AssetDatabase.DeleteAsset(path);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:ShipModelDef", new[] { ShipsData }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var model = AssetDatabase.LoadAssetAtPath<ShipModelDef>(path);
                if (!model.body || !model.body.wholeShip) AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.DeleteAsset(PrefabRoot);
        }

        static void WeaponModel(string id, string file)
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponDef>($"{WeaponsData}/Weapon_{id}.asset");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Hardpoints/" + file);
            if (!w || !model) { Debug.LogWarning("[PulseFactor] Modelo de arma nao encontrado: " + file); return; }
            w.visualPrefab = model;
            EditorUtility.SetDirty(w);
        }

        static void Combat(ShipClassDef c, float shield, float regen, float energy, float recharge)
        {
            c.shieldCapacity = Mathf.Round(shield * DurabilityBoost);
            c.shieldRegen = regen;
            c.shieldRegenDelay = 4f;
            c.energyCapacity = energy;
            c.energyRecharge = recharge;
            c.strafeAccelFactor = 0.4f;  // strafe mais forte (2026-11-24)
            c.strafeMaxFactor = 0.14f;   // com vMax 300: ~42 m/s de lado
            EditorUtility.SetDirty(c);
        }

        static void Weapon(string id, WeaponKind kind, bool beam, float damage, float rate, float energy, int ammo,
            float speed, float range, float spread, int price, int ammoPrice, Color color)
        {
            Directory.CreateDirectory(WeaponsData);
            var w = Asset<WeaponDef>($"{WeaponsData}/Weapon_{id}.asset");
            w.id = id; w.kind = kind; w.beam = beam; w.damage = damage; w.fireRate = rate; w.energyPerShot = energy;
            w.ammoCapacity = ammo; w.projectileSpeed = speed; w.range = range; w.spreadDeg = spread;
            w.price = price; w.ammoPrice = ammoPrice; w.color = color;
            EditorUtility.SetDirty(w);
        }

        static void Resource(string id, int price, int asteroidYield = 0)
        {
            var r = Asset<ResourceDef>($"{ResourcesData}/Resource_{id}.asset");
            r.id = id; r.basePrice = price; r.asteroidYield = asteroidYield;
            EditorUtility.SetDirty(r);
        }

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        // ---------- Materiais, pastas e layer ----------

        static void EnsureFolders()
        {
            foreach (var p in new[] { BlocksData, ResourcesData })
                Directory.CreateDirectory(p);
            AssetDatabase.Refresh();
        }

        public static void EnsureLayer(string layerName)
        {
            if (LayerMask.NameToLayer(layerName) >= 0) return;
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var sp = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(sp.stringValue))
                {
                    sp.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    return;
                }
            }
            Debug.LogError("[PulseFactor] Sem layer livre para " + layerName);
        }
    }
}

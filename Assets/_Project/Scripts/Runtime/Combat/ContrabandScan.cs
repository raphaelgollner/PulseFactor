using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Escaneamento de carga (ALPHA 2): uma patrulha de corporacao ou da Federacao a menos de 1,5 km escaneia a carga do
    // jogador (3 s). Achando mercadoria ilegal (Smoosh), confisca tudo e multa: 1.500 cr + 100 por unidade, para a
    // corporacao da patrulha. Cada patrulha escaneia o jogador no maximo uma vez a cada 2 min. [decisoes do Claude]
    public class ContrabandScan : MonoBehaviour
    {
        public const float Range = 1500f, ScanSeconds = 3f, Cooldown = 120f;
        public const int BaseFine = 1500, PerUnit = 100;

        public PlayerContext Player;
        public List<ResourceDef> Resources = new();

        readonly Dictionary<NpcShip, float> lastScan = new();
        NpcShip scanning;
        float scanTimer, checkTimer;

        void Update()
        {
            if (Player == null || !Player.Ship || Player.Ship.Cargo == null) return;
            var d = Player.Docking;
            if (d && d.Current != DockingAutopilot.Phase.Free && d.Current != DockingAutopilot.Phase.Authorized) { scanning = null; return; }
            if (scanning)
            {
                if (Vector3.Distance(scanning.transform.position, transform.position) > Range * 1.3f) { scanning = null; return; }
                scanTimer -= Time.deltaTime;
                if (scanTimer <= 0f) { Finish(scanning); scanning = null; }
                return;
            }
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f) return;
            checkTimer = 1f;
            if (IllegalUnits() == 0) return;
            foreach (var t in TargetRegistry.All)
            {
                if (t is not NpcShip npc || npc.Role != "npc_patrol" || string.IsNullOrEmpty(npc.Corp)) continue;
                if (Vector3.Distance(npc.transform.position, transform.position) > Range) continue;
                if (lastScan.TryGetValue(npc, out var at) && Time.time - at < Cooldown) continue;
                lastScan[npc] = Time.time;
                scanning = npc;
                scanTimer = ScanSeconds;
                GameMessages.Post("msg.contraband_scan");
                return;
            }
        }

        int IllegalUnits()
        {
            int n = 0;
            foreach (var r in Resources) if (r && r.illegal) n += Player.Ship.Cargo.Count(r);
            return n;
        }

        void Finish(NpcShip patrol)
        {
            int units = 0;
            foreach (var r in Resources)
            {
                if (!r || !r.illegal) continue;
                int n = Player.Ship.Cargo.Count(r);
                if (n <= 0) continue;
                units += Player.Ship.Cargo.Remove(r, n);
            }
            if (units == 0) return;
            long fine = BaseFine + (long)PerUnit * units;
            Player.Fines.Add(patrol.Corp, fine, null);
            GameMessages.Post("msg.contraband_fined", units, fine, Loc.T("corp." + patrol.Corp));
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace PulseFactor
{
    // Pirata de um contrato de caca.
    public class HuntTag : MonoBehaviour
    {
        public string ContractId;
    }

    // Contratos de caca (fase 5, etapa 4): poe o grupo pirata no campo quando o jogador esta no setor, conta os abates
    // (de qualquer nave) e paga a recompensa da permissao de abate da Federacao.
    public class HuntService : MonoBehaviour
    {
        public PlayerContext Player;
        int permitKills;
        float timer;
        readonly HashSet<string> spawned = new(); // grupos ja colocados neste carregamento do setor

        void OnEnable() => NpcDeath.Died += OnDied;
        void OnDisable() => NpcDeath.Died -= OnDied;

        public void SectorLoaded() => spawned.Clear();

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || Player == null || !Player.Contracts || !Player.Sectors || !Player.Sectors.Current) return;
            timer = 1f;
            string sector = Player.Sectors.Current.id;
            foreach (var c in Player.Contracts.Log.Active)
            {
                if (c.type != ContractType.Hunt || c.huntSectorId != sector || spawned.Contains(c.id)) continue;
                var spawner = SpawnerFor(c.huntFieldId);
                if (!spawner) continue;
                spawner.SpawnHuntGroup(c.Remaining, c.id);
                spawned.Add(c.id);
            }
        }

        static PirateSpawner SpawnerFor(string fieldId)
        {
            foreach (var s in FindObjectsByType<PirateSpawner>(FindObjectsSortMode.None))
                if (s.Field && s.Field.DisplayId == fieldId) return s;
            return null;
        }

        void OnDied(NpcDeath ship, ShipHealth killer)
        {
            if (Player == null || !ship) return;
            var health = ship.GetComponent<ShipHealth>();
            if (!health || health.Faction != ShipHealth.PirateFaction) return;

            if (ship.TryGetComponent<HuntTag>(out var tag) && Player.Contracts)
                Player.Contracts.Log.RecordHuntKill(tag.ContractId, Player.Wallet, Player.Contracts.Reputation);

            // Permissao de abate: recompensa por pirata e reputacao com a Federacao a cada 3.
            if (killer && killer.IsPlayer && HuntRules.HasPermit(Player.ReputationWith(HuntRules.PermitCorp)))
            {
                Player.Wallet.Add(HuntRules.Bounty);
                permitKills++;
                GameMessages.Post("msg.bounty_paid", HuntRules.Bounty);
                if (permitKills % HuntRules.KillsPerRep == 0)
                {
                    Player.Contracts?.Reputation?.Change(HuntRules.PermitCorp, 1);
                    GameMessages.Post("msg.rep_gained_hunt", Loc.T("corp." + HuntRules.PermitCorp), 1);
                }
            }
        }
    }
}

using System;
using UnityEngine;

namespace PulseFactor
{
    public enum WarpState { Idle, Charging, Active, Exiting, Aligning } // Aligning: so na dobra guiada

    public enum WarpFailReason { None, NoTarget, MassLocked, AlreadyActive, Cooldown }

    // Recarga depois da dobra (fase 5): 10 s + 80 s por milhao de km, no maximo 90 s.
    public static class WarpCooldown
    {
        public const double Min = 7.5, PerMillionKm = 60, Max = 67.5; // 25% menos (playtest 2026-11-25)
        public static double For(double meters) => Math.Min(Max, Min + PerMillionKm * Math.Max(0, meters) / 1e9);
    }

    [Serializable]
    public class WarpSettings
    {
        public float chargeTime = 8f;           // +3 s (pedido do autor, 2026-11-28)
        public float damageDelay = 1f;
        public float maxDamageDelay = 3f;
        public double[] levelSpeeds = { 1e6, 3e6, 1e7 }; // m/s: niveis 1, 2 e 3 da dobra manual (1.000, 3.000, 10.000 km/s; sistema maior em 2026-11-22)
        public double rampSeconds = 3;                  // tempo para ir de 0 ao teto do nivel
        public double brakeK = 1.0;                     // 1/s: v <= brakeK * distancia ao alvo (indo na direcao dele)
        public double bodyK = 1.0;                      // 1/s: v <= bodyK * distancia a superficie do corpo mais proximo
        public double exitDistance = 2100; // no limite do bloqueio de 2 km do portal (estacao: sai antes, ao cruzar os 7 km)

        [Header("Dobra guiada")]
        public float alignTime = 5f;            // barra de alinhamento
        public float guidedChargeTime = 13f;    // barra de carga (+3 s, 2026-11-28; o alinhamento continua 5 s)
        public float alignDrainTime = 2.5f;     // mira fora do cone: a barra esvazia neste tempo
        public double guidedCruiseSeconds = 20; // tempo de cruzeiro alvo (a velocidade se ajusta a distancia)
        public double guidedMinSpeed = 5e4;
        public double guidedMaxSpeed = 3e9;
        public double guidedRampSeconds = 3;
        public double guidedBrakeK = 1.2;       // 1/s: v <= k * distancia que falta
    }

    // Logica pura da Velocidade de Dobra: aquecimento, 3 niveis (marchas), freio perto do alvo e de corpos.
    public class WarpDrive
    {
        readonly WarpSettings s;
        float elapsed, addedDelay;

        public WarpDrive(WarpSettings settings) { s = settings; }

        public WarpState State { get; private set; }
        public WarpSettings Settings => s;
        public int Level { get; private set; } = 1;
        public int MaxLevel => s.levelSpeeds.Length;
        public double LevelSpeed => s.levelSpeeds[Level - 1];
        public float ChargeTotal => (Guided ? s.guidedChargeTime : s.chargeTime) + addedDelay;

        // Dobra guiada: alinhar (5 s) -> carregar (10 s) -> viagem automatica ate o alvo travado.
        public bool Guided { get; private set; }
        public float AlignProgress { get; private set; }
        public float ChargeRemaining => State == WarpState.Charging ? Mathf.Max(0f, ChargeTotal - elapsed) : 0f;
        public float ChargeProgress => State == WarpState.Charging ? Mathf.Clamp01(elapsed / ChargeTotal) : 0f;
        public double Speed { get; private set; }
        public float Cooldown { get; private set; }   // s ate poder dobrar de novo
        public double Traveled { get; private set; }  // m percorridos nesta dobra

        public void TickCooldown(float dt) => Cooldown = Mathf.Max(0f, Cooldown - dt);
        public void ClearCooldown() => Cooldown = 0f;

        // A dobra so ativa com alvo (selecionado com T ou proximo ponto da rota).
        public bool TryStartCharge(bool massLocked, bool hasTarget, out WarpFailReason reason)
        {
            reason = State != WarpState.Idle ? WarpFailReason.AlreadyActive
                : Cooldown > 0f ? WarpFailReason.Cooldown
                : !hasTarget ? WarpFailReason.NoTarget
                : massLocked ? WarpFailReason.MassLocked
                : WarpFailReason.None;
            if (reason != WarpFailReason.None) return false;
            Traveled = 0;
            State = WarpState.Charging;
            elapsed = 0f;
            addedDelay = 0f;
            return true;
        }

        public bool TryStartAlign(bool massLocked, bool hasTarget, out WarpFailReason reason)
        {
            reason = State != WarpState.Idle ? WarpFailReason.AlreadyActive
                : Cooldown > 0f ? WarpFailReason.Cooldown
                : !hasTarget ? WarpFailReason.NoTarget
                : massLocked ? WarpFailReason.MassLocked
                : WarpFailReason.None;
            if (reason != WarpFailReason.None) return false;
            Traveled = 0;
            Guided = true;
            State = WarpState.Aligning;
            AlignProgress = 0f;
            elapsed = 0f;
            addedDelay = 0f;
            return true;
        }

        // Enche com a mira no cone; fora dele (ou em bloqueio de massa) esvazia. Cheia: passa para a carga.
        public void TickAlign(float dt, bool aligned)
        {
            if (State != WarpState.Aligning) return;
            AlignProgress = aligned
                ? Mathf.Min(1f, AlignProgress + dt / Mathf.Max(0.01f, s.alignTime))
                : Mathf.Max(0f, AlignProgress - dt / Mathf.Max(0.01f, s.alignDrainTime));
            if (AlignProgress >= 1f)
            {
                State = WarpState.Charging;
                elapsed = 0f;
            }
        }

        // Velocidade da viagem guiada: rampa de saida, cruzeiro que depende do tamanho da viagem e freio
        // proporcional ao que falta (pathLength = caminho inteiro; remaining = o que falta ate o ponto de saida).
        public double TickGuided(float dt, double pathLength, double remaining)
        {
            if (State != WarpState.Active || !Guided) return 0;
            if (remaining <= 1)
            {
                State = WarpState.Exiting;
                Speed = 0;
                return 0;
            }
            double cruise = GuidedCruiseSpeed(pathLength);
            double ramp = cruise / s.guidedRampSeconds * dt;
            double v = Math.Min(cruise, Speed + ramp);
            v = Math.Min(v, s.guidedBrakeK * remaining + 50);
            Speed = Math.Max(v, 0);
            Traveled += Speed * dt;
            return Speed;
        }

        public double GuidedCruiseSpeed(double pathLength) =>
            Math.Clamp(pathLength / Math.Max(1, s.guidedCruiseSeconds), s.guidedMinSpeed, s.guidedMaxSpeed);

        public void OnDamage()
        {
            if (State == WarpState.Charging)
                addedDelay = Mathf.Min(addedDelay + s.damageDelay, s.maxDamageDelay);
        }

        // Peso do giro em dobra: nivel 1 = 40%, 2 = 24%, 3 = 12% do normal (fora da dobra = 100%).
        public static float SteeringFactor(int level) => level switch { 1 => 0.4f, 2 => 0.24f, 3 => 0.12f, _ => 1f };

        public void ShiftUp() { if (State == WarpState.Active) Level = Math.Min(Level + 1, MaxLevel); }
        public void ShiftDown() { if (State == WarpState.Active) Level = Math.Max(Level - 1, 1); }

        public void Cancel()
        {
            State = WarpState.Idle;
            Speed = 0;
            Level = 1;
            Guided = false;
            AlignProgress = 0f;
        }

        // Fim da dobra: liga a recarga se a nave chegou a se mover em dobra.
        public void Complete()
        {
            if (Traveled > 0) Cooldown = (float)WarpCooldown.For(Traveled);
            Traveled = 0;
            Cancel();
        }

        // Retorna a velocidade de dobra (m/s); 0 fora do estado Active.
        // distToTarget = infinito quando nao ha alvo.
        public double Tick(float dt, double distToNearestBody, double distToTarget, bool headingToTarget)
        {
            switch (State)
            {
                case WarpState.Aligning:
                    Speed = 0;
                    break;
                case WarpState.Charging:
                    elapsed += dt;
                    if (elapsed >= ChargeTotal) State = WarpState.Active;
                    Speed = 0;
                    break;
                case WarpState.Active when Guided:
                    break; // velocidade vem de TickGuided
                case WarpState.Active:
                    // So sai sozinha quando esta indo na direcao do alvo (a doca recem-deixada nao conta).
                    if (headingToTarget && distToTarget < s.exitDistance)
                    {
                        State = WarpState.Exiting;
                        Speed = 0;
                        break;
                    }
                    // Troca de nivel acelera/desacelera em rampa; freios de alvo e de corpo valem na hora.
                    double ramp = s.levelSpeeds[MaxLevel - 1] / s.rampSeconds * dt;
                    double v = Speed + Math.Clamp(LevelSpeed - Speed, -ramp, ramp);
                    if (headingToTarget) v = Math.Min(v, s.brakeK * distToTarget);
                    v = Math.Min(v, s.bodyK * distToNearestBody);
                    Speed = Math.Max(v, 0);
                    Traveled += Speed * dt;
                    break;
                default:
                    Speed = 0;
                    break;
            }
            return Speed;
        }
    }
}

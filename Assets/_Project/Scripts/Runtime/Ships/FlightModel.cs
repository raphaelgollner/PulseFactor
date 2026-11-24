using UnityEngine;

namespace PulseFactor
{
    // Aceleracao e frenagem em 3 niveis automaticos (decisao do autor, 2026-10-31):
    // segurando: 0-3 s 40%, 3-6 s 70%, depois 100% da aceleracao;
    // soltando: 0-3 s 120% (freia bem), 3-6 s 60%, depois 25% (ajuste fino).
    // 2026-11-24 (autor: "aumente consideravelmente a desaceleracao"): soltando freia 220% / 130% / 60%.
    public static class ThrustStages
    {
        public const float StageSeconds = 3f;
        static readonly float[] accel = { 0.4f, 0.7f, 1f };
        static readonly float[] brake = { 2.2f, 1.3f, 0.6f };

        static int Stage(float t) => t < StageSeconds ? 0 : t < StageSeconds * 2f ? 1 : 2;
        public static float Accel(float heldSeconds) => accel[Stage(heldSeconds)];
        public static float Brake(float releasedSeconds) => brake[Stage(releasedSeconds)];
    }

    // Voo estilo Everspace: a nave persegue a mira; acelera e freia em niveis (ThrustStages).
    // Carga reduz so a velocidade maxima.
    public class FlightModel
    {
        // Tempo segurando/soltando cada eixo (frente, lateral, vertical).
        Vector3 held, released;
        readonly ShipClassDef def;

        public FlightModel(ShipClassDef def) { this.def = def; }

        public bool CruiseActive { get; private set; }

        // Parada total (X): freia todos os eixos ate parar; qualquer comando de voo cancela.
        public bool Stopping { get; private set; }
        public const float FullStopBrake = 3f;   // x aceleracao
        public const float ReverseBrake = 2.6f;  // S com a nave indo para frente: freio forte (x aceleracao)

        // Multiplicador da velocidade maxima (Boost 1,5; Sobrecarga de Motor 2,0).
        public float SpeedMultiplier { get; set; } = 1f;

        // Boost (Shift): sem teto de velocidade enquanto houver barra; empurra para frente com 1,5x a aceleracao.
        public bool Boosting { get; set; }
        public const float BoostThrust = 1.5f;

        // Peso do giro (1 = normal; em dobra cai por nivel): reduz giro maximo e resposta angular.
        public float SteeringScale { get; set; } = 1f;
        public float CruiseTarget { get; private set; }

        // Fracao da velocidade maxima permitida em re.
        const float ReverseFraction = 0.25f;

        public float EffectiveMaxSpeed(float loadFraction) =>
            def.maxSpeed * (1f - def.fullCargoSpeedPenalty * Mathf.Clamp01(loadFraction)) * SpeedMultiplier;

        public Vector3 StepVelocity(Vector3 velocity, Quaternion rotation, FlightInput input, float loadFraction, float dt)
        {
            float maxSpeed = EffectiveMaxSpeed(loadFraction);
            float accel = def.acceleration;
            Track(input, dt); // os tempos ja incluem este passo: o nivel usa o meio do passo (t - dt/2)
            float thrust = accel * ThrustStages.Accel(held.z - dt * 0.5f);
            float release = accel * ThrustStages.Brake(released.z - dt * 0.5f);

            // Velocidade no referencial da nave.
            Vector3 local = Quaternion.Inverse(rotation) * velocity;

            // Teto deste passo: sem teto no Boost; acima do maximo (fim do Boost) desce aos poucos.
            float incoming = velocity.magnitude;
            float limit = Boosting ? float.PositiveInfinity
                : incoming > maxSpeed ? Mathf.Max(maxSpeed, incoming - accel * dt) : maxSpeed;

            if (input.fullStop)
            {
                Stopping = true;
                CruiseActive = false;
            }
            bool anyInput = Mathf.Abs(input.throttle) > 0.001f || input.strafe.sqrMagnitude > 1e-6f || Boosting;
            if (Stopping && (anyInput || input.cruiseToggle)) Stopping = false;
            if (Stopping)
            {
                local = Vector3.MoveTowards(local, Vector3.zero, accel * FullStopBrake * dt);
                if (local.sqrMagnitude < 0.25f) { local = Vector3.zero; Stopping = false; }
                return rotation * local;
            }

            if (input.cruiseToggle)
            {
                CruiseActive = !CruiseActive;
                if (CruiseActive) CruiseTarget = Mathf.Clamp(local.z, 0f, maxSpeed);
            }

            if (Boosting)
            {
                local.z += accel * BoostThrust * dt;
                if (CruiseActive) CruiseTarget = Mathf.Max(CruiseTarget, local.z); // o cruzeiro sobe junto
            }
            else if (CruiseActive)
            {
                CruiseTarget = Mathf.Clamp(CruiseTarget + input.throttle * def.cruiseAdjustRate * dt, 0f, maxSpeed);
                local.z = Mathf.MoveTowards(local.z, CruiseTarget, accel * dt);
            }
            else if (input.throttle < -0.001f && local.z > 0f)
            {
                // S indo para frente: freio forte ate parar (depois vira re normal).
                local.z = Mathf.MoveTowards(local.z, 0f, accel * ReverseBrake * -input.throttle * dt);
            }
            else if (Mathf.Abs(input.throttle) > 0.001f)
            {
                local.z += input.throttle * thrust * dt;
                local.z = Mathf.Clamp(local.z, -maxSpeed * ReverseFraction, Mathf.Max(maxSpeed, Mathf.Min(local.z, limit)));
            }
            else
            {
                local.z = Mathf.MoveTowards(local.z, 0f, release * dt);
            }

            // Strafe: os mesmos niveis, mas com teto baixo (ajuste fino de posicao).
            float strafeAccel = accel * def.strafeAccelFactor;
            float strafeMax = maxSpeed * def.strafeMaxFactor;
            local.x = Axis(local.x, input.strafe.x, strafeAccel * ThrustStages.Accel(held.x - dt * 0.5f),
                accel * ThrustStages.Brake(released.x - dt * 0.5f), strafeMax, dt);
            local.y = Axis(local.y, input.strafe.y, strafeAccel * ThrustStages.Accel(held.y - dt * 0.5f),
                accel * ThrustStages.Brake(released.y - dt * 0.5f), strafeMax, dt);

            Vector3 result = rotation * local;
            return float.IsPositiveInfinity(limit) ? result : Vector3.ClampMagnitude(result, limit);
        }

        void Track(FlightInput input, float dt)
        {
            held.z = Mathf.Abs(input.throttle) > 0.001f ? held.z + dt : 0f;
            released.z = Mathf.Abs(input.throttle) > 0.001f ? 0f : released.z + dt;
            held.x = Mathf.Abs(input.strafe.x) > 0.001f ? held.x + dt : 0f;
            released.x = Mathf.Abs(input.strafe.x) > 0.001f ? 0f : released.x + dt;
            held.y = Mathf.Abs(input.strafe.y) > 0.001f ? held.y + dt : 0f;
            released.y = Mathf.Abs(input.strafe.y) > 0.001f ? 0f : released.y + dt;
        }

        // Lateral/vertical: acelera ate o limite de strafe; acima dele (ex.: depois de uma curva) so desacelera.
        static float Axis(float speed, float input, float accel, float release, float max, float dt)
        {
            if (Mathf.Abs(input) <= 0.001f || Mathf.Abs(speed) > max)
                return Mathf.MoveTowards(speed, 0f, release * dt);
            return Mathf.Clamp(speed + input * accel * dt, -max, max);
        }

        // Velocidade angular local (graus/s): x = pitch, y = yaw, z = roll.
        public Vector3 AngularVelocity { get; private set; }

        // Giro proporcional ao erro da mira (satura em steerAngle) com aceleracao angular: a nave tem peso.
        public Quaternion StepRotation(Quaternion rotation, FlightInput input, float dt)
        {
            float rate = def.turnRateDeg * SteeringScale;
            Vector2 steer = Vector2.zero;
            if (input.aimDirection.sqrMagnitude > 1e-6f)
            {
                var local = Quaternion.Inverse(rotation) * input.aimDirection.normalized;
                float yawErr = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                float pitchErr = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                if (local.z < 0f && Mathf.Abs(local.x) < 1e-3f) yawErr = 180f; // mira exatamente atras
                steer = new Vector2(
                    Mathf.Clamp(yawErr / def.steerAngleDeg, -1f, 1f),
                    Mathf.Clamp(pitchErr / def.steerAngleDeg, -1f, 1f));
            }

            var target = new Vector3(steer.y * rate, steer.x * rate, -Mathf.Clamp(input.roll, -1f, 1f) * rate);
            float accel = rate * def.angularResponse * SteeringScale * dt;
            var w = AngularVelocity;
            w = new Vector3(
                Mathf.MoveTowards(w.x, target.x, accel),
                Mathf.MoveTowards(w.y, target.y, accel),
                Mathf.MoveTowards(w.z, target.z, accel));
            AngularVelocity = w;
            return rotation * Quaternion.Euler(w * dt);
        }
    }
}

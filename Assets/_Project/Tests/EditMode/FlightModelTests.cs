using NUnit.Framework;
using UnityEngine;
using static PulseFactor.Tests.TestDefs;

namespace PulseFactor.Tests
{
    public class FlightModelTests
    {
        const float Dt = 0.02f;

        static Vector3 Run(FlightModel m, Vector3 v, FlightInput input, float load, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < steps; i++) v = m.StepVelocity(v, Quaternion.identity, input, load, Dt);
            return v;
        }

        static FlightInput Throttle(float t) => new FlightInput { throttle = t, aimDirection = Vector3.forward };

        [Test]
        public void Full_cargo_reduces_max_speed_by_15_percent()
        {
            var m = new FlightModel(Cargo());
            Assert.AreEqual(110.5f, m.EffectiveMaxSpeed(1f), 0.01f);
            Assert.AreEqual(130f, m.EffectiveMaxSpeed(0f), 0.01f);
        }

        [Test]
        public void Cargo_does_not_change_acceleration()
        {
            var m = new FlightModel(Cargo());
            var empty = Run(m, Vector3.zero, Throttle(1), 0f, 1f);
            var full = Run(m, Vector3.zero, Throttle(1), 1f, 1f);
            Assert.AreEqual(15f * 0.4f, empty.z, 0.01f, "1o nivel de aceleracao");
            Assert.AreEqual(15f * 0.4f, full.z, 0.01f);
        }

        [Test]
        public void Speed_never_exceeds_effective_max()
        {
            var m = new FlightModel(Cargo());
            var v = Run(m, Vector3.zero, Throttle(1), 1f, 60f);
            Assert.LessOrEqual(v.magnitude, 110.5f + 0.01f);
        }

        // Aceleracao em 3 niveis: 0-3 s 40%, 3-6 s 70%, depois 100%.
        [Test]
        public void Acceleration_ramps_up_in_three_steps()
        {
            var m = new FlightModel(Scout());
            var v = Run(m, Vector3.zero, Throttle(1), 0f, 3f);
            Assert.AreEqual(40f * 0.4f * 3f, v.z, 0.1f);
            v = Run(m, v, Throttle(1), 0f, 3f);
            Assert.AreEqual(48f + 40f * 0.7f * 3f, v.z, 0.1f);
            v = Run(m, v, Throttle(1), 0f, 1f);
            Assert.AreEqual(132f + 40f, v.z, 0.1f);
        }

        // Soltou: freia forte nos primeiros 3 s (220%), depois 130% ate 6 s e 60% para ajuste fino (2026-11-24).
        [Test]
        public void Releasing_throttle_brakes_hard_first_then_gently()
        {
            var m = new FlightModel(Scout());
            var v = Run(m, new Vector3(0, 0, 400), Throttle(0), 0f, 3f);
            Assert.AreEqual(400f - 40f * 2.2f * 3f, v.z, 0.1f);
            v = Run(m, v, Throttle(0), 0f, 1f);
            Assert.AreEqual(136f - 40f * 1.3f, v.z, 0.1f);
            v = Run(m, new Vector3(0, 0, 30), Throttle(0), 0f, 6.5f);
            Assert.AreEqual(0f, v.z, 0.01f, "para por completo");
        }

        // S indo para frente freia forte (2,6x a aceleracao) ate parar.
        [Test]
        public void Pressing_s_while_moving_forward_brakes_hard()
        {
            var m = new FlightModel(Scout());
            var v = Run(m, new Vector3(0, 0, 200), Throttle(-1), 0f, 1f);
            Assert.AreEqual(200f - 40f * FlightModel.ReverseBrake, v.z, 0.1f);
        }

        // X: parada total em todos os eixos; qualquer comando cancela.
        [Test]
        public void Full_stop_brakes_every_axis_until_still()
        {
            var m = new FlightModel(Scout());
            var v = m.StepVelocity(new Vector3(20, 10, 150), Quaternion.identity, new FlightInput { fullStop = true, aimDirection = Vector3.forward }, 0f, Dt);
            Assert.IsTrue(m.Stopping);
            v = Run(m, v, Throttle(0), 0f, 2f);
            Assert.AreEqual(0f, v.magnitude, 0.01f);
            Assert.IsFalse(m.Stopping);
        }

        [Test]
        public void Pressing_again_restarts_the_ramp()
        {
            var m = new FlightModel(Scout());
            var v = Run(m, Vector3.zero, Throttle(1), 0f, 7f);
            v = Run(m, v, Throttle(0), 0f, 0.5f);
            float before = v.z;
            v = Run(m, v, Throttle(1), 0f, 1f);
            Assert.AreEqual(before + 40f * 0.4f, v.z, 0.1f);
        }

        [Test]
        public void Cruise_holds_target_speed()
        {
            var m = new FlightModel(Scout());
            var v = new Vector3(0, 0, 100);
            v = m.StepVelocity(v, Quaternion.identity, new FlightInput { cruiseToggle = true, aimDirection = Vector3.forward }, 0f, Dt);
            Assert.IsTrue(m.CruiseActive);
            v = Run(m, v, Throttle(0), 0f, 10f);
            Assert.AreEqual(100f, v.z, 0.5f);
            Run(m, v, Throttle(1), 0f, 1f);
            Assert.AreEqual(160f, m.CruiseTarget, 0.5f);
        }

        // Mira "presa" a nave (como o reticulo do jogador): erro constante em relacao ao nariz.
        static Quaternion Steer(FlightModel m, Quaternion r, float yawDeg, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                var aim = r * Quaternion.Euler(0, yawDeg, 0) * Vector3.forward;
                r = m.StepRotation(r, new FlightInput { aimDirection = aim }, Dt);
            }
            return r;
        }

        [Test]
        public void Boost_has_no_speed_cap_and_pushes_forward()
        {
            var m = new FlightModel(Scout()) { Boosting = true };
            var v = Run(m, new Vector3(0, 0, 200), new FlightInput { aimDirection = Vector3.forward }, 0f, 10f);
            Assert.Greater(v.z, 220f + 300f, "sem teto: 10 s a 1,5x da aceleracao");
        }

        [Test]
        public void After_boost_speed_decays_gradually_to_max()
        {
            var m = new FlightModel(Scout());
            var v = m.StepVelocity(new Vector3(0, 0, 400), Quaternion.identity, Throttle(1), 0f, Dt);
            Assert.AreEqual(400f - 40f * Dt, v.z, 0.01f, "desacelera, nao trava no maximo de uma vez");
            v = Run(m, v, Throttle(1), 0f, 10f);
            Assert.AreEqual(220f, v.magnitude, 0.01f);
        }

        [Test]
        public void Cruise_target_rises_with_boost_and_returns_after()
        {
            var m = new FlightModel(Scout());
            var v = m.StepVelocity(new Vector3(0, 0, 200), Quaternion.identity, new FlightInput { cruiseToggle = true, aimDirection = Vector3.forward }, 0f, Dt);
            m.Boosting = true;
            v = Run(m, v, Throttle(0), 0f, 5f);
            Assert.Greater(m.CruiseTarget, 220f);
            m.Boosting = false;
            Run(m, v, Throttle(0), 0f, 0.1f);
            Assert.LessOrEqual(m.CruiseTarget, 220f);
        }

        [Test]
        public void Speed_multiplier_raises_max_speed()
        {
            var m = new FlightModel(Scout()) { SpeedMultiplier = 1.5f };
            Assert.AreEqual(330f, m.EffectiveMaxSpeed(0f), 0.01f);
            var v = Run(m, Vector3.zero, Throttle(1), 0f, 30f);
            Assert.AreEqual(330f, v.magnitude, 0.5f);
        }

        [Test]
        public void Steering_scale_makes_ship_heavier()
        {
            var m = new FlightModel(Scout()) { SteeringScale = 0.15f };
            Steer(m, Quaternion.identity, 90f, 3f);
            Assert.AreEqual(90f * 0.15f, m.AngularVelocity.y, 0.05f);
            var fresh = new FlightModel(Scout()) { SteeringScale = 0.15f };
            Steer(fresh, Quaternion.identity, 90f, Dt);
            Assert.AreEqual(90f * 0.15f * 4f * 0.15f * Dt, fresh.AngularVelocity.y, 0.01f, "resposta angular tambem fica mais lenta");
        }

        [Test]
        public void Turn_rate_ramps_up_instead_of_jumping()
        {
            var m = new FlightModel(Scout());
            Steer(m, Quaternion.identity, 90f, Dt);
            Assert.AreEqual(90f * 4f * Dt, m.AngularVelocity.y, 0.01f);
        }

        [Test]
        public void Large_error_saturates_at_turn_rate()
        {
            var m = new FlightModel(Scout());
            Steer(m, Quaternion.identity, 90f, 0.5f);
            Assert.AreEqual(90f, m.AngularVelocity.y, 0.01f);
        }

        [Test]
        public void Small_error_turns_proportionally()
        {
            var m = new FlightModel(Scout());
            Steer(m, Quaternion.identity, 5f, 0.5f);
            Assert.AreEqual(90f * 5f / 25f, m.AngularVelocity.y, 0.1f);
        }

        [Test]
        public void Centering_the_aim_stops_the_turn_smoothly()
        {
            var m = new FlightModel(Scout());
            var r = Steer(m, Quaternion.identity, 90f, 0.5f);
            Steer(m, r, 0f, 0.1f);
            Assert.Greater(m.AngularVelocity.y, 0f, "ainda desacelerando");
            Steer(m, r, 0f, 0.3f);
            Assert.AreEqual(0f, m.AngularVelocity.y, 0.01f);
        }

        [Test]
        public void Turning_right_rotates_toward_right()
        {
            var m = new FlightModel(Scout());
            var r = Steer(m, Quaternion.identity, 90f, 0.5f);
            Assert.Greater((r * Vector3.forward).x, 0.1f);
        }

        [Test]
        public void Roll_input_rolls_around_forward()
        {
            var m = new FlightModel(Scout());
            var r = Quaternion.identity;
            for (int i = 0; i < 25; i++) r = m.StepRotation(r, new FlightInput { roll = 1, aimDirection = r * Vector3.forward }, Dt);
            Assert.Less(m.AngularVelocity.z, 0f);
            Assert.AreEqual(1f, Vector3.Dot(r * Vector3.forward, Vector3.forward), 0.01f);
        }

        [Test]
        public void Strafe_accelerates_sideways()
        {
            var m = new FlightModel(Scout());
            var v = Run(m, Vector3.zero, new FlightInput { strafe = new Vector2(1, 0), aimDirection = Vector3.forward }, 0f, 1f);
            Assert.AreEqual(40f * 0.33f * 0.4f, v.x, 0.01f, "strafe 10% mais forte, com o 1o nivel");
        }

        [Test]
        public void Strafe_speed_is_capped_low_for_fine_adjustments()
        {
            var m = new FlightModel(Scout());
            var v = Run(m, Vector3.zero, new FlightInput { strafe = new Vector2(0, 1), aimDirection = Vector3.forward }, 0f, 30f);
            Assert.AreEqual(220f * 0.165f, v.y, 0.01f);
        }

        [Test]
        public void Strafe_cap_does_not_kill_forward_speed()
        {
            var m = new FlightModel(Scout());
            var v = Run(m, new Vector3(0, 0, 200), new FlightInput { throttle = 1, strafe = new Vector2(1, 0), aimDirection = Vector3.forward }, 0f, 2f);
            Assert.AreEqual(220f, v.magnitude, 0.5f);
            Assert.LessOrEqual(v.x, 220f * 0.165f + 0.01f);
        }
    }
}

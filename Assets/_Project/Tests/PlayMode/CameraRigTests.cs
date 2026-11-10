using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PulseFactor.Tests
{
    public class CameraRigTests
    {
        GameObject ship;
        CameraRig rig;

        [SetUp]
        public void SetUp()
        {
            ship = ShipAssembler.Build(PlayModeFixtures.Blueprint(ShipClass.Scout), null);
            rig = new GameObject("rig").AddComponent<Camera>().gameObject.AddComponent<CameraRig>();
            rig.Attach(ship);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(ship);
            Object.Destroy(rig.gameObject);
        }

        [UnityTest]
        public IEnumerator Toggle_switches_between_cockpit_and_third_person()
        {
            rig.SetMode(CameraRig.Mode.Cockpit);
            yield return null;
            rig.Toggle();
            Assert.AreEqual(CameraRig.Mode.ThirdPerson, rig.CurrentMode);
            rig.Toggle();
            Assert.AreEqual(CameraRig.Mode.Cockpit, rig.CurrentMode);
        }

        [UnityTest]
        public IEnumerator Cockpit_mode_hides_exterior_cockpit_layer()
        {
            int layer = LayerMask.NameToLayer("ShipExteriorCockpit");
            Assert.GreaterOrEqual(layer, 0, "layer ShipExteriorCockpit precisa existir");
            rig.SetMode(CameraRig.Mode.Cockpit);
            yield return null;
            var cam = rig.GetComponent<Camera>();
            Assert.AreEqual(0, cam.cullingMask & (1 << layer));
            rig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return null;
            Assert.AreNotEqual(0, cam.cullingMask & (1 << layer));
        }

        [UnityTest]
        public IEnumerator Cockpit_camera_sits_at_eye_point()
        {
            rig.SetMode(CameraRig.Mode.Cockpit);
            yield return null;
            var eye = ship.GetComponent<AssembledShip>().EyePoint;
            Assert.Less(Vector3.Distance(eye.position, rig.transform.position), 0.01f);
        }

        [UnityTest]
        public IEnumerator Cockpit_mode_hides_glass_of_the_attached_ship_only()
        {
            var assembled = ship.GetComponent<AssembledShip>();
            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad).GetComponent<Renderer>();
            glass.transform.SetParent(ship.transform, false);
            assembled.AddGlass(glass);

            var other = ShipAssembler.Build(PlayModeFixtures.Blueprint(ShipClass.Scout), null).GetComponent<AssembledShip>();
            var otherGlass = GameObject.CreatePrimitive(PrimitiveType.Quad).GetComponent<Renderer>();
            otherGlass.transform.SetParent(other.transform, false);
            other.AddGlass(otherGlass);

            rig.SetMode(CameraRig.Mode.Cockpit);
            yield return null;
            Assert.IsFalse(glass.enabled);
            Assert.IsTrue(otherGlass.enabled);

            // Remontada no estaleiro com a camera no cockpit: o vidro novo ja nasce escondido.
            var rebuilt = GameObject.CreatePrimitive(PrimitiveType.Quad).GetComponent<Renderer>();
            rebuilt.transform.SetParent(ship.transform, false);
            assembled.AddGlass(rebuilt);
            Assert.IsFalse(rebuilt.enabled);

            // Trocou de nave: a anterior volta a mostrar o vidro.
            rig.Attach(other.gameObject);
            Assert.IsTrue(glass.enabled);
            Assert.IsFalse(otherGlass.enabled);

            rig.SetMode(CameraRig.Mode.ThirdPerson);
            yield return null;
            Assert.IsTrue(otherGlass.enabled);
            Object.Destroy(other.gameObject);
        }
    }
}

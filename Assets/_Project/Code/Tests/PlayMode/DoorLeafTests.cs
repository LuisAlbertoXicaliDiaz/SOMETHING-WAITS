using System.Collections;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Usuario, 2027-01-01: una criatura abre la puerta contigo detrás, la hoja te empuja contra la pared y tu cuerpo no deja ni abrirla ni cerrarla.
    /// </summary>
    public class DoorLeafTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator WhoStandsBehindALeafIsNeitherPushedNorTrapped()
        {
            yield return WaitGrounded();
            var door = Find<NetworkDoor>("Puerta_B-E");
            Assert.IsTrue(door.IsHingedDoor);
            // Donde va a acabar la hoja: a media hoja de la bisagra, en el barrido.
            Vector3 along = Quaternion.AngleAxis(door.SwingAngle * 0.82f, door.transform.up) * door.transform.right;
            Vector3 behind = door.Hinge.position + along * (door.DoorSize.x * 0.55f);
            behind.y = door.transform.position.y + 0.05f;
            yield return TeleportLocal(behind);
            yield return WaitGrounded();
            Vector3 stood = player.transform.position;

            door.ServerSetOpen(true); // como la abre la criatura
            float worst = 0f;
            for (float end = Time.time + 2f; Time.time < end;)
            {
                worst = Mathf.Max(worst, Flat(player.transform.position - stood));
                yield return null;
            }
            Assert.IsTrue(door.IsFullyOpen, "La hoja termina de abrirse aunque haya alguien detrás");
            Assert.Less(worst, 0.25f, "La hoja no arrastra a quien está detrás");
            Assert.IsFalse(door.IsDoorwayOccupied(), "Quien está detrás de la hoja no ocupa el hueco");
            Assert.AreEqual(InteractionResult.Ok, door.ServerTryInteract(LocalClientId), "Desde detrás se puede cerrar");
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(door.IsOpen);

            // Y vuelve a ser sólida: con la puerta cerrada no se atraviesa.
            var body = player.GetComponent<CharacterController>();
            foreach (var leaf in door.Hinge.GetComponentsInChildren<Collider>()) Assert.IsFalse(Physics.GetIgnoreCollision(body, leaf), "La hoja vuelve a ser sólida al separarse");

            static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        }
    }
}

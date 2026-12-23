using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Players;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>El espejo de la sala de aparición: foto de lo que ve el jugador (BuildLogs/Captures/espejo_*.png) y que no deje nada cambiado.</summary>
    public class FullBodyMirrorTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        [UnityTest]
        public IEnumerator ThePlayerSeesTheirWholeBody()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            var mirror = Object.FindAnyObjectByType<FullBodyMirror>();
            Assert.IsNotNull(mirror, "Falta el espejo en la escena");
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var input = player.GetComponent<PlayerInputReader>();
            var motor = player.GetComponent<PlayerMotor>();
            var hands = player.GetComponent<HandRig>();
            var torch = player.GetComponent<PlayerFlashlight>();
            torch.ServerSetEquipped(true);
            if (!torch.IsOn) torch.ServerUse();
            Vector3 front = mirror.transform.forward, side = mirror.transform.right, foot = mirror.transform.position;
            foreach (var (name, look, at) in new[] { ("lado", PlayerLook.Tecnico, foot + front * 1.9f + side * 0.5f), ("cerca", PlayerLook.Comunicador, foot + front * 1.5f), ("frente", PlayerLook.Medico, foot + front * 1.4f), ("pegado", PlayerLook.Medico, foot + front * 0.75f), ("encima", PlayerLook.Medico, foot + front * 0.5f) }.Select(x => (x.Item1, x.Item2, new Vector3(x.Item3.x, 0.05f, x.Item3.z))))
            {
                player.GetComponent<PlayerAppearance>().ServerSetLook(look);
                if (name == "encima") // pegado al cristal y con lo más largo que se puede llevar
                {
                    var bag = player.GetComponent<SomethingWaits.Inventory.PlayerInventory>();
                    bag.Select(bag.ServerTryAdd(Enumerable.Range(1, bag.Catalog.Count).First(i => bag.Catalog.Get(i).Kind == SomethingWaits.Inventory.ItemKind.DartGun)));
                }
                motor.TeleportOwner(at);
                // Gira como un jugador, con la entrada de siempre, hasta mirar al espejo.
                for (int i = 0; i < 400; i++)
                {
                    if (i < 60 && Vector3.Distance(player.transform.position, at) > 0.3f) motor.TeleportOwner(at); // al aparecer, el host aún puede recolocarlo
                    Vector3 to = own.transform.InverseTransformDirection(mirror.transform.position + Vector3.up * (name is "pegado" or "encima" ? own.transform.position.y - mirror.transform.position.y - 0.05f : -0.15f) - own.transform.position);
                    float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, up = Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                    // Y se acerca andando, si hace falta, hasta la distancia pedida.
                    Vector3 gap = mirror.transform.position - player.transform.position;
                    gap.y = 0f;
                    bool far = i > 60 && gap.magnitude > Vector3.Distance(new Vector3(at.x, foot.y, at.z), foot) + 0.1f;
                    input.Simulated = new PlayerInputFrame { Look = new Vector2(yaw, up) * (0.4f / motor.LookSensitivity), Move = far ? Vector2.up : Vector2.zero };
                    yield return null;
                }
                input.Simulated = default(PlayerInputFrame);
                yield return null; // sin WaitForEndOfFrame: en segundo plano no llega nunca
                Assert.Less(Vector3.Angle(own.transform.forward, mirror.transform.position + Vector3.up * (name is "pegado" or "encima" ? own.transform.position.y - mirror.transform.position.y - 0.05f : -0.15f) - own.transform.position), 4f, "Mira al espejo");
                // La mano del cuerpo va bajo la vista propia, y el espejo no deja movida ni la linterna ni la luz.
                Vector3 light = own.transform.InverseTransformPoint(torch.Beam.transform.position);
                if (name != "encima") Assert.Less(Vector3.Distance(light, new Vector3(0.22f, -0.23f, 0.61f)), 0.12f, "La luz propia sigue donde estaba");
                Assert.Less(hands.BodyGrip.y, own.transform.position.y - 0.38f, "En el espejo la lleva más baja");
                var wrist = player.GetComponent<CharacterAnimator>().Bone(CharacterBone.RightHand).position;
                Assert.Less(Vector3.Distance(wrist, hands.BodyTorch), 0.12f, "La mano del cuerpo coge la linterna");
                own.targetTexture = target;
                own.Render();
                own.targetTexture = null;
                RenderTexture.active = target;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;
                Directory.CreateDirectory("BuildLogs/Captures");
                File.WriteAllBytes($"BuildLogs/Captures/espejo_{name}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
                // Lo rígido que lleva encima no puede ir en la copia que Unity actualiza una vez por fotograma: el espejo dibuja antes.
                Assert.IsTrue(player.GetComponentsInChildren<MeshRenderer>().All(r => r.HasPropertyBlock()), "El espejo enseñaría la linterna y el brazo donde los ve su dueño");
                Assert.IsTrue(player.GetComponentsInChildren<SkinnedMeshRenderer>().All(r => !r.enabled), "El cuerpo propio queda oculto fuera del espejo");
                Assert.IsFalse(Camera.allCameras.Any(c => c.transform.IsChildOf(mirror.transform)), "La cámara del espejo nunca está activa");
            }
        }
    }
}

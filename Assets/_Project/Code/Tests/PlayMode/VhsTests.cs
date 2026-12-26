using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Las cintas VHS del bosque: se cogen, se meten en el televisor de la estación y se ven.</summary>
    public sealed class VhsTests : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Scenes/Forest_01.unity";
        protected override bool ScatterEnabled => true;

        private static VhsPlayer Tv => Object.FindAnyObjectByType<VhsPlayer>();
        private static NetworkPickup Tape(string name) => Object.FindObjectsByType<NetworkPickup>().First(p => p.name == "Objeto_" + name);

        private IEnumerator StandBy(Component thing, float reach = 2f)
        {
            Assert.IsTrue(NavMesh.SamplePosition(thing.transform.position + thing.transform.rotation * Vector3.back * 0.9f, out var stand, reach, NavMesh.AllAreas), "Se llega a " + thing.name);
            yield return TeleportLocal(stand.position + Vector3.up * 0.05f);
        }

        [UnityTest]
        public IEnumerator BothTapesCanBeFoundInsertedAndReplayed()
        {
            yield return WaitGrounded();
            var tv = Tv;
            var bag = player.GetComponent<PlayerInventory>();
            Assert.AreEqual(2, tv.TapeCount);
            yield return StandBy(tv);
            StringAssert.Contains("Falta", tv.GetPrompt());
            Assert.AreEqual(InteractionResult.Locked, tv.ServerTryInteract(LocalClientId), "Sin cinta no hace nada");

            foreach (var (name, title, index) in new[] { ("CintaBienvenida", "Bienvenida", 0), ("CintaCierre", "Noche del cierre", 1) })
            {
                var tape = Tape(name);
                yield return StandBy(tape, 2.4f);
                StringAssert.Contains(title, tape.GetPrompt());
                Assert.AreEqual(InteractionResult.Ok, tape.ServerTryInteract(LocalClientId), name);
                Assert.AreEqual(1, bag.CountOfKind(ItemKind.VideoTape));
                yield return StandBy(tv);
                yield return new WaitForSeconds(0.5f);
                StringAssert.Contains("Meter la cinta «" + title, tv.GetPrompt());
                Assert.AreEqual(InteractionResult.Ok, tv.ServerTryInteract(LocalClientId));
                Assert.AreEqual(0, bag.CountOfKind(ItemKind.VideoTape), "La cinta se queda en el aparato");
                Assert.AreEqual(index, tv.Playing);
            }
            yield return new WaitForSeconds(0.5f);
            // Mientras corre: a pantalla completa por donde va, sin gastar nada.
            Assert.AreEqual("Ver completa", tv.GetPrompt());
            Assert.AreEqual(InteractionResult.Ok, tv.ServerTryInteract(LocalClientId));
            Assert.AreSame(tv, VhsPlayer.FullScreen);
            Assert.AreEqual(1, tv.Playing);
            Assert.IsTrue(tv.CanRepeat(0) && tv.CanRepeat(1));
            VhsPlayer.CloseFullScreen();

            // Terminada, cada una se puede ver una sola vez más.
            foreach (int expected in new[] { 0, 1 })
            {
                tv.ServerFinishForTests();
                yield return new WaitForSeconds(1.2f);
                Assert.AreEqual(-1, tv.Playing);
                Assert.IsNull(VhsPlayer.FullScreen, "Al acabar se quita sola");
                StringAssert.Contains(tv.TitleOf(expected), tv.GetPrompt(), "Con las dos dentro, se turnan");
                Assert.AreEqual(InteractionResult.Ok, tv.ServerTryInteract(LocalClientId));
                Assert.AreEqual(expected, tv.Playing);
                Assert.AreSame(tv, VhsPlayer.FullScreen);
                Assert.IsFalse(tv.CanRepeat(expected));
            }
            // Alejarse la quita.
            yield return TeleportLocal(tv.transform.position + tv.transform.rotation * Vector3.back * 6f);
            yield return null;
            Assert.IsNull(VhsPlayer.FullScreen);
            yield return StandBy(tv);
            tv.ServerFinishForTests();
            yield return new WaitForSeconds(0.5f);
            StringAssert.Contains("gastada", tv.GetPrompt());
            Assert.AreEqual(InteractionResult.Locked, tv.ServerTryInteract(LocalClientId), "No hay tercera vez");
        }

        [UnityTest]
        public IEnumerator TheFilmIsSeenOnTheScreen()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Hace falta gráfica para descodificar vídeo.");
            yield return WaitGrounded();
            var tv = Tv;
            var bag = player.GetComponent<PlayerInventory>();
            yield return StandBy(tv);
            Assert.GreaterOrEqual(bag.ServerTryAdd(Tape("CintaBienvenida").ItemId), 0);
            Assert.AreEqual(InteractionResult.Ok, tv.ServerTryInteract(LocalClientId));
            for (float t = 0f; t < 12f && !(tv.IsShowing && tv.Elapsed > VhsPlayer.LoadSeconds + 7f); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(tv.IsShowing, "La película se está viendo");
            var pixels = Read((RenderTexture)tv.Frame);
            float mean = pixels.Average(p => p.grayscale), spread = pixels.Average(p => Mathf.Abs(p.grayscale - mean));
            Assert.Greater(spread, 0.05f, "Hay imagen, no un color liso");

            // Al alejarse deja de gastar; al volver, sigue por donde va.
            yield return TeleportLocal(new Vector3(0f, 0.05f, -30f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(tv.IsShowing);
            Assert.AreEqual(0, tv.Playing, "La cinta corre aunque nadie mire");
        }

        private static Color[] Read(RenderTexture rt)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            var p = tex.GetPixels();
            Object.Destroy(tex);
            return p;
        }

        /// <summary>Capturas para mirarlo.</summary>
        [UnityTest]
        public IEnumerator PhotosOfTheTapes()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Sin gráfica no hay fotos.");
            yield return WaitGrounded();
            var tv = Tv;
            Directory.CreateDirectory("BuildLogs/Captures");
            foreach (string n in new[] { "CintaBienvenida", "CintaCierre" })
            {
                Vector3 at = Tape(n).transform.position;
                Foto("vhs_" + n, at + new Vector3(0.15f, 0.75f, -0.85f), Quaternion.LookRotation(new Vector3(-0.15f, -0.72f, 0.85f)), 50f, true);
            }
            // En la mano, como la ve quien la lleva.
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var bag = player.GetComponent<PlayerInventory>();
            foreach (string n in new[] { "CintaBienvenida", "CintaCierre" })
            {
                int slot = bag.ServerTryAdd(Tape(n).ItemId);
                bag.Select(slot);
                yield return new WaitForSeconds(0.7f);
                Foto("vhs_mano_" + n, own.transform.position, own.transform.rotation, own.fieldOfView, true);
                Assert.IsTrue(bag.ServerTryConsume(Tape(n).ItemId));
            }
            yield return StandBy(tv);
            Vector3 eye = tv.transform.position + new Vector3(0.1f, 1.55f, -1.9f);
            Quaternion look = Quaternion.LookRotation(tv.transform.position + new Vector3(0f, 1.0f, 0f) - eye);
            Foto("vhs_tele_apagada", eye, look, 58f, true);
            player.GetComponent<PlayerInventory>().ServerTryAdd(Tape("CintaBienvenida").ItemId);
            tv.ServerTryInteract(LocalClientId);
            yield return new WaitForSeconds(0.45f);
            Foto("vhs_tele_entrando", eye + new Vector3(0f, -0.3f, 0.9f), Quaternion.LookRotation(new Vector3(-0.15f, -0.35f, 0.9f)), 50f, true);
            for (float t = 0f; t < 14f && !(tv.IsShowing && tv.Elapsed > 9f); t += Time.unscaledDeltaTime) yield return null;
            Foto("vhs_tele_viendo", eye, look, 58f, false);
            Foto("vhs_tele_puerta", tv.transform.position + new Vector3(0.9f, 1.6f, -5.6f), Quaternion.LookRotation(new Vector3(-0.9f, -0.45f, 5.6f)), 62f, false);
        }

        internal static void Foto(string name, Vector3 eye, Quaternion look, float fov, bool lamp, int w = 960, int h = 540)
        {
            var go = new GameObject("Camara_Prueba");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            go.transform.SetPositionAndRotation(eye, look);
            if (lamp)
            {
                var l = new GameObject("L").AddComponent<Light>();
                l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(0.3f, -0.1f, 0f);
                l.type = LightType.Spot; l.spotAngle = 70f; l.range = 14f; l.intensity = 30f; l.shadows = LightShadows.Soft;
            }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            System.IO.Directory.CreateDirectory("BuildLogs/Captures/explora");
            System.IO.File.WriteAllBytes("BuildLogs/Captures/explora/" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release(); Object.Destroy(rt); Object.DestroyImmediate(go);
        }
    }
}

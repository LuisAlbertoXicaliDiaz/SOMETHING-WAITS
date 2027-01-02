using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SomethingWaits.Creatures.Climber;
using SomethingWaits.Creatures.Core;
using SomethingWaits.Creatures.Goat;
using SomethingWaits.Creatures.Guest;
using SomethingWaits.Creatures.Observer;
using SomethingWaits.Creatures.Resident;
using SomethingWaits.Creatures.Tracker;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Validación reproducible en Lab_01 de las 5 correcciones de playtest:
    /// manos en primera persona, desarmador/palanca equipados, panel metálico sonoro,
    /// regeneración de AudioClips sin Domain Reload y puertas cerradas con tarjeta frente a criaturas.
    /// </summary>
    public class PlaytestFixesTests : HostSceneFixture
    {
        protected override string SceneToLoad => LabCaptureTests.LabScene;

        private const int ScrewdriverId = 5;
        private const int CrowbarId = 6;

        [UnitySetUp]
        public IEnumerator DisableAutoSpawner()
        {
            CreatureSpawner.Enabled = false;
            yield return WaitGrounded();
        }

        [UnityTearDown]
        public IEnumerator RestoreAutoSpawner()
        {
            CreatureSpawner.ResetOverrides();
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstPersonHandsAndScrewdriverAreVisibleAndSwitchCleanly()
        {
            var bag = player.GetComponent<PlayerInventory>();
            var held = player.GetComponent<HeldItemVisuals>();
            var handRig = player.GetComponent<HandRig>();
            var flashlight = player.GetComponent<PlayerFlashlight>();
            var cam = player.GetComponent<PlayerCameraRig>().PlayerCamera;

            var rightArmFilter = player.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "FirstPersonArm");
            var leftArmFilter = player.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "FirstPersonArm_Left");
            Assert.IsNotNull(rightArmFilter, "Debe existir FirstPersonArm");
            Assert.IsNotNull(leftArmFilter, "Debe existir FirstPersonArm_Left");
            Assert.IsNotNull(rightArmFilter.sharedMesh, "FirstPersonArm no debe tener malla huérfana/nula");
            Assert.IsNotNull(leftArmFilter.sharedMesh, "FirstPersonArm_Left no debe tener malla huérfana/nula");
            Assert.Greater(rightArmFilter.sharedMesh.vertexCount, 100, "Malla de mano derecha con geometría");

            // Con linterna equipada y encendida, la mano derecha y la linterna son visibles.
            if (!flashlight.IsOn) flashlight.RequestToggle();
            yield return Frames(3);
            Assert.IsTrue(flashlight.IsOn);
            Assert.IsTrue(handRig.ShowsTorch);
            Assert.IsTrue(rightArmFilter.gameObject.activeInHierarchy, "La mano derecha debe verse con la linterna");

            var torchFilter = handRig.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "Model_Linterna_Mano");
            Assert.IsNotNull(torchFilter);
            Assert.IsNotNull(torchFilter.sharedMesh, "El modelo 3D de la linterna en mano debe tener malla válida");

            // Añade Desarmador y Palanca y equipa el Desarmador.
            int driverSlot = bag.ServerTryAdd(ScrewdriverId);
            int crowbarSlot = bag.ServerTryAdd(CrowbarId);
            Assert.GreaterOrEqual(driverSlot, 0, "Debe caber el desarmador");
            Assert.GreaterOrEqual(crowbarSlot, 0, "Debe caber la palanca");
            yield return Frames(2);

            bag.Select(driverSlot);
            yield return Frames(3);

            Assert.AreEqual(ScrewdriverId, held.ShownId, "El desarmador debe estar activo en la mano izquierda");
            Assert.AreEqual(1, held.ActiveModels, "Solo un objeto equipado a la vez en mano izquierda");
            Assert.IsTrue(leftArmFilter.gameObject.activeInHierarchy, "La mano izquierda debe verse al equipar el desarmador");
            Assert.IsTrue(rightArmFilter.gameObject.activeInHierarchy, "La mano derecha sigue visible con linterna encendida");

            var driverHeld = player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "EnMano_Desarmador");
            Assert.IsNotNull(driverHeld, "Debe instanciarse EnMano_Desarmador");
            Assert.IsTrue(driverHeld.gameObject.activeInHierarchy, "EnMano_Desarmador debe estar activo");
            var driverMesh = driverHeld.GetComponentInChildren<MeshFilter>(true);
            var driverRenderer = driverHeld.GetComponentInChildren<MeshRenderer>(true);
            Assert.IsNotNull(driverMesh);
            Assert.IsNotNull(driverMesh.sharedMesh, "Model_Desarmador debe tener malla válida");
            Assert.Greater(driverMesh.sharedMesh.vertexCount, 100, "Geometría completa del desarmador");
            Assert.IsNotNull(driverRenderer);
            Assert.IsTrue(driverRenderer.enabled);

            // Verifica que está delante del plano cercano de la cámara en primera persona.
            Vector3 inCam = cam.transform.InverseTransformPoint(driverRenderer.bounds.center);
            Assert.Greater(inCam.z, cam.nearClipPlane + 0.15f, $"El desarmador debe quedar delante de la cámara ({inCam})");

            // Y dentro del encuadre, con la mano ya asentada. Se calcula a 16:9: en batch la ventana no tiene la forma de la pantalla.
            // No dice si la postura se ve bien ni si algo lo tapa: eso se mira a mano.
            yield return new WaitForSeconds(0.5f);
            var view = Matrix4x4.Perspective(cam.fieldOfView, 16f / 9f, cam.nearClipPlane, cam.farClipPlane) * cam.worldToCameraMatrix;
            Vector3 onScreen = view.MultiplyPoint(driverRenderer.bounds.center);
            Assert.IsTrue(Mathf.Abs(onScreen.x) < 1f && Mathf.Abs(onScreen.y) < 1f && Mathf.Abs(onScreen.z) < 1f,
                $"El centro del desarmador debe caer dentro del encuadre ({onScreen}; los bordes son -1 y 1)");

            // Se sujeta por el mango, con la punta hacia delante, y usar algo mueve la mano entera y la devuelve a su sitio.
            AssertPointsForward(driverMesh, cam, gripBehindCenter: true);
            Transform palm = driverHeld.parent;
            Vector3 rest = palm.localPosition;
            held.PlayUse();
            yield return new WaitForSeconds(0.17f);
            Assert.IsTrue(held.IsUsing);
            Assert.Greater(Vector3.Distance(palm.localPosition, rest), 0.02f, "La mano acompaña el uso");
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector3.Distance(palm.localPosition, rest), 0.001f);

            // Cambia a Palanca: el desarmador se oculta y aparece la palanca con malla válida.
            bag.Select(crowbarSlot);
            yield return new WaitForSeconds(0.6f); // primero se guarda el desarmador
            Assert.AreEqual(CrowbarId, held.ShownId);
            Assert.AreEqual(1, held.ActiveModels);
            Assert.IsFalse(driverHeld.gameObject.activeSelf, "El desarmador debe ocultarse al cambiar de hueco");
            var crowbarHeld = player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "EnMano_Palanca");
            Assert.IsNotNull(crowbarHeld);
            Assert.IsTrue(crowbarHeld.gameObject.activeInHierarchy);
            Assert.IsNotNull(crowbarHeld.GetComponentInChildren<MeshFilter>(true)?.sharedMesh, "Model_Palanca debe tener malla válida");

            yield return new WaitForSeconds(0.3f);
            AssertPointsForward(crowbarHeld.GetComponentInChildren<MeshFilter>(true), cam, gripBehindCenter: false);

            // Vuelve a Linterna (hueco 0): se guarda el objeto de la mano izquierda.
            bag.Select(0);
            yield return new WaitForSeconds(0.6f); // tras bajarlo
            Assert.Zero(held.ShownId);
            Assert.Zero(held.ActiveModels);
        }

        private static void AssertPointsForward(MeshFilter tool, Camera cam, bool gripBehindCenter)
        {
            var bounds = tool.sharedMesh.bounds;
            Transform palm = tool.transform.parent.parent;
            Vector3 front = tool.transform.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.max.z)), back = tool.transform.TransformPoint(new Vector3(bounds.center.x, bounds.center.y, bounds.min.z));
            Assert.Greater(cam.transform.InverseTransformPoint(front).z, cam.transform.InverseTransformPoint(back).z + 0.1f, $"{tool.name}: la punta va hacia delante");
            Assert.Greater(cam.transform.InverseTransformPoint(back).z, cam.nearClipPlane + 0.05f, $"{tool.name}: no atraviesa la cámara");
            float grip = Vector3.Distance(back, palm.position) / Vector3.Distance(back, front);
            if (gripBehindCenter) Assert.Less(grip, 0.4f, $"{tool.name}: se coge por el mango ({grip:0.00})");
            else Assert.That(grip, Is.InRange(0.35f, 0.65f), $"{tool.name}: se coge por el centro ({grip:0.00})");
        }

        /// <summary>Imágenes para juzgar la postura: lo que ve el propietario y la mano de cerca desde cuatro lados.</summary>
        [UnityTest]
        public IEnumerator CaptureTools()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return TeleportLocal(new Vector3(0f, 0.05f, -19f));
            var bag = player.GetComponent<PlayerInventory>();
            int driver = bag.ServerTryAdd(ScrewdriverId), crowbar = bag.ServerTryAdd(CrowbarId);
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var near = new GameObject("Cerca").AddComponent<Camera>();
            near.fieldOfView = 40f;
            near.nearClipPlane = 0.02f;
            near.enabled = false;
            var lamp = new GameObject("Foco").AddComponent<Light>();
            lamp.range = 3f;
            foreach (var (slot, name) in new[] { (driver, "desarmador"), (crowbar, "palanca") })
            {
                bag.Select(slot);
                yield return new WaitForSeconds(0.6f);
                lamp.enabled = false;
                Shoot(own, target, $"herramienta_{name}_propia");
                lamp.enabled = true;
                var held = player.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("EnMano_"));
                Vector3 at = held.position;
                player.GetComponent<HeldItemVisuals>().PlayUse();
                yield return new WaitForSeconds(0.17f);
                Shoot(own, target, $"herramienta_{name}_uso");
                yield return new WaitForSeconds(0.5f);
                foreach (var (side, from) in new[] { ("izquierda", new Vector3(-0.5f, 0.1f, 0f)), ("derecha", new Vector3(0.5f, 0.1f, 0f)), ("arriba", new Vector3(0f, 0.55f, -0.02f)), ("detras", new Vector3(0.1f, 0.18f, -0.5f)) })
                {
                    near.transform.position = at + own.transform.TransformDirection(from);
                    near.transform.LookAt(at, own.transform.up);
                    lamp.transform.position = near.transform.position + Vector3.up * 0.2f;
                    Shoot(near, target, $"herramienta_{name}_{side}");
                }
            }

            // Cómo lo ven los demás.
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, 2.4f), Quaternion.Euler(0f, 160f, 0f));
            go.GetComponent<Unity.Netcode.NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            int otherDriver = other.ServerTryAdd(ScrewdriverId), otherCrowbar = other.ServerTryAdd(CrowbarId);
            near.transform.position = go.transform.position + new Vector3(0.5f, 1.5f, -2.0f);
            near.transform.LookAt(go.transform.position + Vector3.up * 1.15f);
            lamp.transform.position = near.transform.position;
            foreach (var (slot, name) in new[] { (otherDriver, "desarmador"), (otherCrowbar, "palanca") })
            {
                other.ServerSelect(slot);
                yield return new WaitForSeconds(0.7f);
                Shoot(near, target, $"herramienta_{name}_ajena");
            }
            target.Release();
        }

        /// <summary>Lanzadardos en la mano: a la cadera, apuntando (la mira en el centro de la vista) y visto de cerca.</summary>
        [UnityTest]
        public IEnumerator CaptureDartGun()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return TeleportLocal(new Vector3(0f, 0.05f, -19f));
            var bag = player.GetComponent<PlayerInventory>();
            int id = Enumerable.Range(1, bag.Catalog.Count).First(i => bag.Catalog.Get(i).Kind == ItemKind.DartGun);
            int slot = bag.ServerTryAdd(id);
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var own = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            bag.Select(slot);
            yield return new WaitForSeconds(0.6f);
            Shoot(own, target, "lanzadardos_cadera");
            var held = player.GetComponent<HeldItemVisuals>();
            float fov = own.fieldOfView;
            held.AimForTests = true;
            yield return new WaitForSeconds(0.5f);
            Shoot(own, target, "lanzadardos_apuntando");
            Assert.AreEqual(1f, held.AimAmount, 1e-3f, "Con el botón pulsado, el arma llega a la posición de apuntar.");
            Assert.Less(own.fieldOfView, fov - 1f, "Al apuntar la vista se cierra un poco.");
            // La mira (punto rojo) queda en el centro de la vista, que es por donde sale el dardo.
            var item = bag.Catalog.Get(id);
            var model = player.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("EnMano_"));
            Vector3 dot = own.WorldToViewportPoint(model.TransformPoint(item.SightPoint));
            Assert.AreEqual(0.5f, dot.x, 0.01f, "Mira centrada (horizontal).");
            Assert.AreEqual(0.5f, dot.y, 0.01f, "Mira centrada (vertical).");
            Assert.Greater(Vector3.Dot(model.TransformDirection(item.SightForward), own.transform.forward), 0.999f, "El cañón apunta donde se mira.");
            held.AimForTests = false;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(fov, own.fieldOfView, 0.01f, "Al dejar de apuntar vuelve el campo de visión.");

            var near = new GameObject("Cerca").AddComponent<Camera>();
            near.fieldOfView = 40f;
            near.nearClipPlane = 0.02f;
            near.enabled = false;
            var lamp = new GameObject("Foco").AddComponent<Light>();
            lamp.range = 3f;
            Vector3 at = model.position;
            foreach (var (side, from) in new[] { ("izquierda", new Vector3(-0.55f, 0.1f, 0.1f)), ("derecha", new Vector3(0.55f, 0.1f, 0.1f)), ("arriba", new Vector3(0f, 0.55f, -0.02f)) })
            {
                near.transform.position = at + own.transform.TransformDirection(from);
                near.transform.LookAt(at, own.transform.up);
                lamp.transform.position = near.transform.position + Vector3.up * 0.2f;
                Shoot(near, target, $"lanzadardos_{side}");
            }
            // En el suelo y en la mano de otro.
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, 2.4f), Quaternion.Euler(0f, 160f, 0f));
            go.GetComponent<Unity.Netcode.NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            other.ServerSelect(other.ServerTryAdd(id));
            yield return new WaitForSeconds(0.7f);
            near.transform.position = go.transform.position + new Vector3(0.5f, 1.5f, -2.0f);
            near.transform.LookAt(go.transform.position + Vector3.up * 1.15f);
            lamp.transform.position = near.transform.position;
            Shoot(near, target, "lanzadardos_ajeno");
            target.Release();
        }

        /// <summary>Usuario, 2026-12-23: al apuntar a un compañero, él no lo veía. El arma sube a la altura de los ojos y mira hacia donde mira el jugador.</summary>
        [UnityTest]
        public IEnumerator TeammatesSeeTheDartGunBeingAimed()
        {
            bool images = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            yield return TeleportLocal(new Vector3(0f, 0.05f, -19f));
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, player.transform.position + new Vector3(0f, 0f, 2.4f), Quaternion.Euler(0f, 180f, 0f));
            go.GetComponent<Unity.Netcode.NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            var other = go.GetComponent<PlayerInventory>();
            int id = Enumerable.Range(1, other.Catalog.Count).First(i => other.Catalog.Get(i).Kind == ItemKind.DartGun);
            other.ServerSelect(other.ServerTryAdd(id));
            var item = other.Catalog.Get(id);
            var held = go.GetComponent<HeldItemVisuals>();
            var rig = go.GetComponent<HandRig>();
            var near = new GameObject("Cerca").AddComponent<Camera>();
            near.fieldOfView = 40f; near.nearClipPlane = 0.02f; near.enabled = false;
            var lamp = new GameObject("Foco").AddComponent<Light>();
            lamp.range = 5f; lamp.intensity = 2f;
            var target = images ? new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;
            void Picture(string name)
            {
                if (!images) return;
                foreach (var (side, from) in new[] { ("frente", new Vector3(0f, 1.6f, 2.0f)), ("lado", new Vector3(-1.9f, 1.5f, 0.5f)) })
                {
                    near.transform.position = go.transform.TransformPoint(from);
                    near.transform.LookAt(go.transform.position + Vector3.up * 1.25f);
                    lamp.transform.position = near.transform.position + Vector3.up * 0.3f;
                    Shoot(near, target, $"apuntar_{name}_{side}");
                }
            }
            for (int look = 0; look < PlayerAppearance.Count; look++)
            {
                go.GetComponent<PlayerAppearance>().ServerSetLook((PlayerLook)look);
                held.AimForTests = false;
                yield return new WaitForSeconds(0.8f);
                var model = go.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("EnMano_"));
                float low = model.TransformPoint(item.SightPoint).y;
                Assert.IsFalse(held.IsAiming);
                if (look == 0) Picture("bajada");
                held.AimForTests = true;
                yield return new WaitForSeconds(0.8f);
                Vector3 sight = model.TransformPoint(item.SightPoint);
                Assert.IsTrue(held.IsAiming);
                Assert.Greater(sight.y, low + 0.15f, $"{(PlayerLook)look}: el arma sube");
                Assert.Less(Mathf.Abs(sight.y - rig.Pivot.position.y), 0.15f, $"{(PlayerLook)look}: a la altura de los ojos");
                Assert.Greater(Vector3.Dot(model.TransformDirection(item.SightForward), rig.Pivot.forward), 0.99f, $"{(PlayerLook)look}: el cañón mira hacia donde mira él");
                Vector3 wrist = go.GetComponent<CharacterAnimator>().Bone(CharacterBone.LeftHand).position;
                Assert.Less(Vector3.Distance(wrist, held.ItemGrip.position), 0.06f, $"{(PlayerLook)look}: la mano llega al arma");
                Picture(((PlayerLook)look).ToString());
            }
            go.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            go.GetComponent<PlayerFlashlight>().ServerUse();
            yield return new WaitForSeconds(0.8f);
            Picture("con_linterna");
            held.AimForTests = false;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, rig.Raised, 1e-3f, "Al dejar de apuntar la baja");
            if (target != null) target.Release();
        }

        private static void Shoot(Camera cam, RenderTexture target, string name)
        {
            var screen = cam.targetTexture;
            cam.targetTexture = target;
            cam.Render();
            var active = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = active;
            cam.targetTexture = screen;
            System.IO.Directory.CreateDirectory("BuildLogs/Captures");
            System.IO.File.WriteAllBytes($"BuildLogs/Captures/{name}.png", image.EncodeToPNG());
            Object.Destroy(image);
        }

        [UnityTest]
        public IEnumerator NoisePanelEmitsStructureHitVibratesAndPlaysMetalClip()
        {
            var panel = Find<NetworkNoiseMaker>("Panel_Metalico");
            Assert.IsNotNull(panel, "Debe existir Panel_Metalico en Lab_01");
            Assert.AreEqual("Golpear panel", panel.GetPrompt());
            Assert.IsNotNull(ProceduralSounds.MetalPanelHit, "El clip metálico debe generarse");

            var emitted = new List<Stimulus>();
            void OnEmitted(Stimulus s) => emitted.Add(s);
            StimulusService.Emitted += OnEmitted;
            try
            {
                Vector3 stand = panel.transform.position + Vector3.left * 1.1f;
                stand.y = 0.05f;
                yield return TeleportLocal(stand);
                yield return Frames(2);

                // Todo lo que hace falta para que se oiga desde aquí, salvo los altavoces.
                var source = panel.GetComponentInChildren<AudioSource>(true);
                Assert.IsNotNull(source, "El panel necesita una fuente de sonido");
                var ear = Object.FindObjectsByType<AudioListener>().Single(l => l.isActiveAndEnabled);
                var samples = new float[ProceduralSounds.MetalPanelHit.samples * ProceduralSounds.MetalPanelHit.channels];
                ProceduralSounds.MetalPanelHit.GetData(samples, 0);
                Assert.Greater(samples.Max(s => Mathf.Abs(s)), 0.05f, "El clip no puede ser silencio");
                Assert.IsTrue(source.isActiveAndEnabled && !source.mute && source.volume > 0f, "La fuente debe poder sonar");
                Assert.Greater(AudioListener.volume, 0f, "El volumen general no puede estar a cero");
                Assert.IsFalse(source.isPlaying, "Antes del golpe está en silencio");

                int beforeHits = panel.HitCount;
                Assert.AreEqual(InteractionResult.Ok, panel.ServerTryInteract(LocalClientId));
                bool played = source.isPlaying;
                for (int i = 0; i < 2; i++)
                {
                    yield return null;
                    played |= source.isPlaying;
                }
                Assert.IsTrue(played, "El golpe debe poner a sonar la fuente del panel");
                Assert.Less(Vector3.Distance(ear.transform.position, source.transform.position), source.maxDistance, "Quien golpea está dentro del alcance");

                Assert.AreEqual(beforeHits + 1, panel.HitCount, "El RPC debe replicar el golpe");
                Assert.IsTrue(panel.IsVibrating, "La chapa debe vibrar visualmente tras golpearla");
                Assert.IsTrue(emitted.Any(s => s.Type == StimulusType.StructureHit && Mathf.Approximately(s.Intensity, 35f)),
                    "El host debe emitir StimulusType.StructureHit (35)");

                float limit = Time.realtimeSinceStartup + 3f;
                while (source.isPlaying && Time.realtimeSinceStartup < limit) yield return null;
                Assert.IsFalse(source.isPlaying, "Es un golpe: suena una vez y se apaga");
            }
            finally
            {
                StimulusService.Emitted -= OnEmitted;
            }
        }

        [Test]
        public void DestroyedProceduralClipsRegenerateCleanlyWithoutNullPlayOneShot()
        {
            // Simula exactamente lo que ocurre al salir y volver a entrar en PlayMode sin Domain Reload:
            // el objeto nativo del AudioClip se destruye mientras la referencia estática C# sigue asignada.
            var doomed = new[]
            {
                ProceduralSounds.Click,
                ProceduralSounds.MetalPanelHit,
                ProceduralSounds.DoorSwing,
                ProceduralSounds.Footstep(0),
                ProceduralSounds.Footstep(3),
                GoatSounds.Hoof,
                GoatSounds.HoofHeavy,
                GoatSounds.DemonicGrowl,
                GuestSounds.Step,
                TrackerSounds.Step,
                ObserverSounds.Step,
                ClimberSounds.Claw,
                ResidentSounds.Step,
            };
            foreach (var c in doomed)
            {
                Assert.IsNotNull(c);
                Object.DestroyImmediate(c);
            }

            var go = new GameObject("AudioProbe");
            try
            {
                var src = go.AddComponent<AudioSource>();
                var regenerated = new[]
                {
                    ProceduralSounds.Click,
                    ProceduralSounds.MetalPanelHit,
                    ProceduralSounds.DoorSwing,
                    ProceduralSounds.Footstep(0),
                    ProceduralSounds.Footstep(3),
                    GoatSounds.Hoof,
                    GoatSounds.HoofHeavy,
                    GoatSounds.DemonicGrowl,
                    GuestSounds.Step,
                    TrackerSounds.Step,
                    ObserverSounds.Step,
                    ClimberSounds.Claw,
                    ResidentSounds.Step,
                };
                foreach (var clip in regenerated)
                {
                    Assert.IsTrue(clip != null, "El clip destruido debe regenerarse automáticamente");
                    src.PlayOneShot(clip, 0.1f);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [UnityTest]
        public IEnumerator LockedCardDoorPreventsTrappedSpawnBlocksClosingOnCreatureAndKeepsSidesSeparated()
        {
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            Assert.IsNotNull(spawner);

            // 1. Deja que DoorNavBlocker active el tallado de puertas cerradas con tarjeta/herramienta/sin energía.
            yield return Frames(5);
            Vector3 anchor = spawner.ResolveOpenAnchor();
            var candidates = spawner.SpawnPoints.Select(p => p.position).ToArray();
            Assert.IsTrue(CreatureSpawner.TryChooseReachableSpawnPosition(candidates, anchor, new[] { player.transform.position }, out Vector3 chosen));

            Vector3 openCorridor = new(0f, 0f, -8f);
            Assert.IsTrue(NavMesh.SamplePosition(openCorridor, out var corridorNav, 3f, NavMesh.AllAreas));
            var checkPath = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(chosen, corridorNav.position, NavMesh.AllAreas, checkPath) &&
                          checkPath.status == NavMeshPathStatus.PathComplete,
                $"El spawn elegido {chosen} debe estar conectado al pasillo abierto sin cruzar puertas con tarjeta");

            // 2. Una puerta cerrada con tarjeta roja (Puerta_C-K) separa ambos lados: la criatura no la abre ni la cruza.
            var lockedDoor = Find<NetworkDoor>("Puerta_C-K");
            Assert.IsNotNull(lockedDoor);
            Assert.IsTrue(lockedDoor.IsLocked);
            Assert.IsFalse(lockedDoor.CreatureCanPass);
            yield return Frames(5); // deja que DoorNavBlocker talle el NavMesh

            CreatureSpawner.ForcedId = "huesped";
            Vector3 openSide = new(-10.0f, 0f, 9.5f); // Zona C (abierta)
            Vector3 lockedSide = new(-15.5f, 0f, 15.0f); // Zona K / Criogenia (cerrada con tarjeta roja)

            var agent = spawner.ServerSpawn(openSide, 17);
            yield return Frames(5);

            var crossPath = new NavMeshPath();
            NavMesh.SamplePosition(lockedSide, out var lockedNav, 2f, NavMesh.AllAreas);
            bool canCrossLocked = NavMesh.CalculatePath(agent.transform.position, lockedNav.position, NavMesh.AllAreas, crossPath) &&
                                  crossPath.status == NavMeshPathStatus.PathComplete;
            // A Criogenia ya se llega rodeando por Contención (usuario, 2027-01-01): lo que no puede es cruzar esa puerta.
            if (canCrossLocked)
                for (int i = 1; i < crossPath.corners.Length; i++)
                {
                    Vector3 a = lockedDoor.transform.InverseTransformPoint(crossPath.corners[i - 1]), b = lockedDoor.transform.InverseTransformPoint(crossPath.corners[i]);
                    if (Mathf.Sign(a.z) == Mathf.Sign(b.z)) continue;
                    float x = Mathf.Lerp(a.x, b.x, a.z / (a.z - b.z));
                    Assert.IsFalse(x > -0.2f && x < lockedDoor.DoorSize.x + 0.2f, "La ruta de la criatura no cruza una puerta con tarjeta cerrada");
                }

            // Si el agente queda solapado junto al umbral bloqueado por el lado abierto, se retira a su lado accesible sin abrir ni cruzar.
            Vector3 nearThresholdOpen = lockedDoor.DoorwayCenter - lockedDoor.transform.forward * 0.25f;
            nearThresholdOpen.y = 0f;
            agent.GetComponent<NavMeshAgent>().Warp(nearThresholdOpen);
            yield return new WaitForSeconds(0.4f);

            Assert.IsFalse(lockedDoor.IsOpen, "La criatura nunca abre una puerta con tarjeta");
            Assert.IsTrue(lockedDoor.IsLocked, "La cerradura de tarjeta sigue activa");
            float zAfter = lockedDoor.transform.InverseTransformPoint(agent.transform.position).z;
            Assert.Less(zAfter, -0.35f, $"Debe retirarse hacia su propio lado accesible ({zAfter}) sin cruzar a Criogenia");

            // 3. Durante el cierre: si la puerta está abierta y la criatura ocupa el umbral, la puerta rechaza cerrarse sobre ella.
            var normalDoor = Find<NetworkDoor>("Puerta_B-E");
            Assert.IsNotNull(normalDoor);
            normalDoor.ServerSetOpen(true);
            yield return Frames(4);

            Vector3 inDoorway = normalDoor.DoorwayCenter;
            inDoorway.y = 0f;
            if (NavMesh.SamplePosition(inDoorway, out var doorHit, 1.2f, NavMesh.AllAreas))
                agent.GetComponent<NavMeshAgent>().Warp(doorHit.position);
            Physics.SyncTransforms();
            yield return Frames(2);

            Assert.IsTrue(normalDoor.IsDoorwayOccupied(), "La criatura en el umbral debe bloquear el cierre");
            yield return TeleportLocal(normalDoor.DoorwayCenter + Vector3.left * 1.4f + Vector3.up * 0.05f);
            Assert.AreEqual(InteractionResult.Blocked, normalDoor.ServerTryInteract(LocalClientId),
                "No se puede cerrar una puerta encima de una criatura");
            Assert.IsTrue(normalDoor.IsOpen);
        }

        // Extracción, cerrada hasta que vuelve la luz, y un sitio abierto del pasillo. Criogenia ya no sirve: se entra por Contención (usuario, 2027-01-01).
        private static readonly Vector3 LockedRoom = new(11f, 0f, 20f), OpenCorridor = new(0f, 0f, -8f);

        [UnityTest]
        public IEnumerator WithoutASafePointThereIsNoSpawnPosition()
        {
            yield return Frames(5); // deja que DoorNavBlocker talle el NavMesh
            Vector3 anchor = Object.FindAnyObjectByType<CreatureSpawner>().ResolveOpenAnchor();
            var avoid = new[] { player.transform.position };
            Assert.IsTrue(NavMesh.SamplePosition(LockedRoom, out _, 4f, NavMesh.AllAreas), "La sala cerrada tiene NavMesh: se descarta por la puerta, no por faltar suelo");

            Assert.IsFalse(CreatureSpawner.TryChooseReachableSpawnPosition(new[] { LockedRoom }, anchor, avoid, out _), "Solo hay un punto y está tras una puerta con tarjeta");
            Assert.IsFalse(CreatureSpawner.TryChooseReachableSpawnPosition(new[] { OpenCorridor }, new Vector3(0f, -500f, 0f), avoid, out _), "La referencia no está en el NavMesh: nada se puede dar por seguro");
            Assert.IsFalse(CreatureSpawner.TryChooseReachableSpawnPosition(new Vector3[0], anchor, avoid, out _), "Sin puntos");

            Assert.IsTrue(CreatureSpawner.TryChooseReachableSpawnPosition(new[] { LockedRoom, OpenCorridor }, anchor, avoid, out Vector3 chosen));
            Assert.Less(Vector3.Distance(chosen, OpenCorridor), 4.1f, "Elige el abierto aunque el cerrado quede más lejos");
        }

        [UnityTest]
        public IEnumerator WithoutASafePointTheCreatureNeverAppears()
        {
            var spawner = Object.FindAnyObjectByType<CreatureSpawner>();
            foreach (var p in spawner.SpawnPoints) p.position = LockedRoom; // solo en esta copia de la escena
            CreatureSpawner.Enabled = true;
            CreatureSpawner.DelayOverride = 0.2f;
            yield return TeleportLocal(new Vector3(2.5f, 0.05f, -25.6f));

            LogAssert.Expect(LogType.Error, new Regex(@"\[CreatureSpawner\] Ningún punto de aparición"));
            Assert.AreEqual(InteractionResult.Ok, LabMission.Instance.EntryConsole.ServerTryInteract(LocalClientId));
            yield return new WaitForSeconds(1f);
            Assert.IsNotEmpty(spawner.ChosenId, "La consola ha puesto en marcha la aparición");
            Assert.IsNull(spawner.Current);
            Assert.IsEmpty(CreatureAgent.All, "Mejor sin criatura que encerrada tras una puerta con tarjeta");
        }
    }
}

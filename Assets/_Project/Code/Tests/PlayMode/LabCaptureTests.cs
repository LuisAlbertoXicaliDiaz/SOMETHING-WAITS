using System.Collections;
using System.IO;
using NUnit.Framework;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Capturas del laboratorio y del personaje para revisarlas a ojo (BuildLogs/Captures). Necesita -Graphics.
    /// Solo comprueba que la imagen no salga negra ni plana: el juicio estético es humano.
    /// </summary>
    public class LabCaptureTests : HostSceneFixture
    {
        public const string LabScene = "Assets/_Project/Scenes/Lab_01.unity";
        private const int Width = 1280, Height = 720;

        protected override string SceneToLoad => LabScene;

        private RenderTexture target;
        private Camera view;

        [UnitySetUp]
        public IEnumerator SetUpView()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("Necesita tarjeta gráfica (-Graphics).");
            yield return WaitGrounded();
            view = player.GetComponent<PlayerCameraRig>().PlayerCamera;
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = target;
        }

        [TearDown]
        public void ReleaseView()
        {
            if (view != null) view.targetTexture = null;
            if (target != null) target.Release();
        }

        private static readonly (string name, Vector3 position, float yaw)[] Views =
        {
            ("esclusa", new Vector3(0f, 0f, -30.8f), 0f), ("A_seguridad", new Vector3(3.8f, 0f, -23f), -25f), ("A_fondo", new Vector3(-1f, 0f, -16f), 175f),
            ("B_pasillo", new Vector3(0f, 0f, -13f), 0f), ("C_laboratorio", new Vector3(-2.8f, 0f, -4.4f), -60f), ("C_tanques", new Vector3(-14.6f, 0f, 1.6f), -100f),
            ("C_despacho", new Vector3(-14.6f, 0f, 6f), -45f), ("C_centro", new Vector3(-10f, 0f, 9.4f), 170f), ("D_almacen", new Vector3(2.9f, 0f, -12.6f), 50f),
            ("E_generador", new Vector3(7.2f, 0f, 2.2f), 28f), ("E_cerca", new Vector3(10.4f, 0f, 6.1f), 0f), ("F_contencion", new Vector3(3.6f, 0f, 15.6f), -55f), ("F_celda", new Vector3(-5.8f, 0f, 20.6f), 0f),
            ("G_extraccion", new Vector3(7.2f, 0f, 16.6f), 30f), ("G_ascensor", new Vector3(11f, 0f, 21.6f), 0f),
            ("H_vestuarios", new Vector3(-7.2f, 0f, -22.6f), -80f), ("H_duchas", new Vector3(-12.2f, 0f, -17.8f), -70f), ("H_dormitorios", new Vector3(-8.4f, 0f, -12.6f), -75f), ("H_filtracion", new Vector3(-10.6f, 0f, -9.0f), 120f),
            ("I_bombas", new Vector3(17.2f, 0f, -8.6f), 100f), ("I_consola", new Vector3(26.6f, 0f, -7.6f), 60f), ("I_archivo", new Vector3(17.2f, 0f, 6.4f), 75f), ("I_mesa", new Vector3(28.6f, 0f, 7.2f), -155f),
            ("J_invernadero", new Vector3(21.2f, 0f, 11.2f), 10f), ("J_fondo", new Vector3(28.2f, 0f, 22.2f), -130f), ("K_criogenia", new Vector3(-14.4f, 0f, 13.0f), -20f), ("K_consola", new Vector3(-15.6f, 0f, 20.4f), 10f),
            ("S_escalera_abajo", new Vector3(7.2f, 0f, -23f), 20f), ("S_escalera_hueco", new Vector3(11.2f, 0f, -23.2f), -8f), ("S_escalera_arriba", new Vector3(11.2f, 4f, -22.6f), -20f), ("S_escalera_este", new Vector3(31.2f, 0f, 1.0f), 25f),
            ("U_recepcion", new Vector3(12.8f, 4f, -22.6f), 35f), ("U_recepcion_fondo", new Vector3(18.8f, 4f, -22.8f), -35f), ("U_quirofano", new Vector3(20.8f, 4f, -20.8f), 65f), ("U_quirofano_mesa", new Vector3(27.4f, 4f, -21.6f), -40f),
            ("U_pasillo", new Vector3(20f, 4f, -13f), 0f), ("U_pasillo_fondo", new Vector3(20.2f, 4f, 2.6f), 5f), ("U_deposito", new Vector3(17f, 4f, -6.6f), -115f), ("U_deposito_nichos", new Vector3(10.8f, 4f, -9.4f), -155f),
            ("U_observacion", new Vector3(13.2f, 4f, 1.8f), -60f), ("U_observacion_cama", new Vector3(7.2f, 4f, 2.6f), 50f), ("U_observacion_cabina", new Vector3(17.2f, 4f, 0.4f), -100f),
            ("K_escalera", new Vector3(-15.4f, 0f, 13.1f), -90f), ("S_escalera_noroeste", new Vector3(-21.4f, 0f, 12.9f), -35f), ("U_galeria", new Vector3(-18.6f, 4f, 13.4f), 92f), ("U_subestacion", new Vector3(4.6f, 4f, 4.2f), -40f), ("U_subestacion_fondo", new Vector3(-2.8f, 4f, 13.4f), 130f),
            ("U_nido", new Vector3(22.8f, 4f, -6.6f), 80f), ("U_nido_puerta", new Vector3(26f, 4f, -13f), 5f), ("U_cruce", new Vector3(22.8f, 4f, 0.6f), 88f), ("U_direccion", new Vector3(26f, 4f, 3.8f), 10f),
            ("M_pasillo_bombas", new Vector3(30.8f, 0f, -7.75f), 90f), ("M_pasillo_taller", new Vector3(20f, 0f, -23f), 180f), ("M_pasillo_sur", new Vector3(21f, 0f, -27f), 90f),
            ("M_nave", new Vector3(37.2f, 0f, -7.2f), 70f), ("M_pasillos", new Vector3(51f, 0f, -5f), 0f), ("M_andenes", new Vector3(44f, 0f, -24f), 110f),
            ("M_oficina", new Vector3(41.5f, 0f, 12.6f), -20f), ("M_grua", new Vector3(62f, 0f, 2f), -40f),
            ("U_muestras", new Vector3(34.4f, 4f, -0.6f), 200f), ("U_muestras_nido", new Vector3(30.8f, 4f, -12.7f), 60f),
            ("U_entreplanta", new Vector3(36.6f, 4f, 1.5f), 120f), ("U_caseta", new Vector3(40.4f, 4f, 2f), -20f),
            ("M_bajo_entreplanta", new Vector3(40.2f, 0f, -12.5f), 0f),
        };

        /// <summary>Todo el mapa visto sin techo, para comprobar la distribución.</summary>
        [UnityTest]
        public IEnumerator CapturePlans()
        {
            foreach (var l in Object.FindObjectsByType<Light>()) l.enabled = false;
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
            RenderSettings.fog = false;
            var plan = new GameObject("Plano").AddComponent<Camera>();
            plan.orthographic = true;
            plan.orthographicSize = 33f;
            plan.targetTexture = target;
            view.targetTexture = null;
            view = plan;
            foreach (var (name, height) in new[] { ("plano_baja", 3.15f), ("plano_alta", 7.15f) })
            {
                plan.transform.SetPositionAndRotation(new Vector3(8f, height + 10f, -1f), Quaternion.Euler(90f, 0f, 0f));
                plan.nearClipPlane = 10.02f;
                plan.farClipPlane = 13.6f;
                yield return Frames(3);
                Save(name);
            }
            RenderSettings.fog = true;
        }

        [UnityTest]
        public IEnumerator CaptureEveryZoneWithAndWithoutPower()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (bool powered in new[] { false, true })
            {
                if (powered)
                    yield return RestoreMissionPower();
                foreach (var (name, position, yaw) in Views)
                {
                    yield return TeleportLocal(position + Vector3.up * 0.05f);
                    player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    yield return Frames(25);
                    Save($"lab_{name}_{(powered ? "con" : "sin")}_energia");
                }
            }
        }

        /// <summary>Los objetos de la misión, con su contorno, a tres y a siete metros.</summary>
        [UnityTest]
        public IEnumerator CaptureItemOutlines()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var items = Object.FindObjectsByType<SomethingWaits.Inventory.NetworkPickup>();
            System.Array.Sort(items, (a, b) => string.CompareOrdinal(a.name, b.name));
            for (int i = 0; i < items.Length; i++) items[i].ServerSetPlace(new Vector3(-0.96f + i * 0.24f, 0.9f, -6f));
            foreach (float away in new[] { 1.3f, 3f, 7f })
            {
                yield return TeleportLocal(new Vector3(0f, 0.05f, -6f - away));
                player.transform.rotation = Quaternion.identity;
                yield return Frames(25);
                Save($"contorno_{away:0}m");
            }
        }

        /// <summary>D-20: los objetos nuevos de cerca, uno a uno, sobre la mesa del laboratorio y en la mano.</summary>
        [UnityTest]
        public IEnumerator CaptureNewItemsUpClose()
        {
            var fill = new GameObject("Relleno").AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 3f;
            fill.intensity = 1.6f;
            fill.shadows = LightShadows.None;
            var roles = new[] { SomethingWaits.World.MissionItemRole.BlueKeycard, SomethingWaits.World.MissionItemRole.GreenKeycard, SomethingWaits.World.MissionItemRole.YellowKeycard,
                SomethingWaits.World.MissionItemRole.BoltCutter, SomethingWaits.World.MissionItemRole.Vial, SomethingWaits.World.MissionItemRole.Crank, SomethingWaits.World.MissionItemRole.CodeNote };
            var items = Object.FindObjectsByType<SomethingWaits.Inventory.NetworkPickup>();
            foreach (var p in items) p.ServerSetPlace(new Vector3(0f, -50f, 0f));
            var spot = new Vector3(-0.2f, 0.9f, -6f);
            foreach (var role in roles)
            {
                var item = System.Array.Find(items, p => p.InitialRole == role);
                Assert.IsNotNull(item, role.ToString());
                item.ServerSetPlace(spot);
                yield return TeleportLocal(new Vector3(-0.2f, 0.05f, -6.75f));
                player.transform.rotation = Quaternion.identity;
                yield return Frames(20);
                fill.transform.position = spot + new Vector3(0.25f, 0.45f, -0.35f);
                view.transform.position = spot + new Vector3(0.12f, 0.30f, -0.34f);
                view.transform.rotation = Quaternion.LookRotation(spot + Vector3.up * 0.03f - view.transform.position);
                float fov = view.fieldOfView;
                view.fieldOfView = role == SomethingWaits.World.MissionItemRole.BoltCutter ? 70f : 34f;
                Save($"objeto_{role}");
                view.fieldOfView = fov;
                item.ServerSetPlace(new Vector3(0f, -50f, 0f));
            }
        }

        /// <summary>D-20: cada mueble que se abre, de frente, cerrado y abierto; y las puertas de color, la persiana y el escáner.</summary>
        [UnityTest]
        public IEnumerator CaptureEveryContainerClosedAndOpen()
        {
            yield return RestoreMissionPower();
            var fill = new GameObject("Relleno").AddComponent<Light>(); // solo para ver bien la captura
            fill.type = LightType.Point;
            fill.range = 6f;
            fill.intensity = 2.2f;
            fill.shadows = LightShadows.None;
            fill.transform.SetParent(view.transform, false);
            fill.transform.localPosition = new Vector3(0.4f, 0.3f, 0f);
            foreach (var c in Object.FindObjectsByType<SomethingWaits.World.NetworkContainer>())
            {
                var t = c.transform;
                float floor = Mathf.Round(t.position.y / 4f) * 4f;
                var stand = t.position + t.forward * 1.5f + t.right * 0.35f;
                stand.y = floor + 0.05f;
                yield return TeleportLocal(stand);
                player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(t.position - stand, Vector3.up));
                yield return Frames(25);
                var look = c.Inside + Vector3.up * 0.25f;
                view.transform.rotation = Quaternion.LookRotation(look - view.transform.position);
                Save("mueble_" + c.name + "_cerrado");
                c.ServerSetLocked(false);
                c.ServerSetOpen(true);
                yield return Frames(70);
                view.transform.rotation = Quaternion.LookRotation(look - view.transform.position);
                Save("mueble_" + c.name + "_abierto");
            }
            foreach (var name in new[] { "Puerta_Alta_Muestras_Rellano", "Puerta_Alta_Muestras_Nido", "Puerta_Oficina_Muelle", "Puerta_Alta_Caseta_Entreplanta", "Persiana_Escalera_Este-Muelle", "Puerta_Muelle_Bombas", "Escaner_Muestras" })
            {
                var go = GameObject.Find(name);
                Assert.IsNotNull(go, name);
                var r = go.GetComponentInChildren<Renderer>();
                var center = r != null ? r.bounds.center : go.transform.position;
                float floor = center.y < 3f ? 0f : 4f;
                foreach (float side in new[] { 1f, -1f })
                {
                    var stand = center + go.transform.forward * (2.2f * side) + go.transform.right * 0.3f;
                    stand.y = floor + 0.05f;
                    yield return TeleportLocal(stand);
                    player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(center - stand, Vector3.up));
                    yield return Frames(25);
                    Save($"d20_{name}_{(side > 0 ? "a" : "b")}");
                }
            }
        }

        /// <summary>Cada sitio donde puede tocar una consola de generador, visto por quien llega a usarla.</summary>
        [UnityTest]
        public IEnumerator CaptureEveryGeneratorConsole()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (var g in LabMission.Instance.GeneratorCandidates)
            {
                g.ServerSetCandidateActive(true);
                var t = g.transform;
                yield return TeleportLocal(t.position - t.forward * 1.7f + t.right * 0.5f + Vector3.up * 0.05f);
                player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(t.position - player.transform.position, Vector3.up));
                yield return Frames(25);
                Save("consola_" + g.name);
            }
        }

        [UnityTest]
        public IEnumerator CaptureCharacterPoses()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -26.4f));
            var prefab = session.Network.NetworkConfig.PlayerPrefab;
            var go = Object.Instantiate(prefab, new Vector3(0f, 0.02f, -29f), Quaternion.Euler(0f, 0f, 0f));
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            // Sin réplica: esta prueba mueve el cuerpo a mano.
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            var light = go.GetComponent<PlayerFlashlight>();
            view.fieldOfView = 46f;
            view.GetComponentInParent<HandRig>().enabled = false;
            foreach (var t in view.GetComponentsInChildren<Renderer>()) t.enabled = false;
            player.GetComponent<PlayerFlashlight>().ServerUse();

            yield return Pose(go, "personaje_reposo_frente", 0f, 0f, 20);
            yield return Pose(go, "personaje_reposo_espalda", 180f, 0f, 20);
            yield return Pose(go, "personaje_reposo_perfil", 90f, 0f, 20);
            light.ServerSetEquipped(true);
            yield return Pose(go, "personaje_linterna", 35f, 0f, 60);
            yield return Pose(go, "personaje_linterna_frente", 0f, 0f, 20);
            yield return Pose(go, "personaje_linterna_perfil", 90f, 0f, 20);
            yield return Pose(go, "personaje_linterna_espalda", 160f, 0f, 20);
            yield return Pose(go, "personaje_andar", 90f, 3.2f, 45);
            yield return Pose(go, "personaje_correr", 90f, 5.2f, 40);
            yield return Pose(go, "personaje_correr_frente", 30f, 5.2f, 44);
            light.ServerSetEquipped(false);
            yield return Pose(go, "personaje_correr_sin_linterna", 90f, 5.2f, 60);
            var bag = go.GetComponent<SomethingWaits.Inventory.PlayerInventory>();
            bag.ServerTryAdd(3);
            bag.ServerTryAdd(4);
            yield return Pose(go, "personaje_con_fusible_y_llave", 25f, 0f, 30);
            go.GetComponent<NetworkObject>().Despawn();

            // Agachado: el estado es del propietario, así que posa el jugador local visto desde una cámara externa.
            yield return TeleportLocal(new Vector3(-1.5f, 0.05f, -29f));
            foreach (var r in player.GetComponentsInChildren<SkinnedMeshRenderer>()) r.enabled = true;
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var outside = new GameObject("Externa").AddComponent<Camera>();
            outside.fieldOfView = 46f;
            outside.targetTexture = target;
            outside.transform.SetPositionAndRotation(new Vector3(-0.2f, 1.1f, -26.0f), Quaternion.Euler(6f, 180f, 0f));
            view.targetTexture = null;
            view = outside;
            var input = player.GetComponent<PlayerInputReader>();
            input.Simulated = new PlayerInputFrame { CrouchHeld = true };
            yield return new WaitForSeconds(0.6f);
            Save("personaje_agachado");
            input.Simulated = new PlayerInputFrame { CrouchHeld = true, Move = Vector2.up };
            yield return new WaitForSeconds(0.65f);
            Save("personaje_agachado_andando");
            float top = player.GetComponent<CharacterAnimator>().Bone(CharacterBone.Head).position.y + 0.21f;
            Debug.Log($"[POSE] casco agachado: {top:0.00} m");
            Assert.Less(top, 1.2f, "El casco atravesaría el techo del conducto (1,25 m)");
        }

        /// <summary>La técnica junto al técnico (frente, espalda y perfil) y sola andando, corriendo y con la linterna.</summary>
        [UnityTest]
        public IEnumerator CaptureFemaleCharacter()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -26.4f));
            var prefab = session.Network.NetworkConfig.PlayerPrefab;
            GameObject Spawn(ulong owner, PlayerLook look)
            {
                var g = Object.Instantiate(prefab, new Vector3(0f, 0.02f, -29f), Quaternion.identity);
                g.GetComponent<NetworkObject>().SpawnWithOwnership(owner, destroyWithScene: true);
                g.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                g.GetComponent<PlayerAppearance>().ServerSetLook(look);
                return g;
            }
            var him = Spawn(98, PlayerLook.Tecnico);
            var her = Spawn(99, PlayerLook.Medico);
            view.fieldOfView = 46f;
            view.GetComponentInParent<HandRig>().enabled = false;
            foreach (var t in view.GetComponentsInChildren<Renderer>()) t.enabled = false;
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (var (name, yaw) in new[] { ("pareja_frente", 0f), ("pareja_espalda", 180f), ("pareja_perfil", 90f) })
            {
                var rotation = Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < 20; i++)
                {
                    him.transform.SetPositionAndRotation(new Vector3(0.55f, 0.02f, -29f), rotation);
                    her.transform.SetPositionAndRotation(new Vector3(-0.55f, 0.02f, -29f), rotation);
                    view.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, -26.0f), Quaternion.Euler(6f, 180f, 0f));
                    yield return null;
                }
                view.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, -26.0f), Quaternion.Euler(6f, 180f, 0f));
                Save("personaje_" + name);
            }
            him.GetComponent<NetworkObject>().Despawn();
            // Viene de otro sitio: se le deja asentarse para que la foto sea de reposo y no del paso de llegada.
            yield return Pose(her, "tecnica_reposo_espalda", 160f, 0f, 60);
            yield return Pose(her, "tecnica_reposo_espalda_lado", 130f, 0f, 30);
            her.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            yield return Pose(her, "tecnica_linterna", 35f, 0f, 60);
            yield return Pose(her, "tecnica_andar", 90f, 3.2f, 45);
            yield return Pose(her, "tecnica_correr_frente", 30f, 5.2f, 44);
            her.GetComponent<NetworkObject>().Despawn();
        }

        /// <summary>
        /// Fotos de lo que se ve de otro jugador: la mano cerrada sobre la linterna (de lado y de frente), la técnica de frente
        /// con la linterna, una tira de un paso completo andando de perfil y la reanimación.
        /// </summary>
        [UnityTest]
        public IEnumerator CaptureGripStrideAndRevive()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -26.4f));
            var prefab = session.Network.NetworkConfig.PlayerPrefab;
            GameObject Spawn(ulong owner, PlayerLook look, Vector3 at)
            {
                var g = Object.Instantiate(prefab, at, Quaternion.identity);
                g.GetComponent<NetworkObject>().SpawnWithOwnership(owner, destroyWithScene: true);
                g.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                g.GetComponent<PlayerAppearance>().ServerSetLook(look);
                return g;
            }
            view.GetComponentInParent<HandRig>().enabled = false;
            foreach (var t in view.GetComponentsInChildren<Renderer>()) t.enabled = false;
            player.GetComponent<PlayerFlashlight>().ServerUse();

            // ---- Mano sobre la linterna ----
            var him = Spawn(98, PlayerLook.Tecnico, new Vector3(0.5f, 0.02f, -29f));
            var her = Spawn(99, PlayerLook.Medico, new Vector3(-0.6f, 0.02f, -29f));
            him.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            her.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            yield return new WaitForSeconds(0.8f);
            var hand = him.GetComponent<CharacterAnimator>().Bone(CharacterBone.RightHand);
            view.fieldOfView = 30f;
            view.transform.position = hand.position + him.transform.right * 0.55f + Vector3.up * 0.05f;
            view.transform.LookAt(hand.position + him.transform.forward * 0.08f);
            Save("agarre_lado");
            view.transform.position = hand.position + him.transform.forward * 0.6f + him.transform.right * 0.25f + Vector3.up * 0.1f;
            view.transform.LookAt(hand.position + him.transform.forward * 0.08f);
            Save("agarre_frente");
            view.fieldOfView = 40f;
            view.transform.SetPositionAndRotation(her.transform.position + new Vector3(0f, 1.45f, 1.0f), Quaternion.Euler(8f, 180f, 0f));
            Save("tecnica_frente_linterna");
            her.GetComponent<NetworkObject>().Despawn();

            // ---- Un paso completo de perfil, 8 fotos ----
            Time.captureDeltaTime = 1f / 60f;
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            // Termina en el centro, a la vista de la cámara fija; las 8 fotos cubren 32 fotogramas (algo más de un paso doble).
            for (int i = 0; i < 90; i++)
            {
                him.transform.SetPositionAndRotation(new Vector3(-3.2f * (89 - i) / 60f + 0.6f, 0.02f, -29f), rotation);
                view.fieldOfView = 46f;
                view.transform.SetPositionAndRotation(new Vector3(0f, 1.1f, -26.0f), Quaternion.Euler(4f, 180f, 0f));
                yield return null;
                if (i < 58 || (i - 58) % 4 != 0 || (i - 58) / 4 >= 8) continue;
                view.transform.SetPositionAndRotation(new Vector3(0f, 1.1f, -26.0f), Quaternion.Euler(4f, 180f, 0f)); // la cámara del jugador se recoloca sola en cada fotograma
                Save($"zancada_{(i - 58) / 4}");
            }
            Time.captureDeltaTime = 0f;

            // ---- Reanimación: la técnica en el suelo, el propio jugador (host) la atiende ----
            var patient = Spawn(97, PlayerLook.Medico, player.transform.position + new Vector3(0f, -0.03f, -0.85f));
            patient.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return null;
            var vitals = patient.GetComponent<PlayerVitals>();
            vitals.ServerHit(Vector3.zero);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(vitals.IsDowned);
            var body = player.GetComponent<PlayerCameraRig>();
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Assert.IsTrue(vitals.ServerBeginRevive(player.GetComponent<NetworkObject>().OwnerClientId));
            foreach (var r in player.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.enabled = true;
            yield return new WaitForSeconds(1.0f);
            foreach (var r in player.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.enabled = true;
            Vector3 mid = (player.transform.position + patient.transform.position) * 0.5f;
            view.fieldOfView = 46f;
            view.transform.SetPositionAndRotation(mid + new Vector3(2.2f, 1.1f, 0f), Quaternion.Euler(14f, -90f, 0f));
            Save("reanimar_lado");
            yield return new WaitForSeconds(0.27f);
            foreach (var r in player.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.enabled = true;
            view.transform.SetPositionAndRotation(mid + new Vector3(2.2f, 1.1f, 0f), Quaternion.Euler(14f, -90f, 0f));
            Save("reanimar_lado_empuje");
            view.transform.SetPositionAndRotation(mid + new Vector3(1.4f, 1.3f, 1.6f), Quaternion.Euler(20f, -140f, 0f));
            Save("reanimar_frente");
            him.GetComponent<NetworkObject>().Despawn();
            patient.GetComponent<NetworkObject>().Despawn();
        }

        /// <summary>Andar de lado, en los dos sentidos y en diagonal: en ningún momento un pie pasa al otro lado del cuerpo.</summary>
        [UnityTest]
        public IEnumerator FeetNeverCrossWhenWalkingSideways()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -26.4f));
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -29f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            go.GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Medico);
            var body = go.GetComponent<CharacterAnimator>();
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (var (heading, speed) in new[] { (Vector3.right, 3.2f), (Vector3.left, 3.2f), (Vector3.right, 5f), (new Vector3(1f, 0f, 1f).normalized, 3.2f) })
                {
                    Vector3 start = new Vector3(-1.2f, 0.02f, -29f) - heading * 0.5f;
                    float worst = 1f;
                    for (int i = 0; i < 90; i++)
                    {
                        go.transform.SetPositionAndRotation(start + heading * (speed * i / 60f), Quaternion.identity);
                        yield return null;
                        if (i < 20) continue; // arranque
                        float left = go.transform.InverseTransformPoint(body.Bone(CharacterBone.LeftFoot).position).x;
                        float right = go.transform.InverseTransformPoint(body.Bone(CharacterBone.RightFoot).position).x;
                        worst = Mathf.Min(worst, right - left);
                    }
                    Debug.Log($"[DE LADO] {heading} a {speed} m/s: separación mínima entre pies {worst:0.000} m");
                    Assert.Greater(worst, 0.06f, $"Los pies se cruzan andando hacia {heading} a {speed} m/s");
                }
            }
            finally
            {
                Time.captureDeltaTime = 0f;
                go.GetComponent<NetworkObject>().Despawn();
            }
        }

        /// <summary>
        /// Pegado a un compañero desde cualquier lado (los cuerpos no se acercan a menos de 0,7 m): el brazo de la linterna
        /// sigue abierto, con el codo por debajo del hombro y sin echarse hacia atrás.
        /// </summary>
        [UnityTest]
        public IEnumerator TorchArmStaysNaturalPressedAgainstSomeone()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -27.5f));
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -29f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            go.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            view.GetComponentInParent<HandRig>().enabled = false;
            foreach (var t in view.GetComponentsInChildren<Renderer>()) t.enabled = false;
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var body = go.GetComponent<CharacterAnimator>();
            float worstFold = 180f, worstBack = 1f;
            string worst = "";
            foreach (float gap in new[] { 0.70f, 0.85f })
            foreach (float side in new[] { -50f, -25f, 0f, 25f, 50f })
            {
                // El compañero en «side» grados respecto a su mirada, a «gap» metros.
                Vector3 toLocal = Quaternion.Euler(0f, side, 0f) * Vector3.forward;
                go.transform.SetPositionAndRotation(player.transform.position - toLocal * gap, Quaternion.identity);
                yield return new WaitForSeconds(0.6f);
                Vector3 shoulder = go.transform.InverseTransformPoint(body.Bone(CharacterBone.RightUpperArm).position);
                Vector3 elbow = go.transform.InverseTransformPoint(body.Bone(CharacterBone.RightLowerArm).position);
                Vector3 hand = go.transform.InverseTransformPoint(body.Bone(CharacterBone.RightHand).position);
                float fold = Vector3.Angle(shoulder - elbow, hand - elbow), back = elbow.z - shoulder.z;
                Debug.Log($"[PEGADO] {gap:0.00} m a {side:+0;-0;0}°: pliegue {fold:0}°, codo {back:+0.00;-0.00} m respecto al hombro, mano z {hand.z:0.00}");
                if (fold < worstFold) { worstFold = fold; worst = $"{gap} m a {side}°"; }
                worstBack = Mathf.Min(worstBack, back);
                if (gap < 0.75f && side == 0f)
                {
                    view.fieldOfView = 70f;
                    view.transform.SetPositionAndRotation(go.transform.position + new Vector3(1.5f, 1.4f, 0.9f), Quaternion.Euler(6f, 238f, 0f));
                    Save("pegado_lado");
                    view.transform.SetPositionAndRotation(go.transform.position + new Vector3(-1.3f, 1.5f, -1.1f), Quaternion.Euler(10f, 50f, 0f));
                    Save("pegado_detras");
                }
            }
            go.GetComponent<NetworkObject>().Despawn();
            Debug.Log($"[PEGADO] peor pliegue {worstFold:0}° ({worst}), codo más atrás {worstBack:+0.00;-0.00} m");
            Assert.Greater(worstFold, 95f, $"El brazo se dobla demasiado ({worst})");
            Assert.Greater(worstBack, -0.10f, "El codo se va hacia atrás");
        }

        /// <summary>Otro jugador a un paso: la linterna no se le mete en el cuerpo ni el brazo se pliega por detrás.</summary>
        [UnityTest]
        public IEnumerator TorchArmStaysOutsideTheBodyWithSomeoneInFront()
        {
            yield return TeleportLocal(new Vector3(0f, 0.05f, -27.5f));
            var go = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(0f, 0.02f, -29f), Quaternion.identity);
            go.GetComponent<NetworkObject>().SpawnWithOwnership(99, destroyWithScene: true);
            go.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
            go.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            view.GetComponentInParent<HandRig>().enabled = false;
            foreach (var t in view.GetComponentsInChildren<Renderer>()) t.enabled = false;
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var body = go.GetComponent<CharacterAnimator>();
            foreach (float gap in new[] { 1.5f, 1.0f, 0.8f, 0.65f })
            {
                go.transform.SetPositionAndRotation(player.transform.position - Vector3.forward * gap, Quaternion.identity);
                yield return new WaitForSeconds(0.7f);
                Vector3 shoulder = go.transform.InverseTransformPoint(body.Bone(CharacterBone.RightUpperArm).position);
                Vector3 elbow = go.transform.InverseTransformPoint(body.Bone(CharacterBone.RightLowerArm).position);
                Vector3 hand = go.transform.InverseTransformPoint(body.Bone(CharacterBone.RightHand).position);
                float fold = Vector3.Angle(shoulder - elbow, hand - elbow);
                Debug.Log($"[CERCA] a {gap:0.00} m: mano {hand}, codo {elbow}, pliegue {fold:0}°");
                Assert.Greater(hand.z, 0.12f, $"La mano queda dentro del cuerpo a {gap} m");
                Assert.Greater(fold, 55f, $"El brazo se pliega sobre sí mismo a {gap} m");
                view.fieldOfView = 70f;
                view.transform.SetPositionAndRotation(player.transform.position + new Vector3(0f, 1.6f, 0f), Quaternion.Euler(16f, 180f, 0f));
                Save($"cerca_{gap * 100f:000}_ojos");
                view.transform.SetPositionAndRotation(go.transform.position + new Vector3(1.5f, 1.4f, 0.9f), Quaternion.Euler(6f, 238f, 0f));
                Save($"cerca_{gap * 100f:000}_lado");
            }
            go.GetComponent<NetworkObject>().Despawn();
        }

        /// <summary>Mueve al personaje hacia donde mira y lo captura cuando pasa por el centro.</summary>
        private IEnumerator Pose(GameObject go, string name, float yaw, float speed, int frames)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = new Vector3(0f, 0.02f, -29f), forward = rotation * Vector3.forward;
            Time.captureDeltaTime = 1f / 60f;
            for (int i = 0; i < frames; i++)
            {
                float behind = (frames - 1 - i) / 60f * speed;
                go.transform.SetPositionAndRotation(center - forward * behind, rotation);
                view.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, -26.0f), Quaternion.Euler(6f, 180f, 0f));
                yield return null;
            }
            view.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, -26.0f), Quaternion.Euler(6f, 180f, 0f));
            Save(name);
            Time.captureDeltaTime = 0f;
        }

        /// <summary>Bioterio y Sótano: las dos escaleras desde arriba y desde abajo, las puertas de Cuadros y el panel de achique.</summary>
        [UnityTest]
        public IEnumerator CaptureBasementAndVivarium()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (var (name, pos, yaw, pitch) in new[]
            {
                ("p4_bombas_arriba", new Vector3(17.5f, 0.05f, -10.2f), 0f, 25f),
                ("p4_bombas_lado", new Vector3(21.5f, 0.05f, -4.5f), -90f, 30f),
                ("p4_bombas_media", new Vector3(17.5f, -1.9f, -4.6f), 180f, -20f),
                ("p4_bombas_abajo", new Vector3(17.5f, -3.95f, 1.5f), 180f, -15f),
                ("p4_dormitorios_arriba", new Vector3(-10.6f, 0.05f, -6.6f), 180f, 25f),
                ("p4_dormitorios_abajo", new Vector3(-10.6f, -3.95f, -16f), 0f, -15f),
                ("p4_puerta_cisterna_cuadros", new Vector3(9.5f, -3.95f, -15f), 90f, 5f),
                ("p4_puerta_cuadros_achique", new Vector3(22f, -3.95f, -5.5f), 180f, 5f),
                ("p4_panel_achique", new Vector3(20f, -3.95f, 5f), 90f, 5f),
                ("p4_galeria", new Vector3(-2.5f, -3.95f, 3f), 90f, 0f),
                ("p3_galeria", new Vector3(0.5f, 0.05f, 39f), 90f, 0f),
                ("p3_corrales", new Vector3(6f, 0.05f, 54f), 90f, 0f),
            })
            {
                yield return TeleportLocal(pos);
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                yield return new WaitForSeconds(1f);
                view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                Save(name);
            }
        }

        /// <summary>Las bombas de achique y su cuadro, dentro y fuera de la jaula.</summary>
        [UnityTest]
        public IEnumerator CapturePumps()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (var (name, pos, yaw, pitch) in new[]
            {
                ("achique_cuadro", new Vector3(24.0f, -3.77f, 5.3f), 97f, 12f),
                ("achique_bomba", new Vector3(24.6f, -3.95f, 8.9f), 88f, 5f),
            })
            {
                yield return TeleportLocal(pos);
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                yield return new WaitForSeconds(1f);
                view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                Save(name);
            }
        }

        /// <summary>Los conductos largos de la planta alta: bocas, interior y el tramo que cuelga sobre el Muelle.</summary>
        [UnityTest]
        public IEnumerator CaptureUpperDucts()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            foreach (var (name, pos, yaw, pitch, height) in new[]
            {
                ("conducto_boca_deposito", new Vector3(9.4f, 4.05f, -9.6f), 250f, 8f, 0f),
                ("conducto_boca_recepcion", new Vector3(15.0f, 4.05f, -20.6f), 175f, 12f, 0f),
                ("conducto_boca_quirofano_sur", new Vector3(25.9f, 4.05f, -21.0f), 172f, 14f, 0f),
                ("conducto_boca_quirofano_este", new Vector3(27.2f, 4.05f, -19.8f), 78f, 12f, 0f),
                ("conducto_boca_entreplanta", new Vector3(37.4f, 4.05f, 0.6f), 183f, 14f, 0f),
                ("conducto_dentro_oeste", new Vector3(4.5f, 4.05f, -12.0f), 180f, 0f, 0.95f),
                ("conducto_dentro_cruce", new Vector3(12.6f, 4.05f, -25.5f), 90f, 0f, 0.95f),
                ("conducto_dentro_muelle", new Vector3(37.2f, 4.05f, -17.6f), 0f, 0f, 0.95f),
                ("conducto_desde_muelle", new Vector3(40.6f, 0.05f, -21.0f), -25f, -28f, 0f),
            })
            {
                yield return TeleportLocal(pos);
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                yield return Frames(35);
                view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                if (height > 0f) view.transform.position = player.transform.position + Vector3.up * height;
                Save(name);
            }
        }

        /// <summary>Ala oeste: enlace, pasillo, celdas, terapia y archivo médico, con linterna y con las luces dadas.</summary>
        [UnityTest]
        public IEnumerator CaptureWestWing()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var shots = new[]
            {
                ("enlace", new Vector3(5.2f, 4.05f, -6.5f), 270f, 4f), ("puerta_deposito", new Vector3(9.0f, 4.05f, -7.0f), 275f, 4f),
                ("pasillo_sur", new Vector3(-2.4f, 4.05f, -10.2f), 180f, 4f), ("pasillo_norte", new Vector3(-2.4f, 4.05f, -17.5f), 0f, 4f), ("pasillo_ventana", new Vector3(-2.2f, 4.05f, -18.6f), 183f, 6f),
                ("celdas_entrada", new Vector3(-5.4f, 4.05f, -3.4f), 270f, 4f), ("celdas_fondo", new Vector3(-13.6f, 4.05f, -3.2f), 268f, 2f), ("celda_dibujos", new Vector3(-16.9f, 4.05f, -1.6f), 315f, 6f),
                ("celda_acolchada", new Vector3(-14.4f, 4.05f, -2.6f), 0f, 10f), ("celda_dias", new Vector3(-10.9f, 4.05f, -0.9f), 318f, 6f), ("celda_bata", new Vector3(-8.0f, 4.05f, -2.9f), 4f, 6f),
                ("celda_rota", new Vector3(-6.4f, 4.05f, -3.9f), 20f, 8f), ("celda_monitor", new Vector3(-14.0f, 4.05f, -4.2f), 185f, 10f), ("celda_raices", new Vector3(-17.9f, 4.05f, -4.6f), 180f, 14f), ("celdas_celador", new Vector3(-5.2f, 4.05f, -4.6f), 172f, 10f),
                ("terapia_entrada", new Vector3(-5.4f, 4.05f, -16.0f), 262f, 4f), ("terapia_corro", new Vector3(-9.6f, 4.05f, -16.4f), 160f, 10f), ("terapia_pizarra", new Vector3(-8.6f, 4.05f, -21.0f), 172f, 0f), ("terapia_dentro", new Vector3(-8.0f, 4.05f, -17.8f), 112f, 0f),
                ("terapia_banos", new Vector3(-13.0f, 4.05f, -17.4f), 232f, 10f), ("terapia_sillon", new Vector3(-14.6f, 4.05f, -15.6f), 335f, 8f), ("terapia_dibujo", new Vector3(-9.8f, 4.05f, -13.6f), 42f, 10f),
                ("archivo_corcho", new Vector3(0.8f, 4.05f, -12.0f), 0f, 0f), ("archivo_sur", new Vector3(0.9f, 4.05f, -13.4f), 175f, 8f), ("archivo_conducto", new Vector3(0.5f, 4.05f, -18.4f), 58f, 14f), ("archivo_mesa", new Vector3(1.3f, 4.05f, -20.6f), 190f, 10f),
                ("subestacion", new Vector3(-2.2f, 4.05f, 4.2f), 176f, 4f),
            };
            foreach (bool powered in new[] { false, true })
            {
                if (powered) yield return RestoreMissionPower();
                foreach (var (name, pos, yaw, pitch) in shots)
                {
                    yield return TeleportLocal(pos);
                    player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    yield return Frames(24);
                    view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                    Save($"oeste_{(powered ? "luz" : "linterna")}_{name}");
                }
            }
        }

        /// <summary>Capturas fijas de la Parte 2 (encargo 008): Muelle de noche, polvo en el haz, contenedor/cajas y Armario_Almacen.</summary>
        [UnityTest]
        public IEnumerator CapturePart2Views()
        {
            player.GetComponent<PlayerFlashlight>().ServerUse();
            var shots = new[]
            {
                ("p2_muelle_nave", new Vector3(37.2f, 0.05f, -7.2f), 70f),
                ("p2_muelle_pasillos", new Vector3(51.0f, 0.05f, -5.0f), 0f),
                ("p2_muelle_andenes", new Vector3(44.0f, 0.05f, -24.0f), 110f),
                ("p2_contenedor_entrada", new Vector3(52.4f, 0.05f, 17.4f), 90f),
                ("p2_contenedor_interior", new Vector3(55.4f, 0.12f, 17.4f), 90f),
                ("p2_almacen_armario", new Vector3(5.6f, 0.05f, -9.8f), -90f),
            };
            foreach (var (name, pos, yaw) in shots)
            {
                yield return TeleportLocal(pos);
                player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                yield return Frames(35);
                Save(name);
            }
        }

        private void Save(string name)
        {
            view.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/{name}.png", tex.EncodeToPNG());
            float max = 0f;
            foreach (var c in tex.GetPixels32()) max = Mathf.Max(max, c.g);
            Object.Destroy(tex);
            Assert.Greater(max, 20f, $"Imagen negra en {name}");
        }
    }
}

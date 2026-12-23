using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.PrototypeSkeleton;
using SomethingWaits.Tests.PlayMode;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace SomethingWaits.Tests.PrototypeSkeleton
{
    /// <summary>
    /// Etapa 1: el maniquí de Blender repite cada postura del juego. Compara siempre con el técnico actual en la misma postura.
    /// Resultados en BuildLogs/esqueletos.txt y fotos en BuildLogs/Captures/esq_*.png (con -Graphics).
    /// </summary>
    [Ignore("Etapa 1 cerrada: compara con el modelo anterior, que ya no está en el jugador. La sustituye PlayerAppearanceTests.")]
    public class SkeletonPostureTests : HostSceneFixture
    {
        protected override string SceneToLoad => "Assets/_Project/Prototypes/SkeletonBridge/Prueba_Esqueletos.unity";
        private const float JointLimit = 0.01f;
        /// <summary>El agarre humano recoloca la muñeca alrededor del objeto; nunca más que esto respecto a la del juego.</summary>
        private const float HandLimit = 0.25f;
        private static readonly string[] Names = { "actual", "hombre", "mujer", "poseT" };
        private static readonly StringBuilder Report = new();

        private readonly GameObject[] body = new GameObject[4];
        private readonly DressedPlayer[] dressed = new DressedPlayer[4];
        private readonly PoseProbe.Baseline[] mesh = new PoseProbe.Baseline[4];
        private Camera cam;
        private RenderTexture target;

        [UnitySetUp]
        public IEnumerator Prepare()
        {
            yield return WaitGrounded();
            target = new RenderTexture(1600, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam = new GameObject("Externa").AddComponent<Camera>();
            cam.fieldOfView = 34f;
            cam.targetTexture = target;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.21f, 0.23f);
            var sun = new GameObject("Luz").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            Time.captureDeltaTime = 0f;
            Directory.CreateDirectory("BuildLogs");
            File.WriteAllText("BuildLogs/esqueletos.txt", Report.ToString());
            if (cam != null) cam.targetTexture = null;
            if (target != null) target.Release();
            yield return null;
        }

        private static Vector3 Spot(int i) => new Vector3(57.75f + 1.5f * i, 0.02f, -4f);

        private IEnumerator SpawnAll()
        {
            for (int i = 0; i < 4; i++)
            {
                body[i] = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, Spot(i), Quaternion.identity);
                body[i].GetComponent<NetworkObject>().SpawnWithOwnership((ulong)(96 + i), destroyWithScene: true);
                body[i].GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                body[i].GetComponent<PlayerAppearance>().ServerSetLook(PlayerLook.Tecnico);
                if (i > 0) dressed[i] = DressedPlayer.Dress(body[i], SkeletonTestConfig.Instance.Mannequins[i - 1]);
            }
            yield return Frames(3);
            for (int i = 0; i < 4; i++) mesh[i] = PoseProbe.Capture(Skin(i));
        }

        // La primera captura no es el reposo exacto: se toma con el modelo en su pose de enlace.
        private SkinnedMeshRenderer Skin(int i) => body[i].GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .First(r => i == 0 ? r.name == "Body" && r.transform.parent.name == "Tecnico" : r.name == "Body" && r.GetComponentInParent<SkeletonAdapter>() != null);

        private void Save(string name, float yaw, float height = 1.0f, float distance = 8.6f, Vector3? look = null)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Vector3 center = look ?? new Vector3(60f, height, -4f);
            cam.transform.position = center + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance + Vector3.up * 0.4f;
            cam.transform.LookAt(center);
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = previous;
            Directory.CreateDirectory("BuildLogs/Captures");
            File.WriteAllBytes($"BuildLogs/Captures/esq_{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        private sealed class Tally
        {
            public float Joint, Body, Length, Foot = 9f, Torch, Stretch, Over2, Girth = 9f, Twist;
            public CharacterBone At;
            public string Ring = "";
        }

        /// <summary>Mide un fotograma. Se llama tras LateUpdate (WaitForEndOfFrame no existe en batch: se usa el fotograma siguiente antes de mover).</summary>
        private void Measure(int i, Tally t, bool deform)
        {
            var anim = body[i] != null ? body[i].GetComponent<CharacterAnimator>() : player.GetComponent<CharacterAnimator>();
            var root = anim.transform;
            var rig = anim.GetComponent<HandRig>();
            var a = dressed[i] != null ? dressed[i].Adapter : null;
            Transform Real(CharacterBone b) => a != null ? a.Real[(int)b] : anim.Bone(b);
            if (a != null)
            {
                var (e, at) = PoseProbe.Joints(a);
                if (e > t.Joint) { t.Joint = e; t.At = at; }
                t.Body = Mathf.Max(t.Body, PoseProbe.Joints(a, arms: false).error);
                t.Length = Mathf.Max(t.Length, PoseProbe.Lengths(a));
            }
            t.Foot = Mathf.Min(t.Foot, Real(CharacterBone.LeftFoot).position.y - root.position.y, Real(CharacterBone.RightFoot).position.y - root.position.y);
            if (rig.ShowsTorch)
            {
                Transform wrist = Real(CharacterBone.RightHand);
                Vector3 along = anim.Bone(CharacterBone.RightHand).rotation * (Rest(i, CharacterBone.RightHand) - Rest(i, CharacterBone.RightLowerArm)).normalized;
                bool human = a != null && a.HumanGrip;
                t.Torch = Mathf.Max(t.Torch, PoseProbe.TorchGap(wrist, human ? wrist.rotation * a.FingerDirection[1] : along, human ? a.PalmReach : 0.065f, human ? wrist.rotation * a.PalmNormal[1] : Vector3.zero, a != null ? a.PalmDepth : 0f, rig));
            }
            if (!deform) return;
            var (stretch, over, girth, ring) = PoseProbe.Deformation(mesh[i]);
            t.Stretch = Mathf.Max(t.Stretch, stretch);
            t.Over2 = Mathf.Max(t.Over2, over);
            if (girth < t.Girth) { t.Girth = girth; t.Ring = ring; }
        }

        private Vector3[] actualRest;
        private Vector3 Rest(int i, CharacterBone b)
        {
            if (dressed[i] != null) return dressed[i].Adapter.RestPose[(int)b];
            if (actualRest == null)
            {
                var prefab = session.Network.NetworkConfig.PlayerPrefab.transform.Find("Character").GetComponentsInChildren<Transform>(true);
                actualRest = System.Enum.GetNames(typeof(CharacterBone)).Select(n => prefab.First(x => x.name == n).position).ToArray();
            }
            return actualRest[(int)b];
        }

        private static void Header(string title) => Report.AppendLine($"\n== {title}\n{"postura",-24}{"cuerpo",-9}{"art.máx",9}{"(hueso)",16}{"sin brazos",11}{"largo",8}{"tobillo",9}{"linterna",10}{"estir.99,9",11}{">2x %",8}{"anillo",8}  dónde");
        private static void Line(string pose, string who, Tally t)
        {
            string row = $"{pose,-24}{who,-9}{t.Joint * 100f,7:0.00}cm{t.At,16}{t.Body * 100f,9:0.00}cm{t.Length * 100f,6:0.00}cm{t.Foot * 100f,7:0.0}cm{t.Torch * 100f,8:0.0}cm{t.Stretch,11:0.00}{t.Over2 * 100f,8:0.00}{t.Girth,8:0.00}  {t.Ring}";
            Report.AppendLine(row);
            Debug.Log("[ESQ] " + row);
        }

        /// <summary>Mueve a los cuatro a la vez y mide cada fotograma tras asentarse.</summary>
        private IEnumerator Phase(string name, Vector3 heading, float speed, int frames, int settle, float photoYaw, bool strict = true)
        {
            var t = Enumerable.Range(0, 4).Select(_ => new Tally()).ToArray();
            for (int f = 0; f < frames; f++)
            {
                for (int i = 0; i < 4; i++) body[i].transform.position = Spot(i) + heading * (speed * (f - frames + 1) / 60f);
                yield return null;
                // Al volver de «yield return null» el LateUpdate del fotograma anterior ya ha terminado.
                if (f < settle) continue;
                for (int i = 0; i < 4; i++) Measure(i, t[i], (f - settle) % 6 == 0);
            }
            yield return null;
            Save(name, photoYaw);
            for (int i = 0; i < 4; i++) Line(name, Names[i], t[i]);
            if (!strict) yield break;
            for (int i = 1; i < 4; i++)
            {
                Assert.Less(t[i].Body, JointLimit, $"{name}, {Names[i]}: tronco o piernas se separan del esqueleto lógico");
                Assert.Less(t[i].Joint, HandLimit, $"{name}, {Names[i]}: la mano se aleja de la del juego");
                Assert.Less(t[i].Length, 0.001f, $"{name}, {Names[i]}: un hueso cambia de longitud");
            }
        }

        [UnityTest, Timeout(280000)]
        public IEnumerator SeenFromOutside()
        {
            // Cámara propia: el jugador del host no debe salir en la foto.
            yield return SpawnAll();
            Header("Vistos desde fuera (jugadores ajenos)");
            Time.captureDeltaTime = 1f / 60f;
            foreach (var b in body) b.GetComponent<PlayerFlashlight>().ServerSetEquipped(false);
            yield return Phase("reposo", Vector3.zero, 0f, 60, 30, 0f);
            Save("reposo_perfil", 80f);
            Save("reposo_espalda", 180f);
            yield return Phase("andar", Vector3.forward, 3.2f, 110, 40, 60f);
            yield return Phase("correr", Vector3.forward, 5.2f, 110, 40, 60f);
            Save("correr_frente", 0f);
            yield return Phase("lado", Vector3.right, 3.2f, 90, 40, 0f);
            yield return Phase("atras", Vector3.back, 3.2f, 90, 40, 60f);

            foreach (var b in body) b.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
            yield return Phase("linterna_quieto", Vector3.zero, 0f, 70, 40, 30f);
            Close("linterna_mano", 0.45f);
            yield return Phase("linterna_correr", Vector3.forward, 5.2f, 100, 40, 40f);

            foreach (var b in body)
            {
                Give(b);
            }
            yield return Phase("objeto_mano_izq", Vector3.zero, 0f, 80, 45, -20f);
            Close("objeto_mano", 0.5f, left: true);

            foreach (var b in body) b.GetComponent<CharacterAnimator>().PlayUse();
            yield return Phase("gesto_usar", Vector3.zero, 0f, 22, 2, -30f);

            foreach (var b in body) b.GetComponent<PlayerVitals>().ServerHit(Vector3.zero);
            yield return Phase("derribado", Vector3.zero, 0f, 90, 50, 60f);
            yield return Phase("arrastrarse", Vector3.forward, 0.6f, 120, 50, 60f);
            foreach (var b in body) b.GetComponent<NetworkObject>().Despawn();
        }

        private static void Give(GameObject b) => SkeletonRun.GiveTool(b.GetComponent<PlayerInventory>());

        /// <summary>Compara ajustes del agarre sobre el mismo maniquí: copia exacta, palma apartada, y además antebrazo que rueda.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator GripStudy()
        {
            yield return SpawnAll();
            var man = SkeletonTestConfig.Instance.Mannequins[0];
            for (int i = 2; i < 4; i++) dressed[i].Undress();
            yield return Frames(2);
            for (int i = 2; i < 4; i++) dressed[i] = DressedPlayer.Dress(body[i], man);
            yield return Frames(2);
            string[] label = { "actual", "dentro 40", "media 40", "arriba 40" };
            for (int i = 1; i < 4; i++) { dressed[i].Adapter.PalmUp = i == 1 ? 0.35f : i == 2 ? 1f : 2.5f; dressed[i].Adapter.ForearmRoll = 0.5f; dressed[i].Adapter.GripAngle = 40f; mesh[i] = PoseProbe.Capture(Skin(i)); }
            foreach (var b in body)
            {
                b.GetComponent<PlayerFlashlight>().ServerSetEquipped(true);
                var bag = b.GetComponent<PlayerInventory>();
                bag.ServerSelect(0);
            }
            Time.captureDeltaTime = 1f / 60f;
            yield return Frames(70);
            for (int i = 0; i < 4; i++)
            {
                var t = new Tally();
                Measure(i, t, true);
                string twist = i > 0 ? $"muñeca derecha girada {dressed[i].Adapter.WristTwist[1]:0}°, flexión {Vector3.Angle(dressed[i].Adapter.Real[10].position - dressed[i].Adapter.Real[9].position, dressed[i].Adapter.Real[10].rotation * Quaternion.Inverse(dressed[i].Adapter.Offset[10]) * (dressed[i].Adapter.RestPose[10] - dressed[i].Adapter.RestPose[9])):0}°" : "";
                Debug.Log($"[ESQ] agarre {label[i]}: estiramiento {t.Stretch:0.00}, anillo {t.Girth:0.00} {t.Ring}, linterna {t.Torch * 100f:0.0} cm; {twist}");
                Vector3 hand = body[i].GetComponent<CharacterAnimator>().Bone(CharacterBone.RightHand).position + body[i].transform.forward * 0.05f;
                foreach (int yaw in new[] { 70, -20, -90 }) Save($"agarre_{i}_{yaw}", yaw, 0f, 0.62f, hand);
            }
            foreach (var b in body) Give(b);
            yield return Frames(70);
            for (int i = 0; i < 4; i++)
            {
                Vector3 hand = body[i].GetComponent<CharacterAnimator>().Bone(CharacterBone.LeftHand).position + body[i].transform.forward * 0.05f;
                foreach (int yaw in new[] { -70, 20 }) Save($"agarreizq_{i}_{yaw}", yaw, 0f, 0.62f, hand);
            }
            foreach (var b in body) b.GetComponent<NetworkObject>().Despawn();
        }

        /// <summary>Todos los objetos del catálogo en la mano izquierda: el modelo actual y el maniquí.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator EveryItemInTheHand()
        {
            yield return SpawnAll();
            Header("Todos los objetos");
            Time.captureDeltaTime = 1f / 60f;
            var catalog = body[0].GetComponent<PlayerInventory>().Catalog;
            var missed = new List<string>();
            foreach (int id in Enumerable.Range(1, 63).Where(i => catalog.Get(i) != null && catalog.Get(i).Kind != ItemKind.Flashlight))
            {
                for (int i = 0; i < 2; i++)
                {
                    var bag = body[i].GetComponent<PlayerInventory>();
                    for (int s = 0; s < bag.Capacity; s++) if (bag.GetItem(s) != InventoryModel.Empty && catalog.Get(bag.GetItem(s)).Kind != ItemKind.Flashlight) bag.ServerTryConsume(bag.GetItem(s));
                    Assert.IsTrue(bag.ServerTryAdd(id) >= 0, catalog.Get(id).DisplayName);
                    for (int s = 0; s < bag.Capacity; s++) if (bag.GetItem(s) == id) bag.ServerSelect(s);
                }
                yield return Frames(50);
                var a = dressed[1].Adapter;
                var held = body[1].GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name.StartsWith("EnMano_"));
                if (held == null) { missed.Add(catalog.Get(id).DisplayName); continue; }
                Transform hand = a.Real[7];
                Vector3 grip = hand.position + hand.rotation * a.FingerDirection[0] * a.PalmReach + hand.rotation * a.PalmNormal[0] * a.PalmDepth;
                Transform palm = held.parent;
                float gap = Vector3.Distance(grip, palm.position);
                float bend = Vector3.Angle(hand.position - a.Real[6].position, hand.rotation * a.FingerDirection[0]);
                var t = new Tally();
                Measure(1, t, true);
                string row = $"{catalog.Get(id).DisplayName,-26} palma a {gap * 100f,4:0.0} cm; muñeca doblada {bend,3:0}°, girada {a.WristTwist[0],4:0}°; anillo {t.Girth:0.00} {t.Ring}";
                Vector3 shoulder = a.Real[5].position;
                float arm = Vector3.Distance(shoulder, a.Real[6].position) + Vector3.Distance(a.Real[6].position, hand.position);
                float reach = Vector3.Distance(shoulder, palm.position);
                float Short(int i) => Vector3.Distance(body[i].GetComponent<CharacterAnimator>().Bone(CharacterBone.LeftHand).position, body[i].GetComponent<HandRig>().ItemGrip.position) * 100f;
                row += $"; hombro a objeto {reach * 100f:0} cm, brazo {arm * 100f:0} cm; a la muñeca del juego le faltan {Short(1):0.0} cm, y con el modelo actual {Short(0):0.0} cm";
                Report.AppendLine(row);
                Debug.Log("[ESQ] objeto " + row);
                for (int i = 0; i < 2; i++)
                    Save($"obj_{id:00}_{Names[i]}", -50f, 0f, 0.75f, body[i].GetComponent<CharacterAnimator>().Bone(CharacterBone.LeftHand).position + body[i].transform.forward * 0.05f);
                // El juego deja algunos objetos más lejos de lo que da el brazo: eso no lo arregla el adaptador, solo se anota.
                if (gap > 0.03f && reach < arm + a.PalmReach) missed.Add($"{catalog.Get(id).DisplayName} ({gap * 100f:0.0} cm)");
            }
            foreach (var b in body) b.GetComponent<NetworkObject>().Despawn();
            Assert.IsEmpty(missed, "Objetos sin agarrar: " + string.Join(", ", missed));
        }

        /// <summary>Primer plano de las cuatro manos, una foto por cuerpo.</summary>
        private void Close(string name, float distance, bool left = false)
        {
            for (int i = 0; i < 4; i++)
            {
                var a = body[i].GetComponent<CharacterAnimator>();
                Vector3 hand = a.Bone(left ? CharacterBone.LeftHand : CharacterBone.RightHand).position + body[i].transform.forward * 0.06f;
                Save($"{name}_{Names[i]}", left ? -70f : 70f, 0f, distance + 0.35f, hand);
            }
        }

        [UnityTest, Timeout(280000)]
        public IEnumerator CrouchHideAndReviveWithTheRealPlayer()
        {
            Header("Jugador propio visto con cámara externa");
            Time.captureDeltaTime = 1f / 60f;
            var input = player.GetComponent<PlayerInputReader>();
            for (int i = 0; i < 4; i++)
            {
                if (i > 0) dressed[i] = DressedPlayer.Dress(player.gameObject, SkeletonTestConfig.Instance.Mannequins[i - 1], showToOwner: true);
                else player.GetComponent<PlayerCameraRig>().ShowOwnBody();
                body[i] = player.gameObject;
                yield return Frames(3);
                mesh[i] = PoseProbe.Capture(Skin(i));

                yield return Local(i, "agachado", new PlayerInputFrame { CrouchHeld = true }, 70, 45, true);
                yield return Local(i, "agachado_andando", new PlayerInputFrame { CrouchHeld = true, Move = Vector2.up }, 90, 30, true);
                input.Simulated = default(PlayerInputFrame);
                yield return Frames(40);

                foreach (var kind in new[] { HidingKind.Locker, HidingKind.Bin, HidingKind.Bed })
                {
                    var spot = HidingSpot.All.First(s => s.Kind == kind);
                    yield return TeleportLocal(spot.ExitPosition);
                    yield return Frames(30);
                    Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId), kind.ToString());
                    var t = new Tally();
                    for (int f = 0; f < 52; f++)
                    {
                        yield return null;
                        Measure(i, t, f % 8 == 0);
                        if (f == 24) Save($"esconder_{kind}_{Names[i]}", 140f, 0.9f, 4.5f, player.transform.position + Vector3.up * 0.9f);
                    }
                    Line("entrar_" + kind, Names[i], t);
                    yield return Frames(15);
                    if (i > 0) Assert.Less(t.Body, JointLimit, $"{kind}, {Names[i]}");
                    if (i > 0) Assert.Less(t.Joint, HandLimit, $"{kind}, {Names[i]}: la mano persigue la linterna");
                    Assert.IsTrue(player.GetComponentsInChildren<Renderer>(true).All(r => r.forceRenderingOff), $"{Names[i]}: dentro no debe verse nada");
                    Assert.AreEqual(InteractionResult.Ok, spot.ServerTryInteract(LocalClientId));
                    yield return Frames(70);
                    Assert.IsFalse(player.GetComponentsInChildren<Renderer>(true).Any(r => r.forceRenderingOff), $"{Names[i]}: al salir vuelve a verse");
                }

                // Reanimar a alguien.
                yield return TeleportLocal(new Vector3(60f, 0.05f, -4f));
                var patient = Object.Instantiate(session.Network.NetworkConfig.PlayerPrefab, new Vector3(60f, 0.02f, -3.15f), Quaternion.Euler(0f, 90f, 0f));
                patient.GetComponent<NetworkObject>().SpawnWithOwnership(97, destroyWithScene: true);
                patient.GetComponent<Unity.Netcode.Components.NetworkTransform>().enabled = false;
                yield return null;
                var vitals = patient.GetComponent<PlayerVitals>();
                vitals.ServerHit(Vector3.zero);
                yield return Frames(70);
                Assert.IsTrue(vitals.ServerBeginRevive(LocalClientId));
                yield return Local(i, "reanimar", default, 80, 40, false);
                Assert.IsTrue(vitals.IsBeingRevived);
                patient.GetComponent<NetworkObject>().Despawn();
                yield return Frames(60);
                if (dressed[i] != null) dressed[i].Undress();
                yield return Frames(3);
            }
            input.Simulated = null;
        }

        private IEnumerator Local(int i, string name, PlayerInputFrame frame, int frames, int settle, bool reset)
        {
            if (reset) yield return TeleportLocal(new Vector3(60f, 0.05f, -4f));
            player.GetComponent<PlayerInputReader>().Simulated = frame;
            var t = new Tally();
            for (int f = 0; f < frames; f++)
            {
                yield return null;
                if (f >= settle) Measure(i, t, (f - settle) % 8 == 0);
            }
            Save($"{name}_{Names[i]}", 60f, 0.7f, 4.5f, player.transform.position + Vector3.up * 0.7f);
            Line(name, Names[i], t);
            if (i > 0) Assert.Less(t.Body, JointLimit, $"{name}, {Names[i]}");
            if (i > 0) Assert.Less(t.Joint, HandLimit, $"{name}, {Names[i]}: la mano se aleja de la del juego");
        }

        /// <summary>
        /// La copia de la cinemática final borra todos los scripts: el maniquí queda congelado (límite conocido, T12).
        /// Volviendo a poner el adaptador en la copia, se mueve. EscapeActor no se modifica.
        /// </summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator EscapeCopyNeedsTheAdapter()
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return SpawnAll();
            var results = new List<string>();
            foreach (bool repaired in new[] { false, true })
            {
                var slot = new GameObject("Hueco").transform;
                slot.position = new Vector3(60f, 0f, -8f);
                var source = dressed[1].Adapter;
                var actor = EscapeActor.Create(body[1].transform, slot, 0);
                foreach (var r in actor.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.enabled = r.transform.IsChildOf(actor.Root.Find("Look_Prueba"));
                if (repaired)
                {
                    // Lo mismo que haría conservar el componente al copiar: referencias a los huesos de la copia.
                    Transform Same(Transform t) => actor.Root.GetComponentsInChildren<Transform>(true).First(x => x.name == t.name);
                    var a = actor.Root.Find("Look_Prueba").gameObject.AddComponent<SkeletonAdapter>();
                    a.Real = source.Real.Select(Same).ToArray();
                    a.Offset = source.Offset;
                    a.RestPose = source.RestPose;
                    a.PalmNormal = source.PalmNormal;
                    a.Fingers = source.Fingers.Select(x => { x.Bone = Same(x.Bone); return x; }).ToArray();
                    a.Connect(System.Enum.GetNames(typeof(CharacterBone)).Select(n => actor.Root.GetComponentsInChildren<Transform>(true).First(x => x.name == n)).ToArray(), null);
                }
                Transform foot = actor.Root.GetComponentsInChildren<Transform>(true).First(x => x.name == "SW_LeftFoot"), logic = actor.Root.GetComponentsInChildren<Transform>(true).First(x => x.name == "LeftFoot");
                float low = 9f, high = -9f, gap = 0f;
                for (int f = 0; f < 90; f++)
                {
                    actor.Walk(f / 60f, f / 60f * 1.1f, 1f, 0f, 0f);
                    yield return null;
                    low = Mathf.Min(low, foot.position.z);
                    high = Mathf.Max(high, foot.position.z);
                    actor.Walk(f / 60f, f / 60f * 1.1f, 1f, 0f, 0f);
                    if (f > 2) gap = Mathf.Max(gap, Vector3.Distance(foot.position, logic.position));
                }
                Save(repaired ? "final_con_adaptador" : "final_sin_adaptador", 60f, 1f, 4.5f, slot.position + Vector3.up);
                results.Add($"cinemática final, {(repaired ? "con" : "sin")} adaptador: el pie recorre {(high - low) * 100f:0.0} cm; separación máxima del lógico {gap * 100f:0.0} cm");
                if (repaired) { Assert.Greater(high - low, 0.3f, "Se mueve"); Assert.Less(gap, JointLimit); }
                else Assert.Less(high - low, 0.02f, "Sin adaptador queda congelado");
                Object.Destroy(slot.gameObject);
                yield return null;
            }
            foreach (var r in results) { Report.AppendLine(r); Debug.Log("[ESQ] " + r); }
            foreach (var b in body) b.GetComponent<NetworkObject>().Despawn();
        }
    }
}

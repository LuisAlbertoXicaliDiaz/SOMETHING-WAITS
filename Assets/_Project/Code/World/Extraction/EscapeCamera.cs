using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>
    /// Dibuja la cinemática final en cada equipo, guiada por <see cref="EscapeSequence.Elapsed"/> (máx 34 s).
    /// Planos: 1) escáner con el vial, 2) rellano con la criatura real corriendo, metiendo la garra por la rendija y golpeando,
    /// 3) dentro de la cabina (respiran, se sobresaltan y se miran; la abolladura crece y la luz falla),
    /// 4) subida rápida por el hueco con lámparas y cables pasando, 5) desde el fondo del hueco viendo la criatura entera y la cabina alejándose,
    /// 6) exterior bajo la lluvia donde el grupo sale andando (compañero ayudando a otro si son ≥2, mirando atrás si va solo, con hueco si faltó alguien),
    /// 7) remate lejano del edificio con una ventana roja y silueta moviéndose detrás del cristal.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed class EscapeCamera : MonoBehaviour
    {
        // Tiempos (s) de cada plano y de los sucesos (duración total 34 s, ≤ 38 s).
        public const float CabinAt = 3.2f, InsideAt = 9.2f, ShaftAt = 13.6f, PitAt = 17.4f, SurfaceAt = 20.8f, FinaleAt = 29.4f;
        public const float DoorsCloseFrom = 4.8f, DoorsCloseTo = 7.15f;
        public const float LungeFrom = 5.3f, LungeTo = 6.65f, ClawFrom = 6.45f, ClawTo = 7.10f;
        public const float RiseFrom = 13.0f, RiseTo = 21.2f, DoorsOpenFrom = 21.8f, DoorsOpenTo = 23.2f;
        public const float WalkOutFrom = 24.0f, WalkOutTo = 29.4f;
        public const float FinaleWindowAt = 30.8f;
        public static readonly float[] Bangs = { 7.25f, 9.6f, 10.6f, 11.7f, 12.5f };

        [SerializeField] private GameObject set;
        [SerializeField] private Transform cabin;
        [SerializeField] private Transform leftDoor, rightDoor;
        [SerializeField] private Transform[] slots = new Transform[0];
        [SerializeField] private Light cabinLight;
        [SerializeField] private Transform lunger;
        [SerializeField] private Transform watcher;
        [Tooltip("Copias visuales de las 6 criaturas en orden de MatchSetup.Creatures (lanzándose en el rellano).")]
        [SerializeField] private Transform[] lungers = new Transform[0];
        [Tooltip("Copias visuales de las 6 criaturas en orden de MatchSetup.Creatures (en el fondo del hueco).")]
        [SerializeField] private Transform[] watchers = new Transform[0];
        [SerializeField] private Transform rain;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Light finaleWindowLight;
        [SerializeField] private Renderer finaleWindowPane;
        [SerializeField] private Transform finaleSilhouette;
        [SerializeField] private float shaftHeight = 30f;
        [SerializeField] private float doorOpenX = 1.42f, doorClosedX = 0.48f;
        [SerializeField] private float rainSpan = 14f;
        [Tooltip("Orden en que se ocupan los huecos: centro delante primero.")]
        [SerializeField] private int[] slotOrder = { 1, 0, 2, 4, 3, 5 };

        private sealed class ActorRig
        {
            public GameObject Root;
            public Transform Slot;
            public int SlotIndex;
            public Transform Hips, Spine, Chest, Neck, Head;
            public Transform LeftUpperArm, LeftLowerArm, RightUpperArm, RightLowerArm;
            public Transform LeftUpperLeg, LeftLowerLeg, RightUpperLeg, RightLowerLeg;
            public Vector3 HipsRest;
            public Quaternion SpineRest, ChestRest, NeckRest, HeadRest;
            public Quaternion LUpperArmRest, LLowerArmRest, RUpperArmRest, RLowerArmRest;
            public Quaternion LUpperLegRest, LLowerLegRest, RUpperLegRest, RLowerLegRest;
        }

        private sealed class CreatureRig
        {
            public Transform Root;
            public Vector3 RestPos;
            public Quaternion RestRot;
            public Transform Hips, Spine, Chest, Neck, Head;
            public Transform LeftUpperArm, LeftLowerArm, RightUpperArm, RightLowerArm;
            public Transform LeftUpperLeg, LeftLowerLeg, RightUpperLeg, RightLowerLeg;
            public Vector3 HipsRest;
            public Quaternion SpineRest, ChestRest, NeckRest, HeadRest;
            public Quaternion LUpperArmRest, LLowerArmRest, RUpperArmRest, RLowerArmRest;
            public Quaternion LUpperLegRest, LLowerLegRest, RUpperLegRest, RLowerLegRest;
        }

        private Camera cam;
        private readonly List<ActorRig> actors = new();
        private CreatureRig activeLunger;
        private CreatureRig activeWatcher;
        private byte activeCreatureIndex;
        private int escapedCount;
        private int totalCount;
        private bool prepared;
        private int nextCue;
        private float lightFull = 1f;
        private float finaleLightFull = 4.5f;
        private Vector3 rainBase, finaleSilBase;
        private Quaternion leftRest, rightRest;

        public static Camera ActiveCamera { get; private set; }
        public static bool IsActive => ActiveCamera != null && ActiveCamera.enabled;
        public int Statues => actors.Count;
        public GameObject Set => set;
        public byte ActiveCreatureIndex => activeCreatureIndex;
        public Camera Camera => cam;

        /// <summary>Solo pruebas y capturas: fija el instante que se dibuja.</summary>
        public static float? PreviewTime { get; set; }
        /// <summary>Solo pruebas y capturas: fuerza cuántos personajes se muestran (1..6) clonando el local si no hay tantos clientes.</summary>
        public static int? PreviewPlayerCount { get; set; }
        /// <summary>Solo pruebas y capturas: fuerza el total de jugadores de la partida (para probar huecos de caídos).</summary>
        public static int? PreviewTotalCount { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveCamera = null;
            PreviewTime = null;
            PreviewPlayerCount = null;
            PreviewTotalCount = null;
        }

        private static readonly (float at, int clip, float volume)[] Cues =
        {
            (0.25f, 0, 0.55f),
            (1.2f, 1, 0.42f),
            (DoorsCloseFrom, 2, 0.78f),
            (7.25f, 3, 0.95f),
            (9.6f, 3, 0.88f),
            (10.6f, 3, 0.96f),
            (11.7f, 3, 0.85f),
            (12.5f, 3, 0.98f),
            (RiseFrom, 4, 0.88f),
            (PitAt + 0.55f, 7, 0.26f), // sonido suave de la criatura en el fondo (sin grito fuerte)
            (SurfaceAt, 5, 0.34f),
            (DoorsOpenFrom - 0.25f, 6, 0.65f),
            (DoorsOpenFrom, 2, 0.55f),
            (24.2f, 5, 0.34f),
            (27.2f, 5, 0.32f),
            (30.6f, 5, 0.28f),
        };

        private void Awake()
        {
            var go = new GameObject("EscapeCamera");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.depth = 10f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 160f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.020f, 0.032f, 1f);
            if (cabinLight != null) lightFull = cabinLight.intensity;
            if (finaleWindowLight != null) finaleLightFull = finaleWindowLight.intensity;
            if (rain != null) rainBase = rain.localPosition;
            if (finaleSilhouette != null) finaleSilBase = finaleSilhouette.localPosition;
            if (leftDoor != null) leftRest = leftDoor.localRotation;
            if (rightDoor != null) rightRest = rightDoor.localRotation;
            if (set != null) set.SetActive(false);
        }

        private void OnDestroy()
        {
            if (ActiveCamera == cam) ActiveCamera = null;
            Clear();
        }

        private void LateUpdate()
        {
            var seq = EscapeSequence.Instance;
            if (!EscapeSequence.IsPlaying || seq == null)
            {
                if (cam.enabled) cam.enabled = false;
                if (ActiveCamera == cam) ActiveCamera = null;
                if (prepared) Clear();
                return;
            }
            if (!prepared) Prepare(seq);
            if (!cam.enabled) cam.enabled = true;
            ActiveCamera = cam;
            float t = PreviewTime ?? seq.Elapsed;
            ApplyPose(t);
            if (PreviewTime.HasValue) return;
            while (nextCue < Cues.Length && t >= Cues[nextCue].at)
            {
                if (t - Cues[nextCue].at < 0.4f) Play(Cues[nextCue].clip, Cues[nextCue].volume);
                nextCue++;
            }
        }

        private void Play(int clip, float volume)
        {
            if (audioSource == null) return;
            AudioClip c = clip switch
            {
                0 => ProceduralSounds.ConsoleBeep,
                1 => ProceduralSounds.GeneratorStart,
                2 => ProceduralSounds.DoorSlide,
                3 => ProceduralSounds.MetalPanelHit,
                4 => ProceduralSounds.ElevatorRumble,
                5 => ProceduralSounds.Steam,
                6 => ProceduralSounds.ElevatorBell,
                7 => SoftCreatureClip(activeCreatureIndex),
                _ => null,
            };
            if (c != null) audioSource.PlayOneShot(c, volume);
        }

        private static AudioClip SoftCreatureClip(byte index)
        {
            string clipName = index switch
            {
                1 => "huesped_paso_1",
                2 => "observador_alerta",
                3 => "trepador_arrastre",
                4 => "residente_respiracion",
                5 => "cabrio_resoplido_1",
                _ => "rastreador_respiracion",
            };
            return SoundFiles.Get(clipName) ?? ProceduralSounds.DistantClang;
        }

        /// <summary>Monta el decorado, la criatura elegida por el host y los personajes que escaparon.</summary>
        public void Prepare(EscapeSequence seq)
        {
            Clear();
            prepared = true;
            nextCue = 0;
            if (set != null) set.SetActive(true);

            activeCreatureIndex = seq != null ? seq.CreatureIndex : (byte)0;
            ActivateCreature(activeCreatureIndex);

            var nm = NetworkManager.Singleton;
            var templates = new List<Transform>();
            if (seq != null && nm != null)
            {
                for (int i = 0; i < seq.EscapedCount && templates.Count < slots.Length; i++)
                {
                    var player = nm.SpawnManager.GetPlayerNetworkObject(seq.EscapedAt(i));
                    if (player != null) templates.Add(player.transform);
                }
            }

            if (PreviewPlayerCount.HasValue && templates.Count > 0)
            {
                int target = Mathf.Clamp(PreviewPlayerCount.Value, 1, slots.Length);
                while (templates.Count > target) templates.RemoveAt(templates.Count - 1);
                while (templates.Count < target) templates.Add(templates[0]);
            }

            escapedCount = templates.Count;
            totalCount = PreviewTotalCount ?? (seq != null ? seq.TotalPlayersAtEscape : escapedCount);
            if (totalCount < escapedCount) totalCount = escapedCount;

            for (int i = 0; i < templates.Count && i < slots.Length; i++)
            {
                int slotIdx = slotOrder[Mathf.Min(i, slotOrder.Length - 1)];
                var actor = BuildActor(templates[i], slots[slotIdx], slotIdx);
                if (actor != null) actors.Add(actor);
            }
        }

        private void ActivateCreature(byte idx)
        {
            DeactivateAllCreatures();
            Transform l = lungers != null && lungers.Length > 0 ? lungers[Mathf.Clamp(idx, 0, lungers.Length - 1)] : lunger;
            Transform w = watchers != null && watchers.Length > 0 ? watchers[Mathf.Clamp(idx, 0, watchers.Length - 1)] : watcher;
            activeLunger = l != null ? CaptureCreatureRig(l) : null;
            activeWatcher = w != null ? CaptureCreatureRig(w) : null;
        }

        private void DeactivateAllCreatures()
        {
            if (activeLunger != null) RestoreCreatureRig(activeLunger);
            if (activeWatcher != null) RestoreCreatureRig(activeWatcher);
            activeLunger = null;
            activeWatcher = null;
            if (lungers != null) foreach (var t in lungers) if (t != null) t.gameObject.SetActive(false);
            if (watchers != null) foreach (var t in watchers) if (t != null) t.gameObject.SetActive(false);
            if (lunger != null) lunger.gameObject.SetActive(false);
            if (watcher != null) watcher.gameObject.SetActive(false);
        }

        private static ActorRig BuildActor(Transform player, Transform slot, int slotIdx)
        {
            var model = player.Find("Character");
            if (model == null || slot == null) return null;
            var copy = Instantiate(model.gameObject, slot, false);
            copy.name = "Figura_" + player.name + "_" + slotIdx;
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.identity;
            foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(b);
            var from = model.GetComponentsInChildren<Renderer>(true);
            var to = copy.GetComponentsInChildren<Renderer>(true);
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < to.Length; i++)
            {
                if (i < from.Length)
                {
                    from[i].GetPropertyBlock(block);
                    to[i].SetPropertyBlock(block);
                }
                to[i].enabled = true;
                to[i].forceRenderingOff = false;
                to[i].shadowCastingMode = ShadowCastingMode.On;
                if (to[i] is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            }

            var rig = new ActorRig
            {
                Root = copy,
                Slot = slot,
                SlotIndex = slotIdx,
                Hips = FindBone(copy.transform, "Hips"),
                Spine = FindBone(copy.transform, "Spine"),
                Chest = FindBone(copy.transform, "Chest"),
                Neck = FindBone(copy.transform, "Neck"),
                Head = FindBone(copy.transform, "Head"),
                LeftUpperArm = FindBone(copy.transform, "LeftUpperArm"),
                LeftLowerArm = FindBone(copy.transform, "LeftLowerArm"),
                RightUpperArm = FindBone(copy.transform, "RightUpperArm"),
                RightLowerArm = FindBone(copy.transform, "RightLowerArm"),
                LeftUpperLeg = FindBone(copy.transform, "LeftUpperLeg"),
                LeftLowerLeg = FindBone(copy.transform, "LeftLowerLeg"),
                RightUpperLeg = FindBone(copy.transform, "RightUpperLeg"),
                RightLowerLeg = FindBone(copy.transform, "RightLowerLeg"),
            };
            if (rig.Hips != null) rig.HipsRest = rig.Hips.localPosition;
            rig.SpineRest = RestOf(rig.Spine);
            rig.ChestRest = RestOf(rig.Chest);
            rig.NeckRest = RestOf(rig.Neck);
            rig.HeadRest = RestOf(rig.Head);
            rig.LUpperArmRest = RestOf(rig.LeftUpperArm);
            rig.LLowerArmRest = RestOf(rig.LeftLowerArm);
            rig.RUpperArmRest = RestOf(rig.RightUpperArm);
            rig.RLowerArmRest = RestOf(rig.RightLowerArm);
            rig.LUpperLegRest = RestOf(rig.LeftUpperLeg);
            rig.LLowerLegRest = RestOf(rig.LeftLowerLeg);
            rig.RUpperLegRest = RestOf(rig.RightUpperLeg);
            rig.RLowerLegRest = RestOf(rig.RightLowerLeg);
            return rig;
        }

        private static CreatureRig CaptureCreatureRig(Transform root)
        {
            var rig = new CreatureRig
            {
                Root = root,
                RestPos = root.localPosition,
                RestRot = root.localRotation,
                Hips = FindBone(root, "Hips", "Pelvis"),
                Spine = FindBone(root, "Spine"),
                Chest = FindBone(root, "Chest", "Torso"),
                Neck = FindBone(root, "Neck"),
                Head = FindBone(root, "Head"),
                LeftUpperArm = FindBone(root, "LeftUpperArm", "LeftShoulder", "FrontLeftUpper"),
                LeftLowerArm = FindBone(root, "LeftLowerArm", "FrontLeftLower"),
                RightUpperArm = FindBone(root, "RightUpperArm", "RightShoulder", "FrontRightUpper"),
                RightLowerArm = FindBone(root, "RightLowerArm", "FrontRightLower"),
                LeftUpperLeg = FindBone(root, "LeftUpperLeg", "BackLeftUpper", "LeftThigh"),
                LeftLowerLeg = FindBone(root, "LeftLowerLeg", "BackLeftLower", "LeftShin"),
                RightUpperLeg = FindBone(root, "RightUpperLeg", "BackRightUpper", "RightThigh"),
                RightLowerLeg = FindBone(root, "RightLowerLeg", "BackRightLower", "RightShin"),
            };
            if (rig.Hips != null) rig.HipsRest = rig.Hips.localPosition;
            rig.SpineRest = RestOf(rig.Spine);
            rig.ChestRest = RestOf(rig.Chest);
            rig.NeckRest = RestOf(rig.Neck);
            rig.HeadRest = RestOf(rig.Head);
            rig.LUpperArmRest = RestOf(rig.LeftUpperArm);
            rig.LLowerArmRest = RestOf(rig.LeftLowerArm);
            rig.RUpperArmRest = RestOf(rig.RightUpperArm);
            rig.RLowerArmRest = RestOf(rig.RightLowerArm);
            rig.LUpperLegRest = RestOf(rig.LeftUpperLeg);
            rig.LLowerLegRest = RestOf(rig.LeftLowerLeg);
            rig.RUpperLegRest = RestOf(rig.RightUpperLeg);
            rig.RLowerLegRest = RestOf(rig.RightLowerLeg);
            return rig;
        }

        private static void RestoreCreatureRig(CreatureRig rig)
        {
            if (rig == null || rig.Root == null) return;
            rig.Root.localPosition = rig.RestPos;
            rig.Root.localRotation = rig.RestRot;
            if (rig.Hips != null) rig.Hips.localPosition = rig.HipsRest;
            SetRot(rig.Spine, rig.SpineRest);
            SetRot(rig.Chest, rig.ChestRest);
            SetRot(rig.Neck, rig.NeckRest);
            SetRot(rig.Head, rig.HeadRest);
            SetRot(rig.LeftUpperArm, rig.LUpperArmRest);
            SetRot(rig.LeftLowerArm, rig.LLowerArmRest);
            SetRot(rig.RightUpperArm, rig.RUpperArmRest);
            SetRot(rig.RightLowerArm, rig.RLowerArmRest);
            SetRot(rig.LeftUpperLeg, rig.LUpperLegRest);
            SetRot(rig.LeftLowerLeg, rig.LLowerLegRest);
            SetRot(rig.RightUpperLeg, rig.RUpperLegRest);
            SetRot(rig.RightLowerLeg, rig.RLowerLegRest);
        }

        private static Quaternion RestOf(Transform t) => t != null ? t.localRotation : Quaternion.identity;
        private static void SetRot(Transform t, Quaternion q) { if (t != null) t.localRotation = q; }

        private static Transform FindBone(Transform root, params string[] names)
        {
            if (root == null) return null;
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int n = 0; n < names.Length; n++)
            {
                string key = names[n];
                for (int i = 0; i < all.Length; i++)
                    if (all[i].name.Equals(key, System.StringComparison.OrdinalIgnoreCase)) return all[i];
            }
            for (int n = 0; n < names.Length; n++)
            {
                string key = names[n];
                for (int i = 0; i < all.Length; i++)
                    if (all[i].name.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0) return all[i];
            }
            return null;
        }

        /// <summary>Recoge todo el decorado y destruye figuras temporales (llamado al terminar o al omitir por votación).</summary>
        public void Clear()
        {
            foreach (var a in actors) if (a.Root != null) Destroy(a.Root);
            actors.Clear();
            DeactivateAllCreatures();
            if (finaleWindowLight != null) finaleWindowLight.enabled = false;
            if (finaleWindowPane != null) finaleWindowPane.enabled = false;
            if (finaleSilhouette != null)
            {
                finaleSilhouette.localPosition = finaleSilBase;
                finaleSilhouette.gameObject.SetActive(false);
            }
            if (cabinLight != null) cabinLight.intensity = lightFull;
            if (leftDoor != null) leftDoor.localRotation = leftRest;
            if (rightDoor != null) rightDoor.localRotation = rightRest;
            if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
            prepared = false;
            if (set != null) set.SetActive(false);
        }

        /// <summary>Coloca cámara, puertas, criatura, personajes y remate para el instante <paramref name="t"/>.</summary>
        public void ApplyPose(float t)
        {
            if (set == null) return;
            var root = set.transform;
            float motion = AccessibilityPreferences.MotionScale;

            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RiseFrom, RiseTo, t));
            float lurch = t > RiseFrom && t < RiseFrom + 0.55f ? Mathf.Sin((t - RiseFrom) * 38f) * 0.03f * motion * (1f - (t - RiseFrom) / 0.55f) : 0f;
            float shaftVib = t >= ShaftAt && t < PitAt ? Mathf.Sin(t * 28f) * 0.015f * motion : 0f;
            cabin.localPosition = new Vector3(0f, rise * shaftHeight + lurch + shaftVib, 0f);

            // Puertas: se cierran hasta dejar una rendija donde entra la garra (6,45–7,10 s), la empujan fuera y se cierran del todo.
            float open;
            if (t < DoorsOpenFrom)
            {
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsCloseFrom, 6.55f, t));
                float clampGap = t < ClawTo ? Mathf.Lerp(1f, 0.14f, close) : Mathf.Lerp(0.14f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClawTo, DoorsCloseTo, t)));
                open = clampGap;
            }
            else
            {
                open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DoorsOpenFrom, DoorsOpenTo, t));
            }

            float jolt = 0f, dent = 0f;
            foreach (float b in Bangs)
            {
                if (t < b) break;
                dent += 1f;
                jolt = Mathf.Max(jolt, Mathf.Exp(-(t - b) * 8.5f));
            }
            float x = Mathf.Lerp(doorClosedX, doorOpenX, open);
            float push = jolt * 0.075f + dent * 0.012f; // abolladura claramente creciente con cada golpe
            leftDoor.localPosition = new Vector3(-x, 0f, push);
            rightDoor.localPosition = new Vector3(x, 0f, push * 0.85f);
            leftDoor.localRotation = leftRest * Quaternion.Euler(-dent * 0.9f - jolt * 2.1f, 0f, 0f);
            rightDoor.localRotation = rightRest * Quaternion.Euler(-dent * 0.75f - jolt * 1.7f, 0f, 0f);

            // Luz de cabina: falla con golpes y arranque, suave si ReduceFlicker.
            if (cabinLight != null)
            {
                bool unsteady = jolt > 0.18f || (t > RiseFrom && t < RiseFrom + 0.65f);
                float flicker = !unsteady
                    ? 1f
                    : AccessibilityPreferences.ReduceFlicker
                        ? Mathf.Lerp(0.55f, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2.2f))
                        : (Mathf.PerlinNoise(t * 28f, 0.3f) > 0.42f ? 1f : 0.18f);
                cabinLight.intensity = lightFull * flicker;
            }

            // Criatura en el rellano (corre, mete garra por la rendija, golpe) y en el foso (mira hacia arriba).
            AnimateLunger(t);
            AnimateWatcher(t);

            // Personajes (respiran, se sobresaltan, se miran dentro; salen andando a la lluvia fuera).
            AnimateActors(t, jolt);

            // Remate final: luz roja en ventana superior + silueta que cruza detrás del cristal.
            bool finaleRed = t >= FinaleWindowAt;
            float redAlpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleWindowAt, FinaleWindowAt + 0.65f, t));
            if (finaleWindowPane != null) finaleWindowPane.enabled = finaleRed;
            if (finaleWindowLight != null)
            {
                finaleWindowLight.enabled = finaleRed;
                float pulse = AccessibilityPreferences.ReduceFlicker ? 1f : (0.92f + 0.08f * Mathf.Sin(t * 3.5f));
                finaleWindowLight.intensity = finaleLightFull * redAlpha * pulse;
            }
            if (finaleSilhouette != null)
            {
                finaleSilhouette.gameObject.SetActive(finaleRed);
                if (finaleRed)
                {
                    float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleWindowAt + 0.25f, FinaleWindowAt + 2.3f, t));
                    finaleSilhouette.localPosition = finaleSilBase + new Vector3(Mathf.Lerp(-0.18f, 0.52f, slide), 0f, 0f);
                }
            }

            if (rain != null) rain.localPosition = rainBase + Vector3.down * Mathf.Repeat(t * 11f, rainSpan);

            // ---- Planos de cámara ----
            Vector3 pos, look, up = Vector3.up;
            float fov;
            float shake = 0f;
            if (t < CabinAt)
            {
                // 1. Escáner con el vial.
                var scanner = ScannerAnchor();
                float u = t / CabinAt;
                if (scanner != null)
                {
                    pos = scanner.TransformPoint(new Vector3(Mathf.Lerp(0.55f, 0.35f, u), 1.55f, Mathf.Lerp(1.15f, 0.85f, u)));
                    look = scanner.TransformPoint(new Vector3(-0.04f, 1.06f, 0f));
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                    cam.fieldOfView = 46f;
                    return;
                }
                pos = new Vector3(0.6f, 1.5f, -3.6f);
                look = new Vector3(0f, 1.2f, 1.2f);
                fov = 50f;
            }
            else if (t < InsideAt)
            {
                // 2. Rellano cerrado (sin vacío azul): puertas cerrándose, criatura corriendo, garra en la rendija y golpe.
                float u = Mathf.InverseLerp(CabinAt, InsideAt, t);
                pos = Vector3.Lerp(new Vector3(1.15f, 1.52f, -4.5f), new Vector3(0.62f, 1.42f, -3.15f), Mathf.SmoothStep(0f, 1f, u));
                look = new Vector3(-0.05f, 1.22f, 0.4f);
                fov = 52f;
                shake = t > Bangs[0] ? Mathf.Exp(-(t - Bangs[0]) * 6f) : 0f;
            }
            else if (t < ShaftAt)
            {
                // 3. Dentro de la cabina: golpes abollan las puertas, personajes reaccionan y se miran, cabina arranca.
                pos = new Vector3(1.22f, 1.88f, 2.48f) + cabin.localPosition;
                look = new Vector3(-0.18f, 1.22f, 0.15f) + cabin.localPosition;
                fov = 62f;
                shake = jolt * 1.15f + (t > RiseFrom ? 0.25f : 0f);
            }
            else if (t < PitAt)
            {
                // 4. Subida por el hueco: acompaña a la cabina desde arriba-delante para ver lámparas y cables pasar rápido.
                float cy = cabin.localPosition.y;
                pos = new Vector3(0.75f, cy + 5.6f, 0.72f);
                look = new Vector3(-0.15f, cy + 1.8f, 1.95f);
                fov = 68f;
                shake = 0.28f;
            }
            else if (t < SurfaceAt)
            {
                // 5. Desde el fondo del hueco (plano limpio, sin pared tapando): criatura entera mirando subir la cabina.
                float creatureEyeY = activeCreatureIndex == 3 ? -0.45f : 0.15f; // Trepador más bajo
                pos = new Vector3(1.12f, -0.78f, 2.52f);
                look = new Vector3(-0.05f, creatureEyeY + 0.55f, 0.95f);
                fov = 66f;
            }
            else if (t < FinaleAt)
            {
                // 6. Fuera bajo la lluvia: puertas abren, silencio y el grupo sale andando.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SurfaceAt, FinaleAt, t));
                pos = Vector3.Lerp(new Vector3(2.35f, shaftHeight + 1.45f, -7.8f), new Vector3(2.65f, shaftHeight + 1.55f, -9.2f), u);
                look = Vector3.Lerp(new Vector3(0f, shaftHeight + 1.35f, 0.6f), new Vector3(0f, shaftHeight + 1.25f, -3.2f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WalkOutFrom, FinaleAt, t)));
                fov = 52f;
            }
            else
            {
                // 7. Remate: edificio desde lejos bajo la lluvia; se enciende luz roja en la ventana y algo se mueve detrás.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FinaleAt, 34f, t));
                pos = Vector3.Lerp(new Vector3(4.2f, shaftHeight + 3.4f, -18.5f), new Vector3(3.6f, shaftHeight + 4.1f, -16.8f), u);
                look = new Vector3(1.4f, shaftHeight + 5.5f, 0.5f);
                fov = 44f;
            }

            pos = root.TransformPoint(pos);
            look = root.TransformPoint(look);
            var rot = Quaternion.LookRotation(look - pos, root.TransformDirection(up));
            float effectiveShake = shake * motion;
            if (effectiveShake > 0f)
                rot *= Quaternion.Euler((Mathf.PerlinNoise(t * 25f, 1f) - 0.5f) * 3f * effectiveShake, (Mathf.PerlinNoise(1f, t * 25f) - 0.5f) * 3f * effectiveShake, 0f);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
        }

        private void AnimateLunger(float t)
        {
            if (activeLunger == null || activeLunger.Root == null) return;
            bool show = t >= LungeFrom && t < InsideAt;
            if (activeLunger.Root.gameObject.activeSelf != show) activeLunger.Root.gameObject.SetActive(show);
            if (!show) return;

            RestoreCreatureRig(activeLunger);
            float runU = Mathf.Clamp01(Mathf.InverseLerp(LungeFrom, LungeTo, t));
            Vector3 startPos = activeLunger.RestPos;
            Vector3 doorPos = new Vector3(0.06f, 0f, -0.78f);
            Vector3 pushBackPos = new Vector3(0.06f, 0f, -1.05f);

            if (t < ClawFrom)
            {
                // Corre hacia las puertas moviendo patas y brazos.
                activeLunger.Root.localPosition = Vector3.Lerp(startPos, doorPos, runU * runU);
                activeLunger.Root.localRotation = Quaternion.Slerp(activeLunger.RestRot, Quaternion.Euler(0f, 4f, 0f), runU);
                float stride = Mathf.Sin((t - LungeFrom) * 16f);
                if (activeLunger.Hips != null) activeLunger.Hips.localPosition = activeLunger.HipsRest + Vector3.up * (Mathf.Abs(stride) * 0.08f);
                MulRot(activeLunger.Spine, activeLunger.SpineRest, Quaternion.Euler(18f, 0f, 0f));
                MulRot(activeLunger.LeftUpperLeg, activeLunger.LUpperLegRest, Quaternion.Euler(stride * 36f, 0f, 0f));
                MulRot(activeLunger.RightUpperLeg, activeLunger.RUpperLegRest, Quaternion.Euler(-stride * 36f, 0f, 0f));
                MulRot(activeLunger.LeftLowerLeg, activeLunger.LLowerLegRest, Quaternion.Euler(Mathf.Max(0f, -stride) * 40f, 0f, 0f));
                MulRot(activeLunger.RightLowerLeg, activeLunger.RLowerLegRest, Quaternion.Euler(Mathf.Max(0f, stride) * 40f, 0f, 0f));
                MulRot(activeLunger.LeftUpperArm, activeLunger.LUpperArmRest, Quaternion.Euler(-stride * 30f - 18f, 0f, 0f));
                MulRot(activeLunger.RightUpperArm, activeLunger.RUpperArmRest, Quaternion.Euler(stride * 30f - 18f, 0f, 0f));
            }
            else if (t < ClawTo)
            {
                // Mete la garra/brazo derecho por la rendija antes de que las puertas la empujen fuera.
                float u = Mathf.InverseLerp(ClawFrom, ClawTo, t);
                float reach = Mathf.Sin(u * Mathf.PI); // entra y las puertas la empujan fuera
                activeLunger.Root.localPosition = Vector3.Lerp(doorPos, new Vector3(0.04f, 0f, -0.58f), reach);
                activeLunger.Root.localRotation = Quaternion.Euler(0f, -8f * reach, 0f);
                MulRot(activeLunger.Spine, activeLunger.SpineRest, Quaternion.Euler(24f, 12f * reach, 0f));
                MulRot(activeLunger.RightUpperArm, activeLunger.RUpperArmRest, Quaternion.Euler(-92f * reach - 20f, -14f * reach, 0f));
                MulRot(activeLunger.RightLowerArm, activeLunger.RLowerArmRest, Quaternion.Euler(-22f * reach, 0f, 0f));
                MulRot(activeLunger.LeftUpperArm, activeLunger.LUpperArmRest, Quaternion.Euler(-48f, 12f, 0f));
            }
            else
            {
                // Golpe contra las puertas ya cerradas.
                float slam = Mathf.Exp(-Mathf.Max(0f, t - Bangs[0]) * 7f);
                activeLunger.Root.localPosition = Vector3.Lerp(pushBackPos, doorPos, slam);
                activeLunger.Root.localRotation = Quaternion.Euler(0f, 2f, 0f);
                MulRot(activeLunger.Spine, activeLunger.SpineRest, Quaternion.Euler(14f + 16f * slam, 0f, 0f));
                MulRot(activeLunger.LeftUpperArm, activeLunger.LUpperArmRest, Quaternion.Euler(-75f * slam - 25f, 0f, 0f));
                MulRot(activeLunger.RightUpperArm, activeLunger.RUpperArmRest, Quaternion.Euler(-75f * slam - 25f, 0f, 0f));
            }
        }

        private void AnimateWatcher(float t)
        {
            if (activeWatcher == null || activeWatcher.Root == null) return;
            bool show = t >= PitAt && t < SurfaceAt;
            if (activeWatcher.Root.gameObject.activeSelf != show) activeWatcher.Root.gameObject.SetActive(show);
            if (!show) return;

            RestoreCreatureRig(activeWatcher);
            float breathe = Mathf.Sin(t * 2.2f);
            MulRot(activeWatcher.Chest, activeWatcher.ChestRest, Quaternion.Euler(-10f + breathe * 2.5f, 0f, 0f));
            MulRot(activeWatcher.Neck, activeWatcher.NeckRest, Quaternion.Euler(-16f, 0f, 0f));
            MulRot(activeWatcher.Head, activeWatcher.HeadRest, Quaternion.Euler(-26f + breathe * 1.5f, Mathf.Sin(t * 0.9f) * 6f, 0f));
        }

        private void AnimateActors(float t, float jolt)
        {
            bool walkingOut = t >= WalkOutFrom;
            float walkU = Mathf.Clamp01(Mathf.InverseLerp(WalkOutFrom, WalkOutTo, t));
            bool hasMissing = totalCount > escapedCount;

            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (a.Root == null) continue;

                // Reiniciar pose base antes de aplicar el fotograma.
                a.Root.transform.localPosition = Vector3.zero;
                a.Root.transform.localRotation = Quaternion.identity;
                if (a.Hips != null) a.Hips.localPosition = a.HipsRest;
                SetRot(a.Spine, a.SpineRest);
                SetRot(a.Chest, a.ChestRest);
                SetRot(a.Neck, a.NeckRest);
                SetRot(a.Head, a.HeadRest);
                SetRot(a.LeftUpperArm, a.LUpperArmRest);
                SetRot(a.LeftLowerArm, a.LLowerArmRest);
                SetRot(a.RightUpperArm, a.RUpperArmRest);
                SetRot(a.RightLowerArm, a.RLowerArmRest);
                SetRot(a.LeftUpperLeg, a.LUpperLegRest);
                SetRot(a.LeftLowerLeg, a.LLowerLegRest);
                SetRot(a.RightUpperLeg, a.RUpperLegRest);
                SetRot(a.RightLowerLeg, a.RLowerLegRest);

                float phase = i * 1.37f;
                float breathe = Mathf.Sin(t * 2.4f + phase);

                if (!walkingOut)
                {
                    // Dentro de la cabina: respiran, se sobresaltan con cada golpe y se miran entre ellos.
                    float flinch = jolt;
                    MulRot(a.Chest, a.ChestRest, Quaternion.Euler(breathe * 2.2f - flinch * 9f, 0f, 0f));
                    float glance = actors.Count > 1 ? Mathf.Sin(t * 0.85f + phase) * 22f * (1f - flinch) : 0f;
                    MulRot(a.Head, a.HeadRest, Quaternion.Euler(-flinch * 7f, glance, 0f));
                    MulRot(a.LeftUpperArm, a.LUpperArmRest, Quaternion.Euler(-flinch * 22f, 0f, flinch * 10f));
                    MulRot(a.RightUpperArm, a.RUpperArmRest, Quaternion.Euler(-flinch * 22f, 0f, -flinch * 10f));
                    continue;
                }

                // Fuera en la lluvia: la fila delantera sale primero, se estrecha al cruzar el umbral y se abre en el muelle (sin rozar marco ni solaparse con 6).
                bool backRow = a.SlotIndex >= 3;
                float delay = (backRow ? 0.65f : 0f) + (a.SlotIndex % 3) * 0.12f;
                float myWalk = Mathf.Clamp01(Mathf.InverseLerp(WalkOutFrom + delay, WalkOutTo, t));

                // Si faltó alguien y son 2+, desplazamos ligeramente la formación lateral para que quede un hueco visible.
                float lateralGap = hasMissing && i == 0 ? -0.35f : 0f;
                // Si salieron ≥2, actor 0 y actor 1 caminan juntos (actor 1 ayuda a actor 0).
                bool beingHelped = actors.Count >= 2 && i == 0;
                bool helping = actors.Count >= 2 && i == 1;
                float distance = beingHelped || helping ? 4.4f * myWalk : 4.8f * myWalk;

                // En el umbral (distance cerca de 1..2 m) cerramos un poco los laterales; al salir al muelle los abrimos.
                float slotX = a.Slot != null ? a.Slot.localPosition.x : 0f;
                float doorPass = Mathf.Exp(-Mathf.Pow((distance - 1.25f) * 1.2f, 2f));
                float spreadOut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.0f, 4.2f, distance));
                float xAdjust = -slotX * 0.24f * doorPass + slotX * 0.28f * spreadOut;

                Vector3 slotOffset = new Vector3(lateralGap - xAdjust, 0f, distance);
                if (helping) slotOffset.x += 0.34f * Mathf.SmoothStep(0f, 1f, myWalk * 2f); // se acerca al hombro del compañero
                a.Root.transform.localPosition = slotOffset;

                // Solo: al salir se frena al final y mira atrás hacia el ascensor.
                bool soloLookBack = actors.Count == 1 && t > WalkOutFrom + 2.4f;
                float lookBack = soloLookBack ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WalkOutFrom + 2.4f, WalkOutFrom + 3.8f, t)) : 0f;
                float strideAmp = soloLookBack ? (1f - lookBack) : (myWalk > 0.01f && myWalk < 0.99f ? 1f : 0f);
                float stride = Mathf.Sin((t - WalkOutFrom) * 6.4f + phase) * strideAmp;

                if (a.Hips != null) a.Hips.localPosition = a.HipsRest + Vector3.up * (Mathf.Abs(stride) * 0.045f);
                MulRot(a.LeftUpperLeg, a.LUpperLegRest, Quaternion.Euler(stride * 24f, 0f, 0f));
                MulRot(a.RightUpperLeg, a.RUpperLegRest, Quaternion.Euler(-stride * 24f, 0f, 0f));
                MulRot(a.LeftLowerLeg, a.LLowerLegRest, Quaternion.Euler(Mathf.Max(0f, -stride) * 26f, 0f, 0f));
                MulRot(a.RightLowerLeg, a.RLowerLegRest, Quaternion.Euler(Mathf.Max(0f, stride) * 26f, 0f, 0f));

                if (beingHelped)
                {
                    MulRot(a.Spine, a.SpineRest, Quaternion.Euler(10f, 0f, -8f));
                    MulRot(a.LeftUpperArm, a.LUpperArmRest, Quaternion.Euler(-38f, 0f, 28f));
                }
                else if (helping)
                {
                    MulRot(a.Spine, a.SpineRest, Quaternion.Euler(6f, 0f, 6f));
                    MulRot(a.RightUpperArm, a.RUpperArmRest, Quaternion.Euler(-46f, 0f, -32f));
                    MulRot(a.RightLowerArm, a.RLowerArmRest, Quaternion.Euler(-25f, 0f, 0f));
                }
                else
                {
                    MulRot(a.LeftUpperArm, a.LUpperArmRest, Quaternion.Euler(-stride * 18f, 0f, 0f));
                    MulRot(a.RightUpperArm, a.RUpperArmRest, Quaternion.Euler(stride * 18f, 0f, 0f));
                }

                if (soloLookBack)
                {
                    MulRot(a.Chest, a.ChestRest, Quaternion.Euler(0f, 45f * lookBack, 0f));
                    MulRot(a.Head, a.HeadRest, Quaternion.Euler(0f, 75f * lookBack, 0f));
                }
            }
        }

        private static void MulRot(Transform t, Quaternion rest, Quaternion delta)
        {
            if (t != null) t.localRotation = rest * delta;
        }

        private static Transform ScannerAnchor()
        {
            foreach (var p in FindObjectsByType<NetworkScanner>(FindObjectsInactive.Exclude)) return p.transform;
            return null;
        }
    }
}

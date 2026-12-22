using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>
    /// El Residente dentro de la pared (D-22). La posición, el estado y los golpes son los de siempre y los decide el host; cada
    /// equipo dibuja el bulto en la pared más cercana. Al atacar, el host fija de qué pared sale y hacia dónde, igual para todos.
    /// </summary>
    [DefaultExecutionOrder(105)] // después de su animador, antes del susto
    public sealed class ResidentWallBody : NetworkBehaviour, IWallDweller
    {
        private const int Chest = (int)ResidentBone.Chest, Head = (int)ResidentBone.Head, Left = (int)ResidentBone.LeftUpperArm, Right = (int)ResidentBone.RightUpperArm;
        private const float SearchRadius = 4.5f, SinkSeconds = 0.35f, BackSeconds = 0.75f, RiseSeconds = 1.05f, ReturnSeconds = 1.1f, DoorStep = 0.75f;

        /// <summary>Medio cuerpo: Push, Out, Back. Salida completa: Burst, Rise, Loose, Return.</summary>
        private enum Phase { Inside, Push, Out, Back, Burst, Rise, Loose, Return }

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private ResidentAnimator animator;
        [SerializeField] private ResidentJumpscare scare;
        [SerializeField] private SkinnedMeshRenderer skin;
        [SerializeField] private CapsuleCollider body;
        [SerializeField] private WallPatches patches;
        [SerializeField] private Mesh faceMesh;
        [SerializeField] private Material sealedFace, openFace, dark;

        /// <summary>De dónde sale y hacia dónde: trozo de pared, desplazamiento, y punto al que apunta (x, z).</summary>
        private readonly NetworkVariable<Vector4> lunge = new(new Vector4(-1f, 0f, 0f, 0f), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Dentro, reventando la pared o suelta. Quien se conecta tarde la ve donde toca.</summary>
        private readonly NetworkVariable<byte> stage = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private ResidentDefinition d;
        private BoneRig rig;
        private Transform frame, hole, cracks;
        private readonly List<(Transform body, Vector3 at, Quaternion turn)> shards = new();
        private WallBulge bulge;
        private MeshRenderer sealedSkin, openSkin;
        private MaterialPropertyBlock tear;
        private AudioSource scrape, impact;
        private AudioLowPassFilter muffle;
        private Phase phase;
        private float phaseTime, amount, crawl, way, nextSearch, faceTime, nextDoor, nextPass;
        private byte shownStage;
        private int door = -1;
        private Vector3 bodyRest, doorAt;
        private Transform[] bones;
        private Quaternion[] walking, leaning;
        private int current = -1, wanted = -1;
        private float shift;
        private bool aimLocked;
        private Vector3 lastSpot;

        /// <summary>Pruebas del Residente que anda por los pasillos.</summary>
        public static bool ForceOff { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFlags() => ForceOff = false;

        public bool Active { get; private set; }
        public bool IsInside => phase is Phase.Inside or Phase.Push or Phase.Burst;
        public bool IsLoose => Active && IsSpawned && stage.Value == (byte)ResidentBrain.WallStage.Loose;
        /// <summary>Pruebas y capturas.</summary>
        public float Bulge => bulge != null ? bulge.Peak : 0f;
        public bool HasWall => current >= 0;
        public string Describe => $"{phase} {phaseTime:0.00}s bulto {amount:0.00}/{Bulge:0.00} piel {skin.enabled}/{skin.forceRenderingOff} caderas {frame.InverseTransformPoint(animator.Bone(ResidentBone.Hips).position)} cabeza {frame.InverseTransformPoint(animator.Bone(ResidentBone.Head).position)} estado {agent.State}";
        public Vector3 WallPoint => current < 0 ? transform.position : Spot(current, shift);
        public Vector3 WallOut => current < 0 ? transform.forward : patches.All[current].Out;

        private Vector3 Spot(int index, float along) => patches.All[index].Point + patches.All[index].Along * along;

        private void Awake()
        {
            d = agent.Definition as ResidentDefinition;
            Active = !ForceOff && d != null && d.LivesInWall && patches != null && patches.All.Length > 0 && patches.Scene == SceneManager.GetActiveScene().name;
            if (!Active) { enabled = false; return; }
            frame = new GameObject("Residente en la pared").transform;
            frame.SetPositionAndRotation(transform.position, transform.rotation);
            bones = new Transform[(int)ResidentBone.RightFoot + 1];
            for (int i = 0; i < bones.Length; i++) bones[i] = animator.Bone((ResidentBone)i);
            rig = new BoneRig(frame, bones);
            walking = new Quaternion[bones.Length];
            leaning = new Quaternion[bones.Length];
            animator.enabled = false;
            BuildFace(bones[Head]);
            bulge = new GameObject("Bulto", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<WallBulge>();
            BuildHole();
            scrape = Source(9f, true);
            scrape.clip = ResidentSounds.Scrape;
            scrape.volume = 0f;
            scrape.Play();
            impact = Source(26f, false);
            muffle = bones[Head].gameObject.AddComponent<AudioLowPassFilter>();
            agent.Acted += OnActed;
            skin.enabled = false;
            body.enabled = false;
            bodyRest = body.center;
        }

        public override void OnDestroy()
        {
            if (agent != null) agent.Acted -= OnActed;
            if (frame != null) Destroy(frame.gameObject);
            if (bulge != null) Destroy(bulge.gameObject);
            base.OnDestroy();
        }

        private AudioSource Source(float reach, bool loop)
        {
            var s = new GameObject("Sonido").AddComponent<AudioSource>();
            s.transform.SetParent(frame, false);
            s.transform.localPosition = new Vector3(0f, 1.4f, 0.2f);
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1f;
            s.maxDistance = reach;
            s.dopplerLevel = 0f;
            s.playOnAwake = false;
            s.loop = loop;
            return s;
        }

        // ---------------- Salida completa (host) ----------------

        public bool TryGetDoor(out Vector3 at)
        {
            at = doorAt;
            if (phase == Phase.Loose)
            {
                if (Time.time < nextDoor) return door >= 0;
                nextDoor = Time.time + 0.25f;
                door = Nearest(transform.position, 14f);
                if (door >= 0 && !Doorway(door, 0f, out doorAt)) door = -1;
                at = doorAt;
                return door >= 0;
            }
            door = -1;
            if (phase != Phase.Inside || current < 0 || current != wanted || amount < 0.6f || !Doorway(current, shift, out doorAt)) return false;
            at = doorAt;
            door = current;
            return true;
        }

        private bool Doorway(int index, float along, out Vector3 at)
        {
            at = Spot(index, along) + patches.All[index].Out * DoorStep;
            if (!NavMesh.SamplePosition(at, out var hit, 0.5f, NavMesh.AllAreas)) return false;
            at = hit.position;
            return true;
        }

        private void ServerStage(ResidentBrain.WallStage next)
        {
            if (next != ResidentBrain.WallStage.Loose && door >= 0)
            {
                // Sale por donde está el bulto; al volver, entra por la pared que tiene delante.
                Vector3 to = Spot(door, 0f) + patches.All[door].Out * 1.5f;
                lunge.Value = new Vector4(door, next == ResidentBrain.WallStage.Breaking ? shift : 0f, to.x, to.z);
                if (next == ResidentBrain.WallStage.Breaking)
                {
                    var nav = GetComponent<NavMeshAgent>();
                    nav.Warp(doorAt);
                    transform.rotation = Quaternion.LookRotation(patches.All[door].Out);
                    GetComponent<NetworkTransform>().Teleport(transform.position, transform.rotation, transform.localScale);
                }
            }
            stage.Value = (byte)next;
        }

        /// <summary>En todos los equipos: pasa a la fase que toca cuando el host cambia de etapa.</summary>
        private void FollowStage()
        {
            if (stage.Value == shownStage) return;
            byte before = shownStage;
            shownStage = stage.Value;
            switch ((ResidentBrain.WallStage)shownStage)
            {
                case ResidentBrain.WallStage.Breaking:
                    Go(Phase.Burst);
                    impact.PlayOneShot(ResidentSounds.Crack, 1f);
                    break;
                case ResidentBrain.WallStage.Loose:
                    Go(before == 0 ? Phase.Loose : Phase.Rise); // before 0: acaba de conectarse
                    impact.PlayOneShot(ResidentSounds.Slam, 1f);
                    animator.enabled = true;
                    break;
                default:
                    Go(before == (byte)ResidentBrain.WallStage.Loose ? Phase.Return : Phase.Inside);
                    impact.PlayOneShot(ResidentSounds.Crack, 0.8f);
                    break;
            }
        }

        /// <summary>De la postura en la pared a la de andar (k = 1), hueso a hueso.</summary>
        private void Blend(float emerge, bool stunned, float k)
        {
            if (k >= 1f) return; // ya la ha puesto su animador
            Vector3 hips = bones[0].position;
            for (int i = 0; i < bones.Length; i++) walking[i] = bones[i].rotation;
            Pose(emerge, stunned);
            if (k <= 0f) return;
            for (int i = 0; i < bones.Length; i++) leaning[i] = bones[i].rotation;
            bones[0].position = Vector3.Lerp(bones[0].position, hips, k);
            for (int i = 0; i < bones.Length; i++) bones[i].rotation = Quaternion.Slerp(leaning[i], walking[i], k);
        }

        // ---------------- Alcance (host) ----------------

        public bool CanReach(Vector3 feet)
        {
            if (phase != Phase.Inside || current < 0 || current != wanted || amount < 0.6f) return false;
            Vector3 to = feet - WallPoint;
            return Mathf.Abs(to.y) < 1.2f && Vector3.Dot(to, WallOut) > 0.1f && new Vector2(to.x, to.z).magnitude <= d.WallReach;
        }

        public bool Hits(Vector3 feet)
        {
            if (lunge.Value.x < 0f) return false;
            Vector3 from = Spot((int)lunge.Value.x, lunge.Value.y), to = feet - from, line = new(lunge.Value.z - from.x, 0f, lunge.Value.w - from.z);
            if (Mathf.Abs(to.y) > 1.5f) return false;
            to.y = 0f;
            line.Normalize();
            float along = Vector3.Dot(to, line);
            return along > -0.2f && to.magnitude <= d.WallReach + 0.1f && (to - line * along).magnitude <= 0.75f;
        }

        private void Aim()
        {
            Vector3 at = agent.Brain?.Facing ?? WallPoint + WallOut;
            lunge.Value = new Vector4(current, shift, at.x, at.z);
        }

        private void OnActed(CreatureAction action)
        {
            if (phase >= Phase.Burst) return; // suelta golpea como cualquiera
            if (action == CreatureAction.WindUp)
            {
                aimLocked = false;
                if (IsServer) Aim();
                Go(Phase.Push);
                impact.PlayOneShot(ResidentSounds.Crack, 1f);
            }
            else if (action == CreatureAction.Strike)
            {
                Go(Phase.Out);
                impact.PlayOneShot(ResidentSounds.Slam, 1f);
                impact.PlayOneShot(ResidentSounds.Roar != null ? ResidentSounds.Roar : ResidentSounds.Creak, 0.8f);
            }
        }

        private void Go(Phase next) { phase = next; phaseTime = 0f; }

        // ---------------- Cada fotograma ----------------

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !IsSpawned) return;
            phaseTime += dt;
            var state = agent.State;
            if (IsServer && agent.Brain is ResidentBrain brain && (byte)brain.Stage != stage.Value) ServerStage(brain.Stage);
            FollowStage();
            if (phase == Phase.Rise && phaseTime > RiseSeconds) Go(Phase.Loose);
            if (phase == Phase.Return && phaseTime > ReturnSeconds)
            {
                Go(Phase.Inside);
                animator.enabled = false;
            }
            if (phase == Phase.Push)
            {
                if (IsServer && !aimLocked)
                {
                    if (phaseTime < d.WallAimSeconds) Aim();
                    else aimLocked = true;
                }
                if (phaseTime > 0.4f && state != CreatureState.Attack && state != CreatureState.Recover) Go(Phase.Inside);
                else if (phaseTime > 3f) Go(Phase.Inside);
            }
            bool stunned = agent.TryGetStun(out _, out _, out _);
            if (phase == Phase.Out && phaseTime > 0.6f && !stunned && state != CreatureState.Recover) Go(Phase.Back);
            if (phase == Phase.Back && phaseTime > BackSeconds) Go(Phase.Inside);

            if (phase == Phase.Inside) Follow(dt);
            else if (lunge.Value.x >= 0f)
            {
                current = wanted = (int)lunge.Value.x;
                shift = lunge.Value.y;
            }

            bool scaring = scare != null && scare.IsPlaying;
            float swell = state is CreatureState.Alert or CreatureState.Investigate or CreatureState.Chase ? 1.2f : 0.95f;
            float goal = current >= 0 && current == wanted && phase is Phase.Inside or Phase.Push or Phase.Burst ? swell : 0f;
            amount = Mathf.MoveTowards(amount, goal, dt / (phase is Phase.Out or Phase.Rise ? 0.12f : SinkSeconds));
            float push = phase == Phase.Push ? Mathf.SmoothStep(0f, 1f, phaseTime / (d.WallWindUpSeconds * 0.8f)) : 0f;
            float emerge = phase == Phase.Out ? 1f - Mathf.Pow(1f - Mathf.Clamp01(phaseTime / 0.16f), 3f) : phase == Phase.Back ? 1f - Mathf.SmoothStep(0f, 1f, phaseTime / BackSeconds) : 0f;
            float open = emerge, upright = 0f;
            if (phase == Phase.Burst) push = Mathf.SmoothStep(0f, 1f, phaseTime / d.FullExitWarnSeconds);
            else if (phase == Phase.Rise)
            {
                open = emerge = 1f - Mathf.Pow(1f - Mathf.Clamp01(phaseTime / 0.22f), 3f);
                upright = Mathf.SmoothStep(0f, 1f, (phaseTime - 0.3f) / (RiseSeconds - 0.3f));
            }
            else if (phase == Phase.Loose) open = emerge = upright = 1f; // el agujero se queda abierto mientras está fuera
            else if (phase == Phase.Return)
            {
                emerge = 1f - Mathf.SmoothStep(0f, 1f, (phaseTime - 0.5f) / (ReturnSeconds - 0.5f));
                upright = 1f - Mathf.SmoothStep(0f, 1f, phaseTime / 0.55f);
                open = Mathf.Min(Mathf.Clamp01(phaseTime / 0.2f), emerge);
            }

            skin.enabled = sealedSkin.enabled = openSkin.enabled = emerge > 0.01f || scaring;
            skin.updateWhenOffscreen = skin.enabled;
            Face(dt, scaring);
            if (current < 0)
            {
                bulge.Shape(default, 0f, null, 0f, 0f, 0f, 0f, 0f);
                hole.gameObject.SetActive(false);
                cracks.gameObject.SetActive(false);
                scrape.volume = 0f;
                return;
            }
            var wall = patches.All[current];
            Vector3 spot = WallPoint;
            frame.SetPositionAndRotation(spot, Quaternion.LookRotation(wall.Out));
            bulge.Shape(wall, shift, patches.Materials[wall.Material], amount, push, way, crawl, Time.time);
            Break(push, open, patches.Materials[wall.Material]);
            Blend(emerge, stunned, upright); // el susto, que va después, solo lleva este mismo cuerpo delante de los ojos

            float moving = Mathf.Clamp01(Mathf.Abs(way)) * Mathf.Clamp01(amount);
            scrape.volume = Mathf.MoveTowards(scrape.volume, phase == Phase.Inside ? 0.7f * moving : 0f, dt * 2f);
            muffle.cutoffFrequency = Mathf.Lerp(900f, 22000f, emerge);
            bool solid = emerge > 0.5f;
            if (solid != body.enabled)
            {
                body.enabled = solid;
                nextPass = 0f;
            }
            if (solid)
            {
                if (Time.time >= nextPass)
                {
                    nextPass = Time.time + 1f; // suelta mucho rato: puede entrar alguien nuevo en la partida
                    PassThroughPlayers();
                }
                Vector3 c = transform.InverseTransformPoint(spot + wall.Out * 0.45f);
                body.center = Vector3.Lerp(new Vector3(c.x, bodyRest.y, c.z), bodyRest, upright);
            }
        }

        /// <summary>
        /// Sale de golpe donde puede haber alguien: si chocara con él, lo empujaría a través del suelo y caería al vacío.
        /// El cuerpo solo está para los dardos y la vista. Unity olvida la excepción al apagarlo: se repite en cada salida.
        /// </summary>
        private void PassThroughPlayers()
        {
            foreach (var prey in PreyRegistry.All)
                if (prey.Root != null && prey.Root.TryGetComponent(out CharacterController someone)) Physics.IgnoreCollision(body, someone);
        }

        /// <summary>El bulto va por la pared más cercana a donde está; para cambiar de pared se hunde y sale en la otra.</summary>
        private void Follow(float dt)
        {
            Vector3 self = transform.position;
            if (Time.time >= nextSearch)
            {
                nextSearch = Time.time + 0.12f;
                wanted = Nearest(self, SearchRadius);
                // Misma pared, siguiente trozo: sigue sin hundirse.
                if (wanted >= 0 && current >= 0 && wanted != current && SameWall(wanted, current)) current = wanted;
            }
            if (current != wanted && amount <= 0.01f)
            {
                current = wanted;
                if (current >= 0) lastSpot = Spot(current, shift = Along(current, self));
            }
            if (current < 0) { way = 0f; return; }
            shift = Along(current, self);
            Vector3 spot = Spot(current, shift);
            float moved = Vector3.Dot(spot - lastSpot, patches.All[current].Along);
            lastSpot = spot;
            if (Mathf.Abs(moved) > 0.6f) moved = 0f;
            way = Mathf.Lerp(way, Mathf.Clamp(moved / dt / 0.8f, -1f, 1f), 1f - Mathf.Exp(-6f * dt));
            crawl = Mathf.Repeat(crawl + Mathf.Abs(moved) / 0.85f, 1f);
        }

        private float Along(int index, Vector3 self) => Mathf.Clamp(Vector3.Dot(self - patches.All[index].Point, patches.All[index].Along), -0.25f, 0.25f);

        private bool SameWall(int a, int b)
        {
            var x = patches.All[a];
            var y = patches.All[b];
            Vector3 to = x.Point - y.Point;
            return Vector3.Dot(x.Out, y.Out) > 0.99f && Mathf.Abs(Vector3.Dot(to, y.Out)) < 0.03f && Mathf.Abs(to.y) < 0.05f && to.magnitude < 0.9f && x.Material == y.Material;
        }

        private int Nearest(Vector3 self, float near)
        {
            int best = -1;
            for (int i = 0; i < patches.All.Length; i++)
            {
                Vector3 to = patches.All[i].Point - self;
                if (Mathf.Abs(to.y) > 0.9f) continue;
                to.y = 0f;
                float away = to.magnitude + (current >= 0 && (i == current || SameWall(i, current)) ? -0.7f : 0f);
                if (away >= near || Vector3.Dot(to, patches.All[i].Out) > 0f) continue;
                if (Physics.Linecast(self + Vector3.up * 1.3f, patches.All[i].Point + Vector3.up * 1.3f + patches.All[i].Out * 0.12f, out var hit, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider is not CharacterController && hit.collider.GetComponentInParent<NetworkObject>() == null) continue;
                near = away;
                best = i;
            }
            return best;
        }

        // ---------------- Cuerpo fuera ----------------

        private void Pose(float emerge, bool stunned)
        {
            float t = Time.time, shake = phase == Phase.Out && phaseTime < 0.9f ? Mathf.Sin(t * 55f) * 1.5f * (1f - phaseTime / 0.9f) : 0f, limp = stunned ? 1f : 0f;
            Vector3 aim = frame.InverseTransformPoint(new Vector3(lunge.Value.z, frame.position.y, lunge.Value.w));
            float yaw = Mathf.Clamp(Mathf.Atan2(aim.x, Mathf.Max(0.2f, aim.z)) * Mathf.Rad2Deg, -50f, 50f);
            float lean = Mathf.Lerp(10f, 1f, emerge), breathe = Mathf.Sin(t * 3.1f) * 2f;
            rig.Place(0, new Vector3(0f, 0.93f, Mathf.Lerp(-1.35f, -0.36f, emerge)), Quaternion.Euler(24f + lean, yaw * 0.2f, 0f));
            rig.Rotate((int)ResidentBone.Spine, Quaternion.Euler(40f + 20f * limp, yaw * 0.4f, 4f));
            var chest = Quaternion.Euler(50f + breathe + 25f * limp, yaw * 0.6f, 6f + shake);
            rig.Rotate(Chest, chest);
            var head = Quaternion.Euler(6f + 45f * limp + shake * 2f, yaw + Mathf.Sin(t * 0.9f) * 6f * (1f - limp), 9f + shake * 3f);
            rig.Rotate((int)ResidentBone.Neck, Quaternion.Slerp(chest, head, 0.55f));
            rig.Rotate(Head, head);

            // El brazo grande va por delante de todo: cae donde apuntaba y se queda agarrando el suelo.
            Vector3 shoulder = rig.Local(Right);
            float slam = phase == Phase.Out ? Mathf.SmoothStep(0f, 1f, (phaseTime - 0.05f) / 0.22f) : 1f;
            Vector3 reach = new(Mathf.Clamp(aim.x, -0.9f, 0.9f), 1.15f, Mathf.Clamp(aim.z, 0.7f, 1.6f)), down = new(reach.x * 0.9f + 0.1f, 0.35f, Mathf.Min(reach.z, 1.3f));
            Vector3 hand = Vector3.Lerp(Vector3.Lerp(shoulder + new Vector3(0.2f, 0.7f, 0.1f), reach, slam), down, Mathf.SmoothStep(0f, 1f, (phaseTime - 0.4f) / 0.35f) * (phase == Phase.Out ? 1f : 0f) + (phase == Phase.Back ? 1f : 0f));
            hand = Vector3.Lerp(new Vector3(0.3f, 1.2f, -0.6f), hand, emerge);
            rig.Solve(Right, hand, new Vector3(0.9f, 0.35f, -0.3f));
            rig.Rotate(Right + 2, Quaternion.FromToRotation(rig.Rest(Right + 2) - rig.Rest(Right + 1), rig.Local(Right + 2) - rig.Local(Right + 1)));
            // El otro se sujeta al borde del agujero.
            rig.Solve(Left, Vector3.Lerp(new Vector3(-0.3f, 1.1f, -0.5f), new Vector3(-0.52f, 1.05f, 0.08f), emerge), new Vector3(-0.8f, 0.3f, 0.6f));
            rig.Rotate(Left + 2, Quaternion.FromToRotation(rig.Rest(Left + 2) - rig.Rest(Left + 1), rig.Local(Left + 2) - rig.Local(Left + 1)));
        }

        // ---------------- La cara: tapada, y se rasga al encontrarte ----------------

        private void BuildFace(Transform head)
        {
            tear = new MaterialPropertyBlock();
            MeshRenderer Make(string name, Material material, float size)
            {
                var go = new GameObject(name);
                go.transform.SetParent(head, false);
                go.transform.localPosition = new Vector3(0f, 0.035f, 0f);
                go.transform.localScale = Vector3.one * (size / HeadShrink);
                go.layer = head.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = faceMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.enabled = false;
                return r;
            }
            openSkin = Make("Cara abierta", openFace, 1f);
            sealedSkin = Make("Cara tapada", sealedFace, 1.012f);
            head.localScale = Vector3.one * HeadShrink; // la cabeza de siempre queda por dentro
        }

        private const float HeadShrink = 0.80f;
        private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");

        private void Face(float dt, bool scaring)
        {
            if (!scaring && phase >= Phase.Rise)
            {
                // Suelta: rasgada mientras va a por alguien; si lo pierde, la piel se cierra poco a poco.
                bool hunting = agent.State is CreatureState.Alert or CreatureState.Chase or CreatureState.Attack or CreatureState.Recover;
                faceTime = Mathf.Clamp(faceTime + (hunting ? dt : -0.12f * dt), 0f, 0.4f);
            }
            else faceTime = scaring ? (scare.ShowsFace ? faceTime + dt : 0f) : phase == Phase.Out ? phaseTime : phase == Phase.Back ? 9f : 0f;
            float torn = Mathf.Clamp01((faceTime - (scaring ? 0.38f : 0.10f)) / (scaring ? 0.30f : 0.22f));
            tear.SetFloat(Cutoff, Mathf.Lerp(0.02f, 1.01f, torn));
            sealedSkin.SetPropertyBlock(tear);
            if (torn >= 1f) sealedSkin.enabled = false;
        }

        // ---------------- La pared rota ----------------

        private void Break(float push, float emerge, Material material)
        {
            float open = Mathf.Clamp01(emerge * 1.4f), split = Mathf.Max(Mathf.Clamp01((push - 0.15f) / 0.85f), open);
            hole.gameObject.SetActive(open > 0.01f);
            cracks.gameObject.SetActive(split > 0.01f);
            hole.localScale = new Vector3(open, open, 1f);
            cracks.localScale = new Vector3(split, split, 1f);
            foreach (var (shard, at, turn) in shards)
            {
                shard.localPosition = new Vector3(at.x * open, at.y * open, at.z);
                shard.localRotation = Quaternion.Slerp(Quaternion.identity, turn, open);
                var r = shard.GetComponent<MeshRenderer>();
                if (r.sharedMaterial != material) r.sharedMaterial = material;
            }
        }

        private void BuildHole()
        {
            var random = new System.Random(22);
            float Next() => (float)random.NextDouble();
            Transform Flat(string name, Mesh mesh, float z)
            {
                var go = new GameObject(name);
                go.transform.SetParent(frame, false);
                go.transform.localPosition = new Vector3(0f, 1.22f, z);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = dark;
                r.shadowCastingMode = ShadowCastingMode.Off;
                go.SetActive(false);
                return go.transform;
            }
            const int Edge = 34;
            var rim = new Vector3[Edge + 1];
            var fan = new List<int>();
            for (int i = 0; i < Edge; i++)
            {
                float a = i * Mathf.PI * 2f / Edge, k = 0.82f + 0.30f * Next();
                rim[i + 1] = new Vector3(Mathf.Cos(a) * 0.62f * k, Mathf.Sin(a) * 0.86f * k, 0f);
                fan.AddRange(new[] { 0, i + 1, (i + 1) % Edge + 1 });
            }
            hole = Flat("Agujero", Build(rim, fan), 0.006f);

            var v = new List<Vector3>();
            var tri = new List<int>();
            for (int c = 0; c < 15; c++)
            {
                float a = c * Mathf.PI * 2f / 15f + Next() * 0.3f, wide = 0.011f + 0.008f * Next();
                Vector3 at = new Vector3(Mathf.Cos(a) * 0.12f, Mathf.Sin(a) * 0.18f, 0f);
                int steps = 6 + (int)(Next() * 4f);
                for (int s = 0; s < steps; s++)
                {
                    a += (Next() - 0.5f) * 0.9f;
                    Vector3 to = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 1.1f, 0f) * (0.09f + 0.08f * Next()), side = Vector3.Cross(Vector3.forward, (to - at).normalized);
                    if (to.y < -1.0f || to.y > 1.05f || Mathf.Abs(to.x) > 1.05f) break;
                    float w0 = wide * (1f - s / (float)steps), w1 = wide * (1f - (s + 1f) / steps);
                    int i = v.Count;
                    v.AddRange(new[] { at - side * w0, at + side * w0, to - side * w1, to + side * w1 });
                    tri.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2, i, i + 2, i + 1, i + 1, i + 2, i + 3 });
                    at = to;
                }
            }
            cracks = Flat("Grietas", Build(v.ToArray(), tri), 0.012f);

            for (int i = 0; i < Edge; i++)
            {
                Vector3 at = rim[i + 1] * 1.02f;
                float size = 0.13f + 0.17f * Next() * Next();
                var points = new Vector3[8];
                for (int p = 0; p < 8; p++) points[p] = new Vector3(((p & 1) - 0.5f) * size * (0.35f + 1.1f * Next()), ((p >> 1 & 1) - 0.5f) * size * (0.35f + 1.2f * Next()), ((p >> 2) - 0.5f) * 0.035f);
                int[] q = { 4, 5, 7, 6, 1, 0, 2, 3, 5, 1, 3, 7, 0, 4, 6, 2, 6, 7, 3, 2, 0, 1, 5, 4 };
                var verts = new Vector3[24];
                var index = new List<int>();
                var uv = new Vector2[24];
                for (int k = 0; k < 24; k++) { verts[k] = points[q[k]]; uv[k] = new Vector2(at.x + verts[k].x + verts[k].z, at.y + verts[k].y + verts[k].z); }
                for (int f = 0; f < 6; f++)
                {
                    int b = f * 4;
                    Vector3 normal = Vector3.Cross(verts[b + 1] - verts[b], verts[b + 2] - verts[b]), mid = (verts[b] + verts[b + 2]) * 0.5f;
                    index.AddRange(Vector3.Dot(normal, mid) > 0f ? new[] { b, b + 1, b + 2, b, b + 2, b + 3 } : new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
                }
                var mesh = Build(verts, index);
                mesh.uv = uv;
                mesh.RecalculateTangents();
                var go = new GameObject("Trozo");
                go.transform.SetParent(hole, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>();
                Vector3 outward = at.normalized;
                shards.Add((go.transform, new Vector3(at.x, at.y, 0.012f), Quaternion.AngleAxis(8f + 24f * Next(), Vector3.Cross(outward, Vector3.forward)) * Quaternion.Euler(0f, 0f, Next() * 360f)));
            }
        }

        private static Mesh Build(Vector3[] vertices, List<int> triangles)
        {
            var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, vertices = vertices };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

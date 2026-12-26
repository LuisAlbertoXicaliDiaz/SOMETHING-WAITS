#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Actor de las cintas: un empleado de ArtSource/Characters/Personal con sus movimientos, su cara y, cuando toca, el cuerpo suelto con física.
    /// Solo existe para el rodaje: ni él ni sus modelos entran en el juego.
    /// </summary>
    [DefaultExecutionOrder(90)] // antes que las criaturas, que lo agarran por donde esté
    internal sealed class TapeActor : MonoBehaviour
    {
        private const string Folder = "Assets/_Project/Art/Characters/Personal/";
        private static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };
        private static readonly Dictionary<string, Texture2D> Loaded = new();

        private readonly Transform[] bone = new Transform[17];
        private readonly Quaternion[] rest = new Quaternion[17];
        private Vector3 restHips;
        private MotionSet motion;
        private MotionClip clip;
        private readonly MotionPose now = new(), old = new(), over = new();
        private float clock, speed = 1f, fadeLeft, fadeFull;
        private bool driven; // el reloj lo pone la distancia recorrida: no patina
        private MotionClip upper;
        private float upperClock, upperWeight, upperWanted;
        private bool upperLeft, upperRight;
        private SkinnedMeshRenderer[] skins;
        private (Transform bone, Quaternion rest, Vector3 axis, float reach, bool right)[] fingers;
        private Quaternion neckTurn = Quaternion.identity;
        private readonly Dictionary<string, float> face = new(), faceWanted = new();
        private float blinkSeed;

        public string Who { get; private set; }
        /// <summary>A qué mira; vacío, donde le lleve el movimiento.</summary>
        public Vector3? Look;
        public float LookLimit = 65f;
        /// <summary>Adónde llevar cada muñeca (izquierda, derecha); w = fuerza.</summary>
        public readonly Vector4[] Hand = new Vector4[2];
        /// <summary>Con Hand puesta: la palma abierta hacia delante y los dedos hacia arriba, como contra un cristal.</summary>
        public bool Palms;
        private readonly Quaternion[] palmTurn = new Quaternion[2];
        public Transform Bone(CharacterBone b) => bone[(int)b];
        public Vector3 At(CharacterBone b) => bone[(int)b].position;

        public static TapeActor Create(string who)
        {
            string path = Folder + "PE_" + who + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!importer.isReadable || importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.isReadable = true; // hay que leer la malla para mancharla
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = false;
                importer.SaveAndReimport();
            }
            var root = new GameObject("Actor_" + who);
            var model = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform, false);
            foreach (var a in model.GetComponentsInChildren<Animator>()) Destroy(a);
            var actor = root.AddComponent<TapeActor>();
            actor.Setup(who);
            return actor;
        }

        private static Texture2D Png(string file)
        {
            if (Loaded.TryGetValue(file, out var t) && t != null) return t;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = Path.GetFileNameWithoutExtension(file), anisoLevel = 4 };
            t.LoadImage(File.ReadAllBytes(file));
            return Loaded[file] = t;
        }

        private void Setup(string who)
        {
            Who = who;
            blinkSeed = who.Length * 1.37f + who[0];
            var all = GetComponentsInChildren<Transform>();
            for (int i = 0; i < 17; i++)
            {
                bone[i] = all.First(t => t.name == "SW_" + (CharacterBone)i);
                rest[i] = Quaternion.Inverse(transform.rotation) * bone[i].rotation;
            }
            restHips = transform.InverseTransformPoint(bone[0].position);
            restHead = transform.InverseTransformPoint(bone[4].position);
            byte[] data = File.ReadAllBytes(Folder + "Movimientos_PE_" + who + ".bytes");
            var own = new Vector3[17];
            for (int i = 0; i < 17; i++) own[i] = new Vector3(BitConverter.ToSingle(data, 12 + i * 12), BitConverter.ToSingle(data, 16 + i * 12), BitConverter.ToSingle(data, 20 + i * 12));
            motion = new MotionSet(data, own);
            skins = GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var s in skins)
            {
                s.updateWhenOffscreen = true;
                string slot = s.name.Split('.')[0];
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "P_" + who + "_" + slot };
                m.SetTexture("_BaseMap", Png($"{Folder}T_{who}_{slot}.png"));
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", slot switch { "Ojos" => 0.85f, "Piel" => 0.38f, "Zapatos" => 0.5f, "Dientes" or "Lengua" => 0.6f, "Pelo" => 0.35f, _ => 0.12f });
                if (slot is "Pelo" or "Cejas" or "Ojos")
                {
                    m.SetFloat("_AlphaClip", 1f);
                    m.SetFloat("_Cutoff", slot == "Pelo" ? 0.45f : 0.3f);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.renderQueue = 2450;
                }
                if (slot is "Pelo" or "Bata" or "Cejas" or "Ropa")
                {
                    m.SetFloat("_Cull", 0f);
                    m.doubleSidedGI = true;
                }
                s.sharedMaterial = m;
            }
            var curls = new List<(Transform, Quaternion, Vector3, float, bool)>();
            foreach (string side in new[] { "Left", "Right" })
            {
                Transform F(string n) => all.First(t => t.name == "SW_" + side + n);
                Vector3 hand = F("Hand").position, along = (F("Fingers1").position - hand).normalized, thumb = (F("Thumb1").position - hand).normalized;
                Vector3 palm = Vector3.Cross(along, thumb).normalized * (side == "Left" ? -1f : 1f), axis = Vector3.Cross(along, palm).normalized;
                palmTurn[side == "Left" ? 0 : 1] = Quaternion.Inverse(Quaternion.LookRotation(palm, along)) * F("Hand").rotation;
                foreach (string f in new[] { "Index", "Fingers", "Thumb" })
                    for (int i = 1; i <= 3; i++)
                    {
                        var b = F(f + i);
                        curls.Add((b, b.localRotation, Quaternion.Inverse(b.rotation) * axis, f == "Thumb" ? 28f : i == 1 ? 72f : i == 2 ? 88f : 58f, side == "Right"));
                    }
            }
            fingers = curls.ToArray();
            Do("Reposo", 0f);
        }

        // ---------------- Actuar ----------------

        /// <summary>Pasa a este movimiento; si ya está en él, sigue.</summary>
        public void Do(string name, float fade = 0.25f, float rate = 1f, float from = 0f)
        {
            speed = rate;
            driven = false;
            if (clip != null && clip.Name == name) return;
            Switch(name, fade);
            clock = from;
        }

        private void Switch(string name, float fade)
        {
            if (clip != null && fade > 0f)
            {
                MotionPose.Mix(now, now, 0f, old);
                fadeLeft = fadeFull = fade;
            }
            else fadeLeft = 0f;
            clip = motion[name];
        }

        /// <summary>Encima del movimiento de las piernas, los brazos (y la cabeza) de otro.</summary>
        public void Arms(string name, bool left = true, bool right = true, float weight = 1f)
        {
            upperWanted = name == null ? 0f : weight;
            if (name == null) return;
            if (upper == null || upper.Name != name) upperClock = blinkSeed % 3f;
            upper = motion[name];
            upperLeft = left;
            upperRight = right;
        }

        /// <summary>Anda por un camino: el paso sale de los metros recorridos. Devuelve verdadero al llegar.</summary>
        public bool Go(string gait, float walked, params Vector3[] path)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            float s = Mathf.Min(walked, total);
            Vector3 p = Vector3.zero;
            for (int i = -3; i <= 3; i++) p += PathAt(path, s + i * 0.12f) / 7f; // las esquinas se redondean
            Vector3 way = PathAt(path, s + 0.45f) - PathAt(path, s - 0.45f);
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(way.x, 0f, way.z)));
            if (clip == null || clip.Name != gait) Switch(gait, 0.25f);
            clock = walked / Mathf.Abs(clip.Metres) * clip.Seconds + blinkSeed;
            driven = true;
            return walked >= total;
        }

        private static Vector3 PathAt(Vector3[] path, float s)
        {
            if (s <= 0f) return path[0] + (path[1] - path[0]).normalized * s;
            for (int i = 1; i < path.Length; i++)
            {
                float leg = Vector3.Distance(path[i - 1], path[i]);
                if (s <= leg || i == path.Length - 1) return path[i - 1] + (path[i] - path[i - 1]).normalized * s;
                s -= leg;
            }
            return path[^1];
        }

        public void Stand(Vector3 at, float yaw) => transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        public void Face(string name, float weight) => faceWanted[name] = weight;

        /// <summary>De vuelta a empezar: en pie, sin física y limpio.</summary>
        public void Reset()
        {
            Collect();
            Look = null;
            Hand[0] = Hand[1] = default;
            Palms = false;
            upperWanted = upperWeight = 0f;
            faceWanted.Clear();
            face.Clear();
            neckTurn = Quaternion.identity;
            wounds.Clear();
            foreach (var s in skins) s.sharedMaterial.SetTexture("_BaseMap", Png($"{Folder}T_{Who}_{s.name.Split('.')[0]}.png"));
            clip = null;
            Do("Reposo", 0f, 1f, blinkSeed % 7f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Faces(dt);
            if (Loose) { FollowBodies(); return; }
            if (!driven) clock += dt * speed;
            clip.Sample(clock / clip.Seconds, now);
            if (fadeLeft > 0f)
            {
                fadeLeft -= dt;
                MotionPose.Mix(old, now, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Max(0f, fadeLeft) / fadeFull), now);
            }
            upperWeight = Mathf.MoveTowards(upperWeight, upperWanted, dt * 3.5f);
            if (upper != null && upperWeight > 0f)
            {
                upperClock += dt;
                upper.Sample(upperClock / upper.Seconds, over);
                float k = Mathf.SmoothStep(0f, 1f, upperWeight);
                for (int i = 3; i < 11; i++)
                {
                    bool head = i < 5, left = i is >= 5 and < 8;
                    if (!head && (left ? !upperLeft : !upperRight)) continue;
                    Quaternion own = Quaternion.Inverse(now.Turn[Parent[i]]) * now.Turn[i], theirs = Quaternion.Inverse(over.Turn[Parent[i]]) * over.Turn[i];
                    swap[i] = Quaternion.Slerp(own, theirs, head ? k * 0.7f : k);
                }
                for (int i = 3; i < 11; i++)
                {
                    bool head = i < 5, left = i is >= 5 and < 8;
                    if (head || (left ? upperLeft : upperRight)) now.Turn[i] = now.Turn[Parent[i]] * swap[i];
                }
                if (upperLeft) now.Extra[0] = Mathf.Lerp(now.Extra[0], over.Extra[0], k);
                if (upperRight) now.Extra[1] = Mathf.Lerp(now.Extra[1], over.Extra[1], k);
            }
            bone[0].position = transform.TransformPoint(restHips + now.Hips);
            for (int i = 0; i < 17; i++) bone[i].rotation = transform.rotation * now.Turn[i] * rest[i];
            Turn(dt);
            for (int side = 0; side < 2; side++)
            {
                var h = Hand[side];
                if (h.w <= 0f) continue;
                int i = side == 0 ? 5 : 8;
                Quaternion keep = bone[i + 2].rotation;
                TwoBone.Solve(bone[i], bone[i + 1], bone[i + 2], h, transform.TransformDirection(new Vector3(side == 0 ? -0.7f : 0.7f, -0.8f, -0.3f)), h.w);
                bone[i + 2].rotation = Palms ? transform.rotation * Quaternion.Euler(-12f, 0f, side == 0 ? 10f : -10f) * palmTurn[side] : keep;
            }
            if (Palms) Fingers(0f, 0f); else Fingers(now.Extra[0], now.Extra[1]);
        }

        private readonly Quaternion[] swap = new Quaternion[17];

        private void Fingers(float left, float right)
        {
            foreach (var f in fingers) f.bone.localRotation = f.rest * Quaternion.AngleAxis(f.reach * Mathf.Lerp(0.14f, 1f, f.right ? right : left), f.axis);
        }

        /// <summary>La cabeza busca lo que mira: arranca y frena, y nunca gira más de lo que da un cuello.</summary>
        private void Turn(float dt)
        {
            Quaternion want = Quaternion.identity;
            if (Look is { } to)
            {
                Vector3 local = transform.InverseTransformDirection(to - bone[4].position), ahead = transform.InverseTransformDirection(bone[4].rotation * Quaternion.Inverse(rest[4]) * Vector3.forward);
                want = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(ahead, local.normalized), LookLimit);
            }
            neckTurn = Quaternion.Slerp(neckTurn, want, 1f - Mathf.Exp(-7f * dt));
            Quaternion half = transform.rotation * Quaternion.Slerp(Quaternion.identity, neckTurn, 0.45f) * Quaternion.Inverse(transform.rotation), rest_ = transform.rotation * Quaternion.Slerp(Quaternion.identity, neckTurn, 0.55f) * Quaternion.Inverse(transform.rotation);
            bone[3].rotation = half * bone[3].rotation;
            bone[4].rotation = rest_ * bone[4].rotation;
        }

        private void Faces(float dt)
        {
            float blink = Mathf.Repeat(Time.time + blinkSeed, 3.7f);
            faceWanted["Parpadeo"] = eyesShut ? 0.55f : blink < 0.14f && !faceWanted.GetValueOrDefault("Grito").Equals(1f) ? 1f : 0f;
            foreach (var (name, w) in faceWanted.ToArray())
            {
                face[name] = Mathf.MoveTowards(face.GetValueOrDefault(name), w, dt * (name == "Parpadeo" ? 14f : 6f));
                foreach (var s in skins)
                    for (int i = 0; i < s.sharedMesh.blendShapeCount; i++)
                        if (s.sharedMesh.GetBlendShapeName(i).EndsWith(name)) s.SetBlendShapeWeight(i, face[name] * 100f);
            }
        }

        // ---------------- Cuerpo suelto ----------------

        private sealed class Part
        {
            public int Bone;
            public Rigidbody Body;
            public Quaternion Off;
            public ConfigurableJoint Joint;
            public HingeJoint Hinge;
        }

        private readonly List<Part> parts = new();
        private readonly Quaternion[] frozen = new Quaternion[17];
        private Rigidbody hook;
        private Func<Vector3> hookAt;
        private bool eyesShut;
        private float loosened, tension;

        public bool Loose => parts.Count > 0;

        /// <summary>Se desploma desde la postura en que esté. tense: segundos en que los músculos aún aguantan.</summary>
        public void Drop(Vector3 velocity, Vector3 hitAt = default, Vector3 hit = default, float tense = 0.35f)
        {
            if (Loose) return;
            tension = tense;
            loosened = Time.time;
            for (int i = 0; i < 17; i++) frozen[i] = Quaternion.Inverse(bone[Mathf.Max(0, Parent[i])].rotation) * bone[i].rotation;
            Vector3 HeadTop = bone[4].position + bone[4].rotation * Quaternion.Inverse(rest[4]) * Vector3.up * 0.2f;
            Part Add(int b, Vector3 end, float radius, float mass, int parent, float swing, float twist, bool hinge = false, bool knee = false)
            {
                var go = new GameObject($"Fisica_{Who}_{(CharacterBone)b}") { layer = 2 }; // la sangre cae al suelo, no encima de la física
                Vector3 from = bone[b].position, dir = end - from;
                go.transform.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.up, dir.normalized));
                var c = go.AddComponent<CapsuleCollider>();
                c.radius = radius;
                c.height = dir.magnitude + radius;
                c.center = Vector3.up * dir.magnitude * 0.5f;
                c.material = new PhysicsMaterial { dynamicFriction = 0.7f, staticFriction = 0.8f, bounciness = 0.02f };
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = mass;
                rb.angularDamping = 0.9f;
                rb.linearDamping = 0.05f;
                rb.solverIterations = 24;
                rb.maxAngularVelocity = 18f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.linearVelocity = velocity;
                var part = new Part { Bone = b, Body = rb, Off = Quaternion.Inverse(go.transform.rotation) * bone[b].rotation };
                foreach (var q in parts) Physics.IgnoreCollision(c, q.Body.GetComponent<Collider>());
                parts.Add(part);
                if (parent < 0) return part;
                var up = parts.First(q => q.Bone == parent).Body;
                if (hinge)
                {
                    // Codo y rodilla: bisagra que solo dobla hacia su lado, contando lo que ya esté doblada.
                    Quaternion moved = bone[parent].rotation * Quaternion.Inverse(rest[parent]);
                    Vector3 upperDir = (from - bone[parent].position).normalized, axis = Vector3.ProjectOnPlane(moved * (knee ? Vector3.right : Vector3.left), upperDir).normalized;
                    if (Vector3.Angle(upperDir, dir) > 25f && Vector3.Dot(Vector3.Cross(upperDir, dir).normalized, axis) > -0.2f) axis = Vector3.Cross(upperDir, dir).normalized;
                    float flex = Mathf.Max(0f, Vector3.SignedAngle(upperDir, dir, axis));
                    var h = go.AddComponent<HingeJoint>();
                    h.axis = go.transform.InverseTransformDirection(axis);
                    h.connectedBody = up;
                    h.useLimits = true;
                    h.limits = new JointLimits { min = -flex, max = Mathf.Max(5f, 135f - flex) };
                    h.useSpring = true;
                    h.spring = new JointSpring { spring = 40f, damper = 3f, targetPosition = 0f };
                    part.Hinge = h;
                }
                else
                {
                    var j = go.AddComponent<ConfigurableJoint>();
                    j.connectedBody = up;
                    j.axis = Vector3.up;
                    j.secondaryAxis = Vector3.right;
                    j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
                    j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
                    j.lowAngularXLimit = new SoftJointLimit { limit = -twist };
                    j.highAngularXLimit = new SoftJointLimit { limit = twist };
                    j.angularYLimit = j.angularZLimit = new SoftJointLimit { limit = swing };
                    j.rotationDriveMode = RotationDriveMode.Slerp;
                    j.projectionMode = JointProjectionMode.PositionAndRotation;
                    j.projectionDistance = 0.02f;
                    part.Joint = j;
                }
                return part;
            }
            Add(0, bone[1].position, 0.115f, 13f, -1, 0f, 0f);
            Add(1, bone[2].position, 0.115f, 10f, 0, 28f, 18f);
            Add(2, bone[3].position, 0.125f, 18f, 1, 24f, 18f);
            Add(4, HeadTop, 0.095f, 5f, 2, 42f, 35f);
            for (int s = 0; s < 2; s++)
            {
                int a = s == 0 ? 5 : 8, l = s == 0 ? 11 : 14;
                Add(a, bone[a + 1].position, 0.05f, 2.4f, 2, 85f, 45f);
                Add(a + 1, bone[a + 2].position + (bone[a + 2].position - bone[a + 1].position).normalized * 0.10f, 0.038f, 1.9f, a, 0f, 0f, hinge: true);
                Add(l, bone[l + 1].position, 0.075f, 8f, 0, 62f, 25f);
                Add(l + 1, bone[l + 2].position + (bone[l + 2].position - bone[l + 1].position).normalized * 0.06f, 0.055f, 4.5f, l, 0f, 0f, hinge: true, knee: true);
            }
            if (hit != default) parts.OrderBy(p => (p.Body.worldCenterOfMass - hitAt).sqrMagnitude).First().Body.AddForceAtPosition(hit, hitAt, ForceMode.Impulse);
        }

        public Rigidbody Body(CharacterBone b) => parts.First(p => p.Bone == (int)b).Body;

        public void Push(Vector3 impulse) { foreach (var p in parts) p.Body.AddForce(impulse * p.Body.mass / 75f, ForceMode.Impulse); }

        /// <summary>Algo lo lleva cogido: la punta de ese hueso va donde diga «where».</summary>
        public void Hook(CharacterBone b, Func<Vector3> where)
        {
            Unhook();
            var part = parts.First(p => p.Bone == (int)b);
            hookAt = where;
            hook = new GameObject("Gancho_" + Who).AddComponent<Rigidbody>();
            hook.isKinematic = true;
            var c = part.Body.GetComponent<CapsuleCollider>();
            Vector3 tip = part.Body.transform.TransformPoint(Vector3.up * (c.height - c.radius));
            hook.position = hook.transform.position = tip;
            var j = part.Body.gameObject.AddComponent<ConfigurableJoint>();
            j.connectedBody = hook;
            j.autoConfigureConnectedAnchor = false;
            j.anchor = Vector3.up * (c.height - c.radius);
            j.connectedAnchor = Vector3.zero;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
        }

        public void Unhook()
        {
            if (hook != null) Destroy(hook.gameObject);
            hook = null;
            hookAt = null;
            foreach (var p in parts) foreach (var j in p.Body.GetComponents<ConfigurableJoint>()) if (j != p.Joint) Destroy(j);
        }

        private void FixedUpdate()
        {
            if (hook != null) hook.MovePosition(Vector3.MoveTowards(hook.position, hookAt(), 9f * Time.fixedDeltaTime));
            float k = tension <= 0f ? 0f : 1f - Mathf.Clamp01((Time.time - loosened) / tension);
            foreach (var p in parts)
            {
                if (p.Joint != null) p.Joint.slerpDrive = new JointDrive { positionSpring = 260f * k * k + 2f, positionDamper = 6f, maximumForce = 1e6f };
                else if (p.Hinge != null) p.Hinge.spring = new JointSpring { spring = 70f * k * k, damper = 1.6f, targetPosition = 0f };
            }
        }

        private void FollowBodies()
        {
            foreach (var p in parts)
            {
                if (p.Bone == 0) bone[0].position = p.Body.transform.position;
                if (p.Bone == 4) bone[3].rotation = Quaternion.Slerp(bone[2].rotation * frozen[3], p.Body.rotation * p.Off * Quaternion.Inverse(frozen[4]), 0.5f);
                bone[p.Bone].rotation = p.Body.rotation * p.Off;
                if (p.Bone is 6 or 9 or 12 or 15) bone[p.Bone + 1].rotation = bone[p.Bone].rotation * frozen[p.Bone + 1];
            }
            transform.position = new Vector3(bone[0].position.x, transform.position.y, bone[0].position.z);
            bone[0].position = parts[0].Body.transform.position;
            Fingers(0.35f, 0.3f);
        }

        public void Die() => eyesShut = true;

        private void Collect()
        {
            Unhook();
            foreach (var p in parts) DestroyImmediate(p.Body.gameObject);
            parts.Clear();
            eyesShut = false;
        }

        private void OnDestroy() => Collect();

        // ---------------- Sangre en la ropa y en la piel ----------------

        private readonly List<(Vector3 at, float radius)> wounds = new();

        /// <summary>Herida en un punto del cuerpo en reposo (derecha, arriba, delante, en metros). Chorrea hacia abajo.</summary>
        public void Wound(float right, float up, float front, float radius)
        {
            wounds.Add((new Vector3(right, up, front), radius));
            foreach (var s in skins)
            {
                string slot = s.name.Split('.')[0];
                if (slot is not ("Piel" or "Ropa" or "Bata" or "Pelo")) continue;
                var current = (Texture2D)s.sharedMaterial.GetTexture("_BaseMap");
                var tex = new Texture2D(current.width, current.height, TextureFormat.RGBA32, true) { name = current.name + "_sangre", anisoLevel = 4 };
                var px = current.GetPixels32();
                if (!Stain(s, px, tex.width, tex.height, new Vector3(right, up, front), radius)) { Destroy(tex); continue; }
                tex.SetPixels32(px);
                tex.Apply(true);
                s.sharedMaterial.SetTexture("_BaseMap", tex);
            }
        }

        private readonly Dictionary<SkinnedMeshRenderer, Vector3[]> bind = new();

        private bool Stain(SkinnedMeshRenderer s, Color32[] px, int w, int h, Vector3 at, float radius)
        {
            var mesh = s.sharedMesh;
            if (!bind.TryGetValue(s, out var P))
            {
                // Posición de cada vértice con el cuerpo en reposo, en metros y respecto a los pies.
                var bones_ = s.bones;
                var poses = mesh.bindposes;
                var v = mesh.vertices;
                int hips = Array.IndexOf(bones_, bone[0]);
                if (hips < 0) hips = Array.FindIndex(bones_, b => b == bone[4]);
                int which = Array.IndexOf(bone, bones_[hips]);
                Vector3 restAt = which == 0 ? restHips : restHead;
                Matrix4x4 toRest = Matrix4x4.TRS(restAt, rest[which], bones_[hips].lossyScale) * poses[hips];
                P = Array.ConvertAll(v, x => toRest.MultiplyPoint3x4(x));
                bind[s] = P;
            }
            var uv = mesh.uv;
            var tri = mesh.triangles;
            bool any = false;
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = P[tri[i]], b = P[tri[i + 1]], c = P[tri[i + 2]], mid = (a + b + c) / 3f - at;
                if (Mathf.Abs(mid.x) > radius * 1.8f || mid.y > radius * 1.8f || mid.y < -radius * 5f || Mathf.Abs(mid.z) > radius * 1.8f) continue;
                Vector2 ua = Vector2.Scale(uv[tri[i]], new Vector2(w, h)), ub = Vector2.Scale(uv[tri[i + 1]], new Vector2(w, h)), uc = Vector2.Scale(uv[tri[i + 2]], new Vector2(w, h));
                float area = (ub.x - ua.x) * (uc.y - ua.y) - (uc.x - ua.x) * (ub.y - ua.y);
                if (Mathf.Abs(area) < 1e-4f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.x, Mathf.Min(ub.x, uc.x))) - 1), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(ua.x, Mathf.Max(ub.x, uc.x))) + 1);
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ua.y, Mathf.Min(ub.y, uc.y))) - 1), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(ua.y, Mathf.Max(ub.y, uc.y))) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float u = ((ub.x - x) * (uc.y - y) - (uc.x - x) * (ub.y - y)) / area, v = ((uc.x - x) * (ua.y - y) - (ua.x - x) * (uc.y - y)) / area, q = 1f - u - v;
                        if (u < -0.15f || v < -0.15f || q < -0.15f) continue;
                        Vector3 d = a * u + b * v + c * q - at;
                        float n = Mathf.PerlinNoise(d.x * 21f + d.z * 13f + 40f, d.y * 17f + 40f) - 0.5f, drip = Mathf.PerlinNoise(d.x * 60f + d.z * 60f + 9f, 3.3f);
                        if (d.y < 0f) d.y /= 1.2f + 3.6f * drip * drip; // regueros
                        float k = Mathf.SmoothStep(1f, 0f, (d.magnitude / radius + n * 0.75f - 0.72f) / 0.28f);
                        if (k <= 0.01f) continue;
                        any = true;
                        ref Color32 t = ref px[y * w + x];
                        float shade = 0.55f + 0.5f * n + 0.25f * Mathf.Clamp01(d.magnitude / radius);
                        t = Color32.Lerp(t, new Color32((byte)(120 * shade), (byte)(6 * shade), (byte)(5 * shade), t.a), k * 0.94f);
                    }
            }
            return any;
        }

        private Vector3 restHead;
    }
}
#endif

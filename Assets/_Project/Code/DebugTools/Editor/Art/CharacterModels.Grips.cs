using System;
using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Agarre propio de cada objeto en primera persona: la palma se acerca hasta tocarlo y cada dedo se cierra, articulación a articulación,
    /// hasta apoyarse en su forma real. Se calcula aquí una vez; en la partida solo se cambia de malla.
    /// </summary>
    internal static partial class CharacterModels
    {
        private const float FistAngle = 52f;
        private static readonly Vector3 FistElbow = new(0.55f, -0.14f, -0.82f), CardElbow = new(0.30f, -0.74f, -0.60f);
        private const float WristMax = 38f;
        private static readonly Vector3 ArmFrom = new Vector3(-0.36f, -0.46f, -0.81f).normalized;
        private static readonly string[] Closing = { "Index", "Fingers", "Ring", "Pinky" };
        private static readonly float[] CurlRate = { 1f, 1.05f, 0.62f }, CurlMax = { 84f, 98f, 58f };

        /// <summary>
        /// Cómo se coge cada cosa en la vida real. Todo en el espacio de la palma izquierda, con el eje del objeto en Z.
        /// Palm: hacia dónde mira la palma. Angle: entre los dedos y el eje (90 = puño de martillo). Thumb: dónde va la yema y hacia dónde apunta.
        /// </summary>
        private sealed class Style
        {
            public Vector3 Palm = new(0.45f, 0.90f, 0f);
            public float Angle = FistAngle, At = -0.012f, Reach = 0.70f, MaxCurl = 1f;
            public bool Wrap; // el pulgar rodea el mango y se cruza por delante de los dedos
            public float[] Index; // tope propio del índice: estirado sobre el mango
            public Vector3? ThumbSpot, ThumbWay, ThumbSide;
        }

        private static Style StyleOf(string item) => item switch
        {
            // De lado, como un vaso: la palma en un costado, los dedos por delante y el pulgar por detrás.
            "Bateria" or "Fusible" or "Mono" => new Style { Palm = new(0.98f, 0.20f, 0f), Angle = 82f, At = 0f, ThumbSide = new(0.10f, 1f, 0f), ThumbWay = new(0.80f, 0.05f, 0.45f), ThumbSpot = new(-0.004f, 0f, 0.026f) },
            "Bengala" => new Style { Palm = new(0.94f, 0.34f, 0f), Angle = 76f, At = 0f },
            "Vial" => new Style { Palm = new(0.98f, 0.20f, 0f), Angle = 74f, At = 0f, Reach = 0.92f, ThumbSide = new(0.15f, 1f, 0f), ThumbWay = new(0.60f, 0.05f, 0.75f), ThumbSpot = new(0f, 0f, 0.030f) },
            // En el puño, con el pulgar sobre el émbolo.
            "Jeringa" => new Style { Palm = new(0.94f, 0.34f, 0f), Angle = 84f, At = -0.004f, ThumbSide = new(0f, 0.1f, 1f), ThumbWay = new(0.80f, -0.45f, 0.10f), ThumbSpot = new(0f, 0f, 0.094f) },
            // El índice y el pulgar, estirados a lo largo del mango.
            "Desarmador" => new Style { Palm = new(0.70f, 0.72f, 0f), Angle = 48f, Reach = 0.62f, Index = new[] { 40f, 50f, 28f }, ThumbWay = new(0.30f, 0.10f, 0.95f), ThumbSpot = new(0f, 0f, 0.052f) },
            // Puño de herramienta.
            "Palanca" or "Cizalla" => new Style { Palm = new(0.86f, 0.50f, 0f), Angle = 76f, Reach = 0.60f, Wrap = true },
            "Manivela" => new Style { Palm = new(0.80f, 0.60f, 0f), Angle = 74f, Reach = 0.60f, Wrap = true },
            // El índice, al gatillo.
            "Lanzadardos" => new Style { Index = new[] { 46f, 58f, 30f }, Wrap = true },
            // Pinzada por un lado: los dedos debajo y el pulgar encima.
            "Cuna" => new Style { Palm = new(0.10f, 0.99f, 0f), Angle = 68f, Reach = 1.18f, MaxCurl = 0.45f, ThumbSide = new(0f, 1f, 0f), ThumbWay = new(0.92f, -0.20f, 0.35f), ThumbSpot = new(-0.018f, 0f, 0.016f) },
            _ => new Style(),
        };

        /// <summary>Lo que se agarra, con su forma real, colocado como va en la mano.</summary>
        private sealed class Solid : IDisposable
        {
            private readonly GameObject root;
            private readonly List<MeshCollider> parts = new();
            private readonly bool backfaces;
            public readonly List<Vector3> Points = new();

            public Solid(GameObject model, Vector3 at, Vector3 euler, float scale)
            {
                root = Object.Instantiate(model);
                root.transform.SetPositionAndRotation(at, Quaternion.Euler(euler));
                root.transform.localScale = Vector3.one * scale;
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh == null) continue;
                    var c = f.gameObject.AddComponent<MeshCollider>();
                    c.sharedMesh = f.sharedMesh;
                    parts.Add(c);
                    var p = f.sharedMesh.vertices;
                    var t = f.sharedMesh.triangles;
                    for (int i = 0; i < t.Length; i += 3)
                        for (int a = 0; a <= 4; a++)
                            for (int b = 0; a + b <= 4; b++)
                                Points.Add(f.transform.TransformPoint((p[t[i]] * a + p[t[i + 1]] * b + p[t[i + 2]] * (4 - a - b)) / 4f));
                }
                backfaces = Physics.queriesHitBackfaces;
                Physics.queriesHitBackfaces = true;
                Physics.SyncTransforms();
            }

            /// <summary>Cuánto se hunde en el objeto la piel que va de <paramref name="inside"/> a <paramref name="skin"/> (m).</summary>
            public float Depth(Vector3 inside, Vector3 skin)
            {
                Vector3 d = skin - inside;
                float length = d.magnitude;
                if (length < 1e-5f) return 0f;
                float deep = 0f;
                foreach (var c in parts) if (c.Raycast(new Ray(inside, d / length), out var hit, length)) deep = Mathf.Max(deep, length - hit.distance);
                return deep;
            }

            public void Dispose()
            {
                Physics.queriesHitBackfaces = backfaces;
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Piel de cada hueso de la mano, en el espacio de su hueso, y por dónde pasa el hueso.</summary>
        private sealed class Flesh
        {
            private readonly Dictionary<Transform, (Vector3 inside, Vector3 skin)[]> all = new();

            public Flesh(SkinnedMeshRenderer r, IEnumerable<Transform> bones, Transform hand, Vector3 palm, Vector3 along)
            {
                var mesh = r.sharedMesh;
                var p = mesh.vertices;
                var w = mesh.boneWeights;
                var bind = mesh.bindposes;
                foreach (var bone in bones)
                {
                    int index = Array.IndexOf(r.bones, bone);
                    if (index < 0) continue;
                    Vector3 end = bone.childCount > 0 && bone != hand ? bone.GetChild(0).localPosition : Vector3.zero;
                    var found = new List<(Vector3, Vector3)>();
                    for (int v = 0; v < p.Length; v++)
                    {
                        if (w[v].boneIndex0 != index || w[v].weight0 < 0.5f) continue;
                        Vector3 s = bind[index].MultiplyPoint3x4(p[v]);
                        if (bone == hand)
                        {
                            Vector3 n = palm.normalized;
                            float way = Vector3.Dot(s, along.normalized) * Scale(bone); // la base del pulgar es blanda: no manda
                            if (Vector3.Dot(s, n) > 0.004f / Scale(bone) && way > 0.055f) found.Add((s - n * (0.022f / Scale(bone)), s));
                            continue;
                        }
                        Vector3 axis = end.sqrMagnitude > 1e-12f ? end : bone.InverseTransformDirection((bone.position - bone.parent.position).normalized) * (0.022f / Scale(bone));
                        float part = Mathf.Clamp(Vector3.Dot(s, axis) / axis.sqrMagnitude, 0f, 1f);
                        if (part > 0.30f || bone.name.Contains("Thumb")) found.Add((axis * part, s));
                    }
                    int step = Mathf.Max(1, found.Count / 300);
                    all[bone] = found.Where((_, i) => i % step == 0).ToArray();
                }
            }

            private static float Scale(Transform t) => Mathf.Max(1e-6f, t.lossyScale.x);

            public float Depth(Transform bone, Solid solid)
            {
                float deep = 0f;
                if (all.TryGetValue(bone, out var skin)) foreach (var (a, b) in skin) deep = Mathf.Max(deep, solid.Depth(bone.TransformPoint(a), bone.TransformPoint(b)));
                return deep;
            }
        }

        /// <summary>Una mano (0 izquierda, 1 derecha) cerrada sobre un objeto colocado como va en el juego.</summary>
        private static (Mesh mesh, Material[] materials, float[] curl) Grip(string name, CharacterSkeleton source, int side, Solid solid, string label, bool card, Style style, Vector3 turn, bool save, List<CharacterSkeleton.HeldPose> poses, string item)
        {
            var copy = Object.Instantiate(source.gameObject);
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.SetActive(true);
            try
            {
                var s = copy.GetComponent<CharacterSkeleton>();
                int upper = side == 0 ? (int)CharacterBone.LeftUpperArm : (int)CharacterBone.RightUpperArm;
                Transform a = s.Real[upper], b = s.Real[upper + 1], c = s.Real[upper + 2];
                Vector3 Flip(Vector3 v) => side == 0 ? new Vector3(-v.x, v.y, v.z) : v;
                var skin = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body_LOD0");
                var fingers = s.Fingers.Where(f => f.Right == (side == 1)).ToArray();
                Transform Bone(string f) => fingers.First(x => x.Bone.name.EndsWith(f, StringComparison.Ordinal)).Bone;
                CharacterSkeleton.Finger Joint(string f) => fingers.First(x => x.Bone.name.EndsWith(f, StringComparison.Ordinal));
                var flesh = new Flesh(skin, fingers.Select(f => f.Bone).Append(c), c, s.PalmNormal[side], s.FingerDirection[side]);

                // ---- Dónde y cómo es de grueso lo que hay en el sitio de la mano ----
                var near = solid.Points.Where(p => p.z > -0.045f && p.z < 0.045f && new Vector2(p.x, p.y).magnitude < 0.045f).ToList();
                if (near.Count < 8) near = solid.Points;
                Vector3 low = near.Aggregate(Vector3.Min), high = near.Aggregate(Vector3.Max), centre = (low + high) * 0.5f;
                Card(solid.Points, out Vector3 middle, out Vector3 face, out Vector3 up, out float half);
                centre.z = label == "Derecha" ? -0.030f : label.EndsWith("Lanzadardos", StringComparison.Ordinal) ? -0.045f : style.At; // a qué altura del mango va la mano

                Vector3 along, inward, elbow, hold, across = default;
                if (card)
                {
                    // Pinza: los dedos por detrás, el pulgar por delante y la carta de cara a quien la mira.
                    inward = face;
                    along = (up * 0.86f + Flip(Vector3.left) * 0.50f).normalized;
                    along = Vector3.ProjectOnPlane(along, inward).normalized;
                    elbow = Flip(CardElbow);
                    hold = middle - up * (half * 0.45f);
                }
                else
                {
                    Vector3 palm = side == 0 ? new Vector3(-style.Palm.x, style.Palm.y, 0f).normalized : PalmFaces.normalized; // como mano derecha; Flip la pasa a la izquierda
                    inward = Flip(palm);
                    across = Flip(Vector3.Cross(Vector3.forward, palm));
                    along = Vector3.forward * Mathf.Cos(style.Angle * Mathf.Deg2Rad) + across * Mathf.Sin(style.Angle * Mathf.Deg2Rad);
                    // El antebrazo llega siempre desde abajo y desde su lado, gire como gire la mano.
                    bool natural = side == 0 && !label.EndsWith("Lanzadardos", StringComparison.Ordinal);
                    elbow = natural ? Quaternion.Inverse(Quaternion.Euler(turn)) * ArmFrom : Flip(FistElbow);
                    // Y si aun así la muñeca se doblaría más de lo que da una mano, el antebrazo entra más en línea con ella.
                    if (natural) elbow = Vector3.RotateTowards(elbow, -along, Mathf.Max(0f, Vector3.Angle(elbow, -along) - WristMax) * Mathf.Deg2Rad, 0f);
                    hold = centre;
                }

                Quaternion hand = Quaternion.LookRotation(along, inward) * Quaternion.Inverse(Quaternion.LookRotation(s.FingerDirection[side], s.PalmNormal[side]));
                a.rotation = Quaternion.FromToRotation(b.position - a.position, -elbow) * a.rotation;
                b.rotation = Quaternion.FromToRotation(c.position - b.position, -elbow) * b.rotation;
                c.rotation = hand;
                s.ForearmRoll = 0.8f;
                s.RollForearm((CharacterBone)upper, side);

                // ---- La palma se acerca hasta tocar ----
                float reach = Vector3.Distance(c.position, Bone("Fingers1").position) * (card ? 1.04f : style.Reach), gap = card ? 0.060f : 0.075f;
                void Place(float g) => a.position += hold - along * reach - inward * g - c.position;
                if (card) foreach (string n in Closing) Joint(n + 1).Bone.localRotation = Joint(n + 1).Rest * Quaternion.AngleAxis(-26f, Joint(n + 1).Axis);
                Place(gap);
                bool Touches() => card ? flesh.Depth(c, solid) > 0.0002f || fingers.Any(f => !f.Bone.name.Contains("Thumb") && flesh.Depth(f.Bone, solid) > 0.0002f) : flesh.Depth(c, solid) > 0.0015f;
                while (gap > 0.012f)
                {
                    Place(gap - 0.001f);
                    if (Touches()) { Place(gap + (card ? 0.0015f : 0f)); break; }
                    gap -= 0.001f;
                }

                // ---- Cada dedo se cierra hasta apoyarse ----
                var curl = new float[12];
                for (int f = 0; f < 4; f++)
                {
                    string finger = Closing[f];
                    var joints = new[] { Joint(finger + 1), Joint(finger + 2), Joint(finger + 3) };
                    var angle = new[] { card ? -26f : -14f, 0f, 0f }; // para una tarjeta la mano se abre plana detrás
                    int free = 0; // la primera articulación que aún puede moverse
                    float Top(int j) => finger == "Index" && style.Index != null ? style.Index[j] : CurlMax[j] * (card ? 0.55f : style.MaxCurl);
                    void Set(int j) => joints[j].Bone.localRotation = joints[j].Rest * Quaternion.AngleAxis(angle[j], joints[j].Axis);
                    for (int j = 0; j < 3; j++) Set(j);
                    for (int step = 0; step < 120 && free < 3; step++)
                    {
                        for (int j = free; j < 3; j++)
                        {
                            angle[j] = Mathf.Min(angle[j] + CurlRate[j], Top(j));
                            Set(j);
                        }
                        int touched = -1;
                        for (int j = free; j < 3; j++) if (flesh.Depth(joints[j].Bone, solid) > (card ? 0.0001f : 0.0012f)) { touched = j; break; }
                        if (touched >= 0 && card) // un papel no cede: se deshace el último paso
                            for (int j = free; j < 3; j++) { angle[j] -= CurlRate[j]; Set(j); }
                        if (touched >= 0) free = touched + 1;
                        if (angle[free < 3 ? free : 2] >= Top(free < 3 ? free : 2) - 0.01f) free++;
                    }
                    if (finger == "Index" && item == "Lanzadardos") for (int j = 0; j < 3; j++) { angle[j] = style.Index[j]; Set(j); } // por dentro del guardamonte, al gatillo
                    for (int j = 0; j < 3; j++) curl[f * 3 + j] = angle[j];
                }
                // Un dedo que no encuentra nada (el objeto acaba antes), o que tropieza nada más empezar, se cierra como su vecino.
                bool Lost(int f) => curl[f * 3] > CurlMax[0] - 1f || curl[f * 3] < -11f;
                int first = style.Index == null ? 0 : 1; // el índice con sitio propio no cuenta
                if (!card && style.MaxCurl >= 1f)
                {
                    var lost = Enumerable.Range(first, 4 - first).Where(Lost).ToArray();
                    foreach (int f in lost)
                    {
                        int neighbour = Enumerable.Range(first, 4 - first).Where(n => !lost.Contains(n)).OrderBy(n => Mathf.Abs(n - f)).DefaultIfEmpty(-1).First();
                        if (neighbour < 0) break;
                        for (int j = 0; j < 3; j++)
                        {
                            curl[f * 3 + j] = curl[neighbour * 3 + j] + (j == 0 ? 4f : 6f) * Mathf.Abs(neighbour - f);
                            var joint = Joint(Closing[f] + (j + 1));
                            joint.Bone.localRotation = joint.Rest * Quaternion.AngleAxis(curl[f * 3 + j], joint.Axis);
                        }
                    }
                }

                // ---- El pulgar, por el otro lado ----
                Transform t1 = Bone("Thumb1"), t2 = Bone("Thumb2"), t3 = Bone("Thumb3");
                Quaternion r1 = t1.localRotation, r2 = t2.localRotation, r3 = t3.localRotation;
                Vector3 last = Quaternion.Inverse(t3.rotation) * (t3.position - t2.position).normalized;
                float thick = Mathf.Clamp(Mathf.Max(high.x - low.x, high.y - low.y) * 0.5f, 0.006f, 0.034f);
                Vector3 outward = card ? face : Flip(new Vector3(0.40f, 0.92f, 0f)).normalized;
                Vector3 tipWay = card ? (up * 0.75f + Flip(Vector3.left) * -0.35f - face * 0.30f).normalized : Flip(new Vector3(-0.42f, -0.10f, 0.90f)).normalized;
                Vector3 thumbSide = (Bone("Index1").position - Bone("Fingers1").position).normalized;
                Vector3 spot = card ? hold + thumbSide * 0.024f - up * 0.004f : new Vector3(centre.x, centre.y, 0.030f);
                if (!card && side == 0)
                {
                    outward = (style.ThumbSide ?? inward * 0.65f - across * 0.76f).normalized;
                    tipWay = (style.ThumbWay ?? Vector3.forward * 0.9f + across * 0.42f).normalized;
                    if (style.Wrap)
                    {
                        outward = (inward * 0.85f - across * 0.52f).normalized;
                        tipWay = (across * 0.80f + inward * 0.10f + Vector3.forward * 0.45f).normalized;
                        spot = new Vector3(centre.x, centre.y, centre.z + 0.036f) + across * 0.006f;
                    }
                    if (style.ThumbSpot is { } fixedSpot) spot = new Vector3(centre.x, centre.y, 0f) + fixedSpot;
                }
                float out_ = card ? 0.006f : style.ThumbSpot != null ? 0.004f : thick * 0.6f;
                for (int step = 0; step < 70; step++, out_ += 0.001f)
                {
                    t1.localRotation = r1; t2.localRotation = r2; t3.localRotation = r3;
                    TwoBone.Solve(t1, t2, t3, spot + outward * out_ - tipWay * 0.012f, style.Wrap ? outward - across : outward + Flip(Vector3.right) * 0.6f, 1f);
                    t3.rotation = Quaternion.FromToRotation(t3.rotation * last, tipWay) * t3.rotation;
                    // En una tarjeta la yema tiene que quedar delante: desde ella hasta los ojos no puede cruzarse el papel.
                    if (card && solid.Depth(t3.position + tipWay * 0.018f, hold + face * 0.15f) > 0f) continue;
                    if (flesh.Depth(t3, solid) < 0.0012f && (card || flesh.Depth(t2, solid) < 0.0015f)) break;
                }

                poses?.Add(new CharacterSkeleton.HeldPose { Item = item, Wrist = c.position, Hand = c.rotation, Fingers = fingers.Select(f => f.Bone.localRotation).ToArray() });
                if (!save) return (null, null, curl);
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                var result = Cut(baked, skin, a, side == 0, out var used);
                Object.DestroyImmediate(baked);
                float wrist = Vector3.Angle(along, -elbow);
                Debug.Log($"[Agarre] {name} {label}: {(card ? "pinza" : "puño")} palma {gap * 1000f:0} mm, índice {curl[0]:0}/{curl[1]:0}/{curl[2]:0}, corazón {curl[3]:0}/{curl[4]:0}/{curl[5]:0}, anular {curl[6]:0}/{curl[7]:0}/{curl[8]:0}, meñique {curl[9]:0}/{curl[10]:0}/{curl[11]:0}, muñeca {wrist:0}°, pulgar a {out_ * 1000f:0} mm, {result.triangles.Length / 3} triángulos");
                var own = source.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Body_LOD0").sharedMaterials;
                return (Save(result, $"FP_{name}_{label}"), used.Select(i => own[i]).ToArray(), curl);
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        /// <summary>Tarjetas, credencial y nota: casi sin grosor. Da su centro, hacia dónde mira (a los ojos) y cuál es su «arriba».</summary>
        private static void Card(List<Vector3> points, out Vector3 middle, out Vector3 face, out Vector3 up, out float half)
        {
            middle = points.Aggregate(Vector3.zero, (s, p) => s + p) / points.Count;
            face = Vector3.back; up = Vector3.up; half = 0.04f;
            // La dirección en la que menos ocupa, buscada alrededor de una semiesfera.
            float best = float.MaxValue;
            for (int i = 0; i < 600; i++)
            {
                float y = 1f - (i + 0.5f) / 600f, r = Mathf.Sqrt(1f - y * y), t = i * 2.39996f;
                var d = new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r);
                float lo = float.MaxValue, hi = float.MinValue;
                for (int k = 0; k < points.Count; k += 1 + points.Count / 1500) { float q = Vector3.Dot(points[k], d); lo = Mathf.Min(lo, q); hi = Mathf.Max(hi, q); }
                if (hi - lo < best) { best = hi - lo; face = d; }
            }
            if (Vector3.Dot(face, new Vector3(0f, 0.35f, -1f)) < 0f) face = -face;
            up = Vector3.ProjectOnPlane(Vector3.up, face).normalized;
            float a = float.MaxValue, b = float.MinValue;
            foreach (var p in points) { float q = Vector3.Dot(p - middle, up); a = Mathf.Min(a, q); b = Mathf.Max(b, q); }
            half = (b - a) * 0.5f;
        }

        /// <summary>Los agarres de un personaje: la linterna en la derecha y cada objeto en la izquierda.</summary>
        private static List<PlayerAppearance.ItemHand> Grips(string name, PlayerLook look, CharacterSkeleton s, List<(Mesh mesh, Material[] materials)> hands)
        {
            var made = new List<PlayerAppearance.ItemHand>();
            var torch = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.FindAssets("Model_Linterna_Mano t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First());
            using (var solid = new Solid(torch, Vector3.zero, Vector3.zero, 1f))
            {
                var (mesh, materials, curl) = Grip(name, s, 1, solid, "Derecha", false, new Style(), Vector3.zero, true, null, null);
                hands.Add((mesh, materials));
                // El cuerpo, visto desde fuera, cierra los dedos lo mismo.
                for (int i = 0; i < s.Fingers.Length; i++)
                {
                    string b = s.Fingers[i].Bone.name;
                    int f = Array.FindIndex(Closing, x => b.Contains(x));
                    if (f >= 0) s.Fingers[i].Closed = curl[f * 3 + (b[b.Length - 1] - '1')];
                }
            }
            hands.Add(FirstPersonHand(name, s, 0)); // por si aparece un objeto sin agarre propio
            foreach (var (item, mesh) in BodyGrips(name, s, true)) made.Add(new PlayerAppearance.ItemHand { Look = look, Item = item, Mesh = mesh });
            return made;
        }

        /// <summary>
        /// La mano izquierda sobre cada objeto. El cuerpo, en el espejo y para los demás, los coge con esa misma postura;
        /// con «save» se guarda además la malla para la vista propia.
        /// </summary>
        private static List<(string item, Mesh mesh)> BodyGrips(string name, CharacterSkeleton s, bool save = false)
        {
            var made = new List<(string, Mesh)>();
            var items = AssetDatabase.FindAssets("t:ItemDefinition").Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            var done = new Dictionary<string, (Mesh mesh, CharacterSkeleton.HeldPose pose)>();
            var poses = new List<CharacterSkeleton.HeldPose>();
            foreach (var item in items)
            {
                if (item.Model == null || item.Kind == ItemKind.Flashlight) continue;
                using var solid = new Solid(item.Model, item.HeldPosition, item.HeldEuler, item.HeldScale);
                bool card = item.Kind is ItemKind.Key or ItemKind.Credential || item.name.Contains("Nota");
                string key = $"{item.HeldPosition}{item.HeldEuler}{item.HeldScale}{(card ? "carta" : item.name)}{(item.Kind == ItemKind.Key ? 1 : 0)}";
                string label = item.name.Replace("Item_", "");
                if (!done.TryGetValue(key, out var one))
                {
                    var got = new List<CharacterSkeleton.HeldPose>();
                    var mesh = Grip(name, s, 0, solid, "Izquierda_" + label, card, StyleOf(label), item.HandEuler, save, got, item.DisplayName).mesh;
                    done[key] = one = (mesh, got[0]);
                }
                made.Add((item.DisplayName, one.mesh));
                var pose = one.pose;
                pose.Item = item.DisplayName;
                pose.Bend = item.Kind == ItemKind.DartGun ? 0f : card ? 32f : 22f; // el arma apunta: no gira
                poses.Add(pose);
            }
            s.Held = poses.ToArray();
            return made;
        }
    }
}

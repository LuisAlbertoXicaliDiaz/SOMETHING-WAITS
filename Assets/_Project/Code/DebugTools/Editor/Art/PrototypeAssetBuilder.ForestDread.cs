using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;
using static SomethingWaits.DebugTools.Editor.SdfSculpt;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El bosque, más tenebroso (usuario, 2026-12-24): muñecos de ramas y hueso colgados sobre los senderos, calaveras en estacas,
    /// un matadero abandonado, niebla a ras de suelo y lo que se asoma (<see cref="ForestDread"/>). Nada de esto da pistas de la misión.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static readonly Vector3 ShamblesAt = new(-36.4f, 0f, -27.4f);
        private static readonly (float x, float z, float yaw)[] SkullStakes =
        {
            (-11.2f, -19.6f, 160f), (-42.8f, -5.2f, 80f), (-31.4f, 23.4f, 110f), (9.4f, 17.6f, 190f), (17.7f, 16.6f, 100f), (38.8f, -5.0f, -90f),
        };

        /// <summary>Sitios donde no pueden crecer árboles.</summary>
        private static IEnumerable<(Vector2 at, float r)> DreadSpots() => SkullStakes.Select(s => (new Vector2(s.x, s.z), 1.1f)).Append((new Vector2(ShamblesAt.x, ShamblesAt.z), 3.6f));

        private static Vector3 OnGround(float x, float z) => V(x, GroundHeight(x, z), z);

        private static void BuildForestDread()
        {
            var m = new PropMesh();
            foreach (var (x, z, yaw) in SkullStakes)
            {
                m.At(OnGround(x, z), yaw);
                m.Cylinder(M.BarkDead, V(0f, -0.1f, 0f), V(0.03f, 1.62f, 0f), 0.035f, 8);
                m.Cylinder(M.BarkDead, V(-0.34f, 1.18f, 0.03f), V(0.36f, 1.26f, 0.03f), 0.018f, 7);
                foreach (float s in new[] { -0.28f, 0.02f, 0.30f }) m.Cylinder(M.Canvas, V(s, 1.20f, 0.03f), V(s * 1.05f, 0.92f + Mathf.Abs(s) * 0.3f, 0.05f), 0.010f, 6);
                m.At(OnGround(x, z) + Quaternion.Euler(0f, yaw, 0f) * V(0.03f, 1.62f, 0f), yaw);
                DeerSkull(m);
            }
            Shambles(m);
            m.At(Vector3.zero);
            m.Build("Tenebroso", labStatic, labMeshes);
            HangCarcasses();
            HangEffigies();
            LowMist();

            var dread = new GameObject("Inquietud").AddComponent<ForestDread>();
            SetRef(dread, "figure", WatcherFigure(dread.transform.parent));
            SetRef(dread, "eyes", WatcherEyes());
        }

        /// <summary>Calavera de ciervo, mirando a +Z, con las cuernas rotas.</summary>
        private static void DeerSkull(PropMesh m)
        {
            var bone = Union(0.03f, Ellipsoid(V(0f, 0.06f, -0.02f), V(0.075f, 0.075f, 0.105f)), Limb(V(0f, 0.045f, 0.05f), V(0f, -0.030f, 0.27f), 0.058f, 0.026f), Limb(V(-0.03f, -0.02f, 0.02f), V(-0.012f, -0.075f, 0.23f), 0.020f, 0.012f), Limb(V(0.03f, -0.02f, 0.02f), V(0.012f, -0.075f, 0.23f), 0.020f, 0.012f));
            bone = SdfSculpt.Cut(bone, Ellipsoid(V(-0.070f, 0.055f, 0.060f), V(0.032f, 0.032f, 0.036f)), 0.012f);
            bone = SdfSculpt.Cut(bone, Ellipsoid(V(0.070f, 0.055f, 0.060f), V(0.032f, 0.032f, 0.036f)), 0.012f);
            bone = SdfSculpt.Cut(bone, Ellipsoid(V(0f, 0.000f, 0.27f), V(0.018f, 0.022f, 0.045f)), 0.008f);
            m.Sculpt(M.OldBone, bone, Box(V(-0.13f, -0.12f, -0.16f), V(0.13f, 0.17f, 0.33f)), 0.011f);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 a = V(s * 0.045f, 0.12f, -0.05f), b = V(s * 0.20f, 0.30f, -0.14f), c = V(s * 0.27f, 0.52f, -0.06f), d = V(s * 0.20f, 0.70f, 0.06f);
                m.Pipe(M.BarkDead, 0.013f, a, b, c, s < 0f ? Vector3.Lerp(c, d, 0.3f) : d); // la izquierda, partida
                m.Pipe(M.BarkDead, 0.009f, b, b + V(s * 0.02f, 0.14f, 0.12f));
                m.Pipe(M.BarkDead, 0.008f, c, c + V(s * 0.10f, 0.10f, 0.08f));
            }
        }

        /// <summary>Careta de cerdo de cuero, mirando a +Z.</summary>
        private static void PigMask(PropMesh m)
        {
            var skin = Union(0.03f, Ellipsoid(V(0f, 0f, 0f), V(0.115f, 0.145f, 0.075f)), Limb(V(0f, -0.030f, 0.05f), V(0f, -0.045f, 0.125f), 0.055f, 0.047f), Ellipsoid(V(-0.105f, 0.130f, 0.0f), V(0.050f, 0.070f, 0.014f)), Ellipsoid(V(0.110f, 0.115f, 0.01f), V(0.050f, 0.066f, 0.014f)));
            foreach (float s in new[] { -1f, 1f })
            {
                skin = SdfSculpt.Cut(skin, Ellipsoid(V(s * 0.050f, 0.040f, 0.070f), V(0.024f, 0.017f, 0.060f)), 0.006f);
                skin = SdfSculpt.Cut(skin, Ellipsoid(V(s * 0.018f, -0.045f, 0.175f), V(0.011f, 0.015f, 0.030f)), 0.005f);
            }
            skin = SdfSculpt.Cut(skin, Ellipsoid(V(0f, -0.115f, 0.075f), V(0.055f, 0.012f, 0.050f)), 0.006f);
            m.Sculpt(M.PigLeather, skin, Box(V(-0.18f, -0.17f, -0.09f), V(0.18f, 0.22f, 0.19f)), 0.011f);
        }

        /// <summary>El matadero: dos postes con una viga y ganchos, una pileta, tajos y una cerca caída.</summary>
        private static void Shambles(PropMesh m)
        {
            const float yaw = 38f; // hacia el sendero
            Vector3 at = OnGround(ShamblesAt.x, ShamblesAt.z);
            Vector3 L(float x, float y, float z) => V(x, y, z);
            m.At(at, yaw);
            foreach (float x in new[] { -1.7f, 1.7f })
            {
                m.Cylinder(M.Bark, L(x, -0.3f, 0f), L(x * 0.97f, 2.75f, 0f), 0.10f, 12);
                m.Cylinder(M.Bark, L(x * 0.98f, 1.9f, 0f), L(x * 0.55f, 2.62f, 0f), 0.05f, 9);
                m.Collider(L(x, 1.2f, 0f), L(0.24f, 2.4f, 0.24f));
            }
            m.Cylinder(M.Bark, L(-2.1f, 2.70f, 0f), L(2.1f, 2.78f, 0f), 0.09f, 12);
            // Pileta de madera y tajo con el hacha clavada.
            m.Box(M.BoardsDark, L(0.1f, 0.16f, 1.0f), L(1.9f, 0.06f, 0.52f), 0.01f);
            foreach (float z in new[] { 0.74f, 1.26f }) m.Box(M.BoardsDark, L(0.1f, 0.32f, z), L(1.96f, 0.30f, 0.05f), 0.01f);
            foreach (float x in new[] { -0.86f, 1.06f }) m.Box(M.BoardsDark, L(x, 0.32f, 1.0f), L(0.05f, 0.30f, 0.52f), 0.01f);
            m.Box(M.TankBlood, L(0.1f, 0.30f, 1.0f), L(1.86f, 0.02f, 0.48f), 0f);
            m.Collider(L(0.1f, 0.24f, 1.0f), L(2.0f, 0.48f, 0.6f));
            m.Cylinder(M.Logs, L(-2.3f, -0.1f, 1.7f), L(-2.3f, 0.55f, 1.7f), 0.30f, 16);
            m.Collider(L(-2.3f, 0.26f, 1.7f), L(0.56f, 0.56f, 0.56f));
            m.Cylinder(M.WoodWorn, L(-2.26f, 0.60f, 1.66f), L(-1.90f, 1.12f, 1.42f), 0.018f, 8);
            m.Solid(M.MetalRust, L(-2.29f, 0.60f, 1.68f), L(0.05f, 0.16f, 0.13f), 0.008f, Quaternion.Euler(0f, -32f, 30f));
            // Cerca caída del corral.
            var r = new System.Random(808);
            for (int i = 0; i < 6; i++)
            {
                float x = -2.6f + i * 1.05f, lean = (float)r.NextDouble() * 26f - 13f;
                m.Box(M.BoardsDark, L(x, 0.42f, -1.9f), L(0.10f, 1.05f, 0.07f), 0.01f, Quaternion.Euler(lean * 0.5f, 0f, lean));
                if (i % 5 < 4) m.Box(M.BoardsDark, L(x + 0.5f, 0.30f + 0.32f * (i % 2), -1.86f), L(1.15f, 0.12f, 0.03f), 0.006f, Quaternion.Euler(0f, 0f, lean * 0.8f));
            }
            // Caretas clavadas en los postes. Ninguna mira al sitio: miran al sendero.
            var turn = Quaternion.Euler(0f, yaw, 0f);
            foreach (var (p, tilt) in new[] { (L(-1.69f, 1.62f, 0.13f), 8f), (L(1.69f, 1.86f, 0.13f), -10f), (L(1.70f, 1.36f, 0.13f), 22f) })
            {
                m.At(at + turn * p, yaw + tilt);
                PigMask(m);
            }
            // Huesos amontonados.
            m.At(at, yaw);
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = L(2.2f + (float)r.NextDouble() * 0.8f, 0.05f + (float)r.NextDouble() * 0.16f, 1.2f + (float)r.NextDouble() * 0.8f);
                Vector3 d = Quaternion.Euler((float)r.NextDouble() * 50f - 25f, (float)r.NextDouble() * 360f, 0f) * Vector3.forward * (0.10f + (float)r.NextDouble() * 0.13f);
                m.Cylinder(M.OldBone, p - d, p + d, 0.013f, 7);
                m.Sphere(M.OldBone, p - d, 0.022f, 8);
                m.Sphere(M.OldBone, p + d, 0.021f, 8);
            }
            foreach (var (x, z, w, d, decal) in new[] { (0f, 0.1f, 2.6f, 2.2f, M.DecalPool), (0.6f, 2.3f, 1.2f, 3.0f, M.DecalSmear), (-2.1f, 1.4f, 1.3f, 1.3f, M.DecalSplat) })
            {
                Vector3 p = at + turn * V(x, 0f, z);
                H.Floor(m, decal, V(p.x, GroundHeight(p.x, p.z) + 0.025f, p.z), yaw + x * 20f, w, d);
            }
            m.At(Vector3.zero);
        }

        /// <summary>Lo que quedó en los ganchos. Se mece al pasar al lado.</summary>
        private static void HangCarcasses()
        {
            Vector3 at = OnGround(ShamblesAt.x, ShamblesAt.z);
            var turn = Quaternion.Euler(0f, 38f, 0f);
            foreach (var (x, meat) in new[] { (-0.95f, false), (0.05f, true), (1.0f, false) })
            {
                var pivot = new GameObject("Gancho").transform;
                pivot.SetParent(labDynamic, false);
                pivot.SetPositionAndRotation(at + turn * V(x, 2.66f, 0f), turn * Quaternion.Euler(0f, x * 40f, 0f));
                var m = new PropMesh();
                float down = meat ? 0.34f : 0.8f + x * 0.12f;
                for (float y = 0f; y < down; y += 0.055f) m.Box(M.MetalRust, V(0f, -y, 0f), V(0.034f, 0.046f, 0.012f), 0.004f, Quaternion.Euler(0f, y / 0.055f % 2f < 1f ? 0f : 90f, 0f));
                m.Pipe(M.MetalRust, 0.011f, V(0f, -down, 0f), V(0f, -down - 0.12f, 0f), V(0.03f, -down - 0.19f, 0f), V(0.075f, -down - 0.17f, 0f), V(0.08f, -down - 0.11f, 0f));
                if (meat)
                {
                    // Un costillar abierto en canal, boca abajo.
                    var side = Union(0.05f, Ellipsoid(V(0.02f, -1.02f, 0f), V(0.21f, 0.40f, 0.17f)), Limb(V(0.02f, -0.72f, 0f), V(0.04f, -0.42f, 0f), 0.10f, 0.045f), Limb(V(0.10f, -1.30f, 0.02f), V(0.16f, -1.62f, 0.10f), 0.06f, 0.028f), Limb(V(-0.08f, -1.30f, 0.02f), V(-0.12f, -1.58f, 0.13f), 0.06f, 0.028f));
                    side = SdfSculpt.Cut(side, Ellipsoid(V(0.02f, -1.06f, 0.16f), V(0.075f, 0.33f, 0.17f)), 0.03f);
                    m.Sculpt(M.DryMeat, side, Box(V(-0.26f, -1.70f, -0.20f), V(0.26f, -0.36f, 0.20f)), 0.022f);
                    for (int i = 0; i < 7; i++)
                        foreach (float s in new[] { -1f, 1f })
                            m.Pipe(M.OldBone, 0.008f, V(0.02f + s * 0.02f, -0.84f - i * 0.065f, -0.02f), V(0.02f + s * 0.105f, -0.86f - i * 0.065f, 0.05f), V(0.02f + s * 0.095f, -0.87f - i * 0.065f, 0.145f));
                }
                m.Build("Malla_Gancho", pivot, labMeshes, isStatic: false);
                pivot.gameObject.AddComponent<HangingSway>();
            }
        }

        /// <summary>Muñecos de ramas atadas con una calavera de pájaro, colgados de los pinos que asoman a los senderos.</summary>
        private static void HangEffigies()
        {
            var parent = new GameObject("Munecos").transform;
            parent.SetParent(labDynamic, false);
            var meshes = Enumerable.Range(0, 3).Select(EffigyMesh).ToArray();
            var used = new List<Vector2>();
            foreach (Transform tree in forestNature.Find("Arboles"))
            {
                Vector3 p = tree.position;
                var at = new Vector2(p.x, p.z);
                if (used.Count >= 16 || used.Any(u => (u - at).sqrMagnitude < 81f) || SiteDistance(p.x, p.z) < 3.2f || !tree.TryGetComponent(out CapsuleCollider _)) continue;
                float here = TrailDistance(p.x, p.z, out bool slab);
                if (here < 1.2f || here > 2.6f || slab) continue;
                // Hacia dónde queda el sendero.
                float best = here;
                Vector3 to = Vector3.zero;
                for (int a = 0; a < 16; a++)
                {
                    Vector3 d = Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward;
                    float t = TrailDistance(p.x + d.x, p.z + d.z, out _);
                    if (t < best) { best = t; to = d; }
                }
                if (to == Vector3.zero) continue;
                int n = used.Count;
                used.Add(at);
                float reach = Mathf.Min(1.35f, here), top = p.y + 3.25f + n % 3 * 0.22f;
                var branch = new PropMesh();
                Vector3 end = V(p.x, top, p.z) + to * reach;
                branch.Pipe(M.BarkDead, 0.032f, V(p.x, top - 0.25f, p.z), Vector3.Lerp(V(p.x, top - 0.25f, p.z), end, 0.55f) + Vector3.up * 0.10f, end);
                branch.Build("Rama_" + n, parent, labMeshes);
                var pivot = new GameObject("Muneco_" + n).transform;
                pivot.SetParent(parent, false);
                pivot.SetPositionAndRotation(end, Quaternion.LookRotation(-to) * Quaternion.Euler(0f, n * 47f % 60f - 30f, 0f));
                var (mesh, materials) = meshes[n % meshes.Length];
                var go = new GameObject("Malla");
                go.transform.SetParent(pivot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                pivot.gameObject.AddComponent<HangingSway>();
            }
            Debug.Log($"[PrototypeAssetBuilder] Muñecos colgados: {used.Count}.");
        }

        private static (Mesh, Material[]) EffigyMesh(int kind)
        {
            var m = new PropMesh();
            float rope = 0.42f + kind * 0.10f, k = 1f + kind * 0.12f;
            Vector3 B(float x, float y, float z = 0f) => V(x * k, -rope - y * k, z * k);
            m.Cylinder(M.Canvas, Vector3.zero, B(0f, 0f), 0.006f, 6);
            void Twig(Vector3 a, Vector3 b, float r) => m.Cylinder(M.BarkDead, a, b, r, 6);
            Twig(B(0f, 0.10f), B(0.01f, 0.62f), 0.017f);
            Twig(B(0.015f, 0.12f, 0.02f), B(-0.02f, 0.60f, 0.015f), 0.012f);
            Twig(B(-0.30f, 0.16f), B(0.31f, 0.24f), 0.013f);
            Twig(B(-0.29f, 0.17f), B(-0.35f, 0.40f, 0.03f), 0.010f);
            Twig(B(0.30f, 0.24f), B(0.34f, 0.46f, 0.02f), 0.010f);
            Twig(B(0f, 0.58f), B(-0.16f, 0.98f), 0.013f);
            Twig(B(0.01f, 0.58f), B(0.17f, 0.94f, 0.02f), 0.013f);
            for (int i = 0; i < 4; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 hand = s < 0f ? B(-0.35f, 0.40f, 0.03f) : B(0.34f, 0.46f, 0.02f);
                    Twig(hand, hand + V((i - 1.5f) * 0.030f, -0.10f - i % 2 * 0.03f, 0.01f), 0.0035f);
                }
            for (int i = 0; i < 3; i++) Twig(B(-0.10f + i * 0.01f, 0.32f + i * 0.07f, 0.02f), B(0.10f, 0.34f + i * 0.07f, 0.02f), 0.006f); // costillas
            foreach (float y in new[] { 0.18f, 0.22f, 0.57f, 0.60f }) m.Cylinder(M.Canvas, B(-0.026f, y), B(0.030f, y + 0.012f), 0.026f, 8);
            // La cabeza: calavera pequeña de pico largo.
            Vector3 c = B(0f, 0.02f, 0.02f);
            var skull = Union(0.02f, Ellipsoid(c, V(0.050f, 0.050f, 0.056f)), Limb(c + V(0f, -0.012f, 0.03f), c + V(0f, -0.055f, 0.17f), 0.026f, 0.006f));
            foreach (float s in new[] { -1f, 1f }) skull = SdfSculpt.Cut(skull, Ellipsoid(c + V(s * 0.040f, 0.004f, 0.022f), V(0.021f, 0.021f, 0.023f)), 0.006f);
            m.Sculpt(M.OldBone, skull, Box(c + V(-0.09f, -0.10f, -0.08f), c + V(0.09f, 0.08f, 0.20f)), 0.009f);
            for (int i = 0; i < 5; i++) Twig(c + V((i - 2) * 0.012f, 0.03f, -0.02f), c + V((i - 2) * 0.060f, 0.17f - Mathf.Abs(i - 2) * 0.03f, -0.05f), 0.0040f);
            var mesh = m.ToMesh("Muneco_" + kind, out var materials);
            UnityEditor.AssetDatabase.AddObjectToAsset(mesh, labMeshes);
            return (mesh, materials);
        }

        /// <summary>Alguien demasiado alto, con los brazos hasta las rodillas y la cabeza torcida. Se asoma y se esconde: no da tiempo a verle la cara, que no tiene.</summary>
        private static Transform WatcherFigure(Transform parent)
        {
            var m = new PropMesh();
            var body = Union(0.06f, Ellipsoid(V(0f, 1.42f, 0f), V(0.17f, 0.30f, 0.11f)), Ellipsoid(V(0f, 1.05f, 0f), V(0.12f, 0.17f, 0.09f)), Limb(V(0f, 1.68f, 0.01f), V(0.05f, 1.90f, 0.05f), 0.055f, 0.045f));
            body = Union(0.02f, body, Turned(V(0.10f, 2.02f, 0.06f), V(0.085f, 0.135f, 0.10f), Quaternion.Euler(0f, 0f, -34f)));
            foreach (float s in new[] { -1f, 1f })
                body = Union(0.03f, body, Limb(V(s * 0.17f, 1.62f, 0f), V(s * 0.27f, 1.12f, 0.02f), 0.050f, 0.034f), Limb(V(s * 0.27f, 1.12f, 0.02f), V(s * 0.25f, 0.58f, 0.10f), 0.034f, 0.026f),
                    Limb(V(s * 0.25f, 0.58f, 0.10f), V(s * 0.24f, 0.36f, 0.13f), 0.022f, 0.008f), Limb(V(s * 0.26f, 0.58f, 0.10f), V(s * 0.31f, 0.38f, 0.12f), 0.018f, 0.007f),
                    Limb(V(s * 0.09f, 0.98f, 0f), V(s * 0.12f, 0.50f, 0.03f), 0.072f, 0.045f), Limb(V(s * 0.12f, 0.50f, 0.03f), V(s * 0.11f, 0.02f, 0f), 0.045f, 0.034f));
            m.Sculpt(M.Silhouette, body, Box(V(-0.42f, -0.06f, -0.20f), V(0.42f, 2.24f, 0.26f)), 0.026f);
            var go = m.Build("Silueta", labDynamic, labMeshes, isStatic: false);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        private static Transform WatcherEyes()
        {
            var m = new PropMesh();
            foreach (float s in new[] { -1f, 1f }) m.Sphere(M.EyeShine, V(s * 0.058f, 0f, 0f), 0.021f, 12);
            var go = m.Build("Ojos", labDynamic, labMeshes, isStatic: false);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        /// <summary>Niebla pegada al suelo en hondonadas y orilla: láminas tumbadas que se cruzan despacio.</summary>
        private static void LowMist()
        {
            var parent = new GameObject("Niebla_Baja").transform;
            parent.SetParent(labDynamic, false);
            int n = 0;
            foreach (var (x, z) in new[] { (-9f, -21.5f), (-34.5f, -24.5f), (-41.5f, -3f), (-19f, 3.4f), (-14f, 24f), (6f, 15f), (20.5f, 17f), (31.5f, 14.5f), (23f, -9.5f), (37.6f, -5f), (4f, 30f), (-26f, 27f) })
            {
                var system = CampParticles(parent, "Niebla_" + n++, 0f, 16, 1.25f, out var main, out var renderer);
                system.transform.position = OnGround(x, z) + Vector3.up * 0.34f;
                system.transform.rotation = Quaternion.identity;
                main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 13f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.240f, 0.268f, 0.292f, 0.62f);
                var shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = V(9f, 0.42f, 9f);
                var wind = system.velocityOverLifetime;
                wind.enabled = true;
                wind.space = ParticleSystemSimulationSpace.World;
                wind.x = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
                wind.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                wind.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.12f);
                Fade(system, 0.3f, 1f, 0.65f);
                renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                renderer.maxParticleSize = 4f;
                renderer.sharedMaterial = M.CampSmoke;
            }
        }
    }
}

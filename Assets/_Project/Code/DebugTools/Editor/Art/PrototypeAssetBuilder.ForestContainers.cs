using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using R = SomethingWaits.World.MissionItemRole;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Sitios de búsqueda propios del bosque (usuario, 2026-12-24): ropero, alacena, baúl y leñera en las cabañas; tocones huecos,
    /// mochilas, hieleras, cajas de pesca, colmenas y una despensa contra osos al aire libre. Se abren como los demás muebles (D-20).
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>Lo que está al aire libre: sin sala, solo para los muebles de fuera.</summary>
        private const string OutdoorZone = "Bosque";

        private static Dictionary<string, ScatterZone> WithOutdoors(IEnumerable<ScatterZone> zones)
        {
            var all = zones.ToDictionary(z => z.Name);
            if (forest) all[OutdoorZone] = new ScatterZone(OutdoorZone, plan.fence.x0, plan.fence.x1, plan.fence.z0, plan.fence.z1, allowedRoles: all["Comedor"].AllowedRoles);
            return all;
        }

        /// <summary>El sitio despejado más cercano al pensado, con el suelo casi llano y sitio para abrir.</summary>
        private static bool FindOutdoorSpot(ContainerSpec spec, ref Vector3 at)
        {
            if (TowerDistance(at.x, at.z) < 0f) return true; // en el cobertizo de la torre: suelo llano y sitio exacto
            const int mask = ~((1 << ProbeLayer) | (1 << 1));
            var (size, _) = FurnitureSize(spec.Kind);
            var rot = Quaternion.Euler(0f, spec.Yaw ?? 0f, 0f);
            for (float r = 0f; r < 1.7f; r += 0.2f)
                for (int i = 0; i < (r < 0.1f ? 1 : 12); i++)
                {
                    Vector3 p = spec.Hint + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * r;
                    p.y = GroundHeight(p.x, p.z);
                    float low = p.y, high = p.y;
                    foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    {
                        Vector3 c = p + rot * V(sx * size.x * 0.5f, 0f, sz * size.z * 0.5f);
                        float y = GroundHeight(c.x, c.z);
                        low = Mathf.Min(low, y);
                        high = Mathf.Max(high, y);
                    }
                    if (high - low > 0.14f) continue;
                    if (Physics.CheckBox(p + rot * V(0f, 1.05f, 0.35f), V(size.x * 0.5f + 0.1f, 0.75f, size.z * 0.5f + 0.45f), rot, mask, QueryTriggerInteraction.Ignore)) continue;
                    at = V(p.x, (low + p.y) * 0.5f, p.z);
                    return true;
                }
            return false;
        }

        /// <summary>Armarios de puerta: ropero, alacena y despensa de chapa. Devuelve dónde queda el objeto.</summary>
        private static Vector3 CampCabinet(Furniture kind, PropMesh body, PropMesh leaf, Transform hinge, Material paint, float w, float h, float d)
        {
            const float t = 0.032f;
            bool bear = kind == Furniture.BearLocker, tall = kind == Furniture.Wardrobe;
            Material wood = bear ? M.MetalGreen : tall ? M.BoardsDark : M.Boards, trim = bear ? M.MetalDark : M.WoodWorn;
            float foot = bear ? 0.14f : 0.07f, front = d * 0.5f + 0.014f;
            body.Solid(wood, V(0f, h - t * 0.5f, 0f), V(w, t, d), 0.006f);
            body.Solid(wood, V(0f, foot + t * 0.5f, 0f), V(w, t, d), 0.006f);
            foreach (float s in new[] { -1f, 1f }) body.Solid(wood, V(s * (w - t) * 0.5f, (h + foot) * 0.5f, 0f), V(t, h - foot, d), 0.006f);
            body.Solid(wood, V(0f, (h + foot) * 0.5f, (t - d) * 0.5f), V(w, h - foot, t), 0.006f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) body.Box(trim, V(sx * (w * 0.5f - 0.05f), foot * 0.5f, sz * (d * 0.5f - 0.05f)), V(0.07f, foot, 0.07f), 0.008f);
            hinge.localPosition = V(-w * 0.5f, 0f, front);
            float mid = (h + foot) * 0.5f, leafH = h - foot - 0.01f;
            leaf.Solid(wood, V(w * 0.5f, mid, 0f), V(w, leafH, 0.026f), 0.005f);
            foreach (float y in new[] { foot + 0.10f, h - 0.10f }) leaf.Box(M.MetalRust, V(0.035f, y, 0.012f), V(0.09f, 0.035f, 0.016f), 0.004f); // bisagras

            if (bear)
            {
                body.Box(M.MetalGreen, V(0f, h + 0.03f, 0.02f), V(w + 0.08f, 0.03f, d + 0.12f), 0.006f, Quaternion.Euler(4f, 0f, 0f));
                leaf.Box(M.MetalYellow, V(w * 0.5f, h * 0.72f, 0.015f), V(0.34f, 0.22f, 0.004f), 0f);
                // Zarpazos hasta la chapa desnuda: algo ha probado a abrirla.
                for (int i = 0; i < 4; i++) leaf.Box(M.MetalBare, V(w * 0.34f + i * 0.055f, h * 0.44f - i * 0.012f, 0.0142f), V(0.008f, 0.30f - i % 2 * 0.06f, 0.002f), 0f, Quaternion.Euler(0f, 0f, 14f));
                leaf.Box(M.MetalDark, V(w - 0.10f, h * 0.56f, 0.035f), V(0.12f, 0.16f, 0.05f), 0.01f);
                body.Solid(M.MetalGrey, V(0f, 0.60f, 0f), V(w - 2f * t, 0.02f, d - t), 0.002f);
                return V(0f, 0.614f, 0.04f);
            }

            // Cuarterones y tirador de porcelana.
            int panels = tall ? 2 : 1;
            for (int i = 0; i < panels; i++)
            {
                float ph = leafH / panels, y = foot + ph * (i + 0.5f);
                foreach (float s in new[] { -1f, 1f })
                {
                    leaf.Box(trim, V(w * 0.5f + s * (w * 0.5f - 0.045f), y, 0.016f), V(0.075f, ph - 0.01f, 0.012f), 0.004f);
                    leaf.Box(trim, V(w * 0.5f, y + s * (ph * 0.5f - 0.045f), 0.016f), V(w - 0.10f, 0.075f, 0.012f), 0.004f);
                }
            }
            if (paint != null) leaf.Box(paint, V(w * 0.5f, h - 0.055f, 0.024f), V(w * 0.86f, 0.05f, 0.004f), 0f); // color de la tarjeta que lo abre
            leaf.Sphere(M.MetalWhite, V(w - 0.055f, Mathf.Min(1.02f, h * 0.60f), 0.042f), 0.020f, 12);
            body.Box(trim, V(0f, h + 0.012f, 0.01f), V(w + 0.05f, 0.028f, d + 0.05f), 0.008f);
            if (!tall) return V(0f, foot + t + 0.004f, 0.02f);
            body.Solid(wood, V(0f, 0.98f, 0f), V(w - 2f * t, 0.022f, d - t), 0.002f);
            body.Cylinder(M.WoodWorn, V(-w * 0.5f + t, h - 0.14f, -0.02f), V(w * 0.5f - t, h - 0.14f, -0.02f), 0.013f, 8);
            foreach (var (x, mat) in new[] { (-0.24f, M.SuitDark), (-0.17f, M.Canvas) }) body.Box(mat, V(x, h - 0.46f, -0.05f), V(0.05f, 0.56f, 0.34f), 0.02f); // ropa colgada
            return V(0.06f, 0.995f, 0.02f);
        }

        /// <summary>Lo que se abre levantando la tapa: la bisagra va detrás, arriba. Devuelve dónde queda el objeto.</summary>
        private static Vector3 CampChest(Furniture kind, PropMesh body, PropMesh leaf, Transform hinge, float w, float h, float d)
        {
            // La tapa, abierta, ocupa sitio por detrás: ese hueco queda entre el mueble y la pared.
            float gap = LidGap(kind);
            body.At(V(0f, 0f, gap * 0.5f));
            Vector3 inside = ChestParts(kind, body, leaf, hinge, w, h, d - gap);
            body.At(Vector3.zero);
            hinge.localPosition += V(0f, 0f, gap * 0.5f);
            return inside + V(0f, 0f, gap * 0.5f);
        }

        private static float LidGap(Furniture kind) => kind switch { Furniture.Trunk => 0.18f, Furniture.WoodBox => 0.09f, _ => 0f };

        private static Vector3 ChestParts(Furniture kind, PropMesh body, PropMesh leaf, Transform hinge, float w, float h, float d)
        {
            float back = -d * 0.5f;
            hinge.localPosition = V(0f, h, back);
            // Caja abierta por arriba, con doble fondo a la altura en que se ve y se alcanza lo de dentro.
            void Tub(Material mat, float t, float bottom, Material lining, float bevel = 0.006f)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    body.Solid(mat, V(s * (w - t) * 0.5f, h * 0.5f, 0f), V(t, h, d), bevel);
                    body.Solid(mat, V(0f, h * 0.5f, s * (d - t) * 0.5f), V(w, h, t), bevel);
                }
                body.Solid(lining, V(0f, bottom * 0.5f, 0f), V(w - t, bottom, d - t), 0f);
            }

            switch (kind)
            {
                case Furniture.Trunk:
                {
                    Tub(M.Boards, 0.03f, 0.20f, M.Canvas);
                    foreach (float x in new[] { -w * 0.5f + 0.04f, -0.18f, 0.18f, w * 0.5f - 0.04f })
                    {
                        body.Box(M.MetalRust, V(x, h * 0.5f, d * 0.5f + 0.003f), V(0.045f, h, 0.008f), 0.002f);
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i * 36f + 18f, r = 0.5f * d;
                            leaf.Box(M.MetalRust, V(x, 0.02f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.135f, r - Mathf.Cos(a * Mathf.Deg2Rad) * r), V(0.045f, 0.010f, 0.20f), 0.002f, Quaternion.Euler(-Mathf.Atan2(Mathf.Cos(a * Mathf.Deg2Rad) * 0.13f, Mathf.Sin(a * Mathf.Deg2Rad) * r) * Mathf.Rad2Deg, 0f, 0f));
                        }
                    }
                    // Tapa abombada de duelas.
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 36f + 18f, r = 0.5f * d;
                        leaf.Box(M.BoardsDark, V(0f, 0.012f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.128f, r - Mathf.Cos(a * Mathf.Deg2Rad) * r * 0.97f), V(w, 0.022f, 0.19f), 0.004f, Quaternion.Euler(-Mathf.Atan2(Mathf.Cos(a * Mathf.Deg2Rad) * 0.13f, Mathf.Sin(a * Mathf.Deg2Rad) * r) * Mathf.Rad2Deg, 0f, 0f));
                    }
                    foreach (float s in new[] { -1f, 1f }) leaf.Box(M.Boards, V(s * (w * 0.5f - 0.014f), 0.05f, d * 0.5f), V(0.024f, 0.10f, d * 0.92f), 0.004f);
                    leaf.Collider(V(0f, 0.07f, d * 0.5f), V(w, 0.14f, d));
                    leaf.Box(M.MetalYellow, V(0f, 0.00f, d + 0.012f), V(0.10f, 0.12f, 0.016f), 0.004f);
                    foreach (float s in new[] { -1f, 1f }) body.Pipe(M.Rubber, 0.012f, V(s * (w * 0.5f + 0.005f), 0.34f, -0.09f), V(s * (w * 0.5f + 0.03f), 0.29f, 0f), V(s * (w * 0.5f + 0.005f), 0.34f, 0.09f));
                    return V(0f, 0.205f, 0.02f);
                }
                case Furniture.Stump:
                {
                    const int staves = 14;
                    float r = w * 0.5f - 0.06f;
                    for (int i = 0; i < staves; i++)
                    {
                        var turn = Quaternion.Euler(0f, i * 360f / staves, 0f);
                        float tall = h - 0.02f + (i * 7 % 5 - 2) * 0.008f;
                        body.Box(M.Bark, turn * V(0f, tall * 0.5f - 0.06f, r), V(2f * r * Mathf.Tan(Mathf.PI / staves) + 0.05f, tall + 0.12f, 0.09f), 0.025f, turn);
                        if (i % 3 == 0) body.Cylinder(M.Bark, turn * V(0f, 0.20f, r), turn * V(0f, -0.10f, r + 0.32f), 0.075f, 9, 0.02f); // raíces
                    }
                    foreach (float s in new[] { -1f, 1f })
                    {
                        body.Collider(V(s * (r - 0.02f), h * 0.5f, 0f), V(0.09f, h, r * 1.7f));
                        body.Collider(V(0f, h * 0.5f, s * (r - 0.02f)), V(r * 1.7f, h, 0.09f));
                    }
                    body.Cylinder(M.Soil, V(0f, 0f, 0f), V(0f, 0.24f, 0f), r, 20);
                    body.Collider(V(0f, 0.12f, 0f), V(r * 1.6f, 0.24f, r * 1.6f));
                    leaf.Cylinder(M.Bark, V(0f, 0f, -back), V(0f, 0.055f, -back), r + 0.045f, 22, 0.012f);
                    leaf.Cylinder(M.WoodWorn, V(0f, 0.055f, -back), V(0f, 0.060f, -back), r - 0.01f, 22, 0f);
                    leaf.Box(M.MossRoof, V(-0.16f, 0.062f, -back - 0.12f), V(0.34f, 0.02f, 0.26f), 0.01f, Quaternion.Euler(0f, 25f, 0f));
                    leaf.Collider(V(0f, 0.03f, -back), V(r * 1.8f, 0.06f, r * 1.8f));
                    return V(0f, 0.245f, 0f);
                }
                case Furniture.Backpack:
                {
                    Tub(M.Canvas, 0.045f, h - 0.24f, M.SuitDark, 0.02f);
                    body.Box(M.Canvas, V(0f, 0.20f, d * 0.5f + 0.045f), V(0.32f, 0.26f, 0.12f), 0.04f); // bolsillo
                    body.Box(M.BoardsDark, V(0f, 0.32f, d * 0.5f + 0.06f), V(0.33f, 0.05f, 0.11f), 0.015f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        body.Box(M.Canvas, V(s * (w * 0.5f + 0.04f), 0.20f, 0f), V(0.11f, 0.28f, 0.20f), 0.04f);
                        body.Box(M.SuitDark, V(s * 0.13f, h * 0.55f, d * 0.5f + 0.006f), V(0.035f, h * 0.72f, 0.012f), 0.003f);
                        body.Pipe(M.SuitDark, 0.02f, V(s * 0.12f, h - 0.04f, back), V(s * 0.15f, h * 0.55f, back - 0.09f), V(s * 0.17f, 0.10f, back));
                        leaf.Box(M.SuitDark, V(s * 0.13f, -0.05f, d + 0.045f), V(0.035f, 0.17f, 0.010f), 0.003f);
                        leaf.Box(M.MetalBare, V(s * 0.13f, -0.10f, d + 0.052f), V(0.05f, 0.03f, 0.008f), 0.002f);
                    }
                    leaf.Solid(M.Canvas, V(0f, 0.025f, d * 0.5f + 0.01f), V(w + 0.03f, 0.07f, d + 0.06f), 0.03f);
                    leaf.Box(M.Canvas, V(0f, -0.03f, d + 0.032f), V(w * 0.94f, 0.12f, 0.02f), 0.008f);
                    leaf.Cylinder(M.MetalTeal, V(-w * 0.52f, 0.12f, d * 0.5f), V(w * 0.52f, 0.12f, d * 0.5f), 0.075f, 16, 0.02f); // esterilla enrollada
                    return V(0f, h - 0.235f, 0f);
                }
                case Furniture.Cooler:
                {
                    Tub(M.MetalRed, 0.05f, 0.15f, M.MetalWhite, 0.018f);
                    body.Box(M.MetalWhite, V(0f, h - 0.05f, d * 0.5f + 0.002f), V(w * 0.98f, 0.07f, 0.01f), 0.003f);
                    body.Cylinder(M.MetalDark, V(w * 0.5f, 0.07f, 0.10f), V(w * 0.5f + 0.03f, 0.07f, 0.10f), 0.022f, 10); // tapón de desagüe
                    leaf.Solid(M.MetalWhite, V(0f, 0.035f, d * 0.5f), V(w + 0.03f, 0.07f, d + 0.03f), 0.02f);
                    leaf.Box(M.MetalDark, V(0f, 0.01f, d + 0.022f), V(0.12f, 0.06f, 0.02f), 0.005f);
                    foreach (float s in new[] { -1f, 1f }) body.Pipe(M.MetalWhite, 0.012f, V(s * (w * 0.5f), h - 0.13f, -0.13f), V(s * (w * 0.5f + 0.045f), h - 0.18f, 0f), V(s * (w * 0.5f), h - 0.13f, 0.13f));
                    return V(0f, 0.155f, 0f);
                }
                case Furniture.TackleBox:
                {
                    Tub(M.MetalGreen, 0.025f, 0.06f, M.MetalDark);
                    body.Box(M.MetalGrey, V(-w * 0.27f, h - 0.06f, back + 0.09f), V(w * 0.38f, 0.03f, 0.13f), 0.004f); // bandeja con anzuelos y flotadores
                    for (int i = 0; i < 3; i++) body.Sphere(i == 1 ? M.MetalWhite : M.MetalRed, V(-w * 0.38f + i * 0.07f, h - 0.032f, back + 0.09f), 0.016f, 10);
                    leaf.Solid(M.MetalGreen, V(0f, 0.02f, d * 0.5f), V(w + 0.012f, 0.04f, d + 0.012f), 0.008f);
                    foreach (float s in new[] { -1f, 1f }) leaf.Box(M.Chrome, V(s * w * 0.30f, -0.01f, d + 0.010f), V(0.04f, 0.06f, 0.010f), 0.003f);
                    leaf.Pipe(M.Rubber, 0.010f, V(-0.10f, 0.04f, d * 0.5f), V(-0.07f, 0.085f, d * 0.5f), V(0.07f, 0.085f, d * 0.5f), V(0.10f, 0.04f, d * 0.5f));
                    body.Cylinder(M.WoodWorn, V(-0.62f, 0.02f, 0.26f), V(0.95f, 0.02f, 0.34f), 0.010f, 7); // la caña, en el suelo
                    return V(0.06f, 0.066f, 0.03f);
                }
                case Furniture.WoodBox:
                {
                    Tub(M.WoodWorn, 0.04f, 0.42f, M.BarkDead);
                    foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) body.Box(M.BoardsDark, V(s * (w * 0.5f - 0.04f), h * 0.5f, z * (d * 0.5f + 0.012f)), V(0.08f, h, 0.024f), 0.005f);
                    foreach (float y in new[] { 0.27f, 0.54f }) body.Box(M.MetalDark, V(0f, y, d * 0.5f + 0.001f), V(w - 0.16f, 0.010f, 0.004f), 0f); // juntas entre tablas
                    for (int i = 0; i < 6; i++) if (i != 3) body.Cylinder(i % 2 == 0 ? M.BarkDead : M.Bark, V(-w * 0.40f + i * 0.19f, 0.47f, back + 0.06f), V(-w * 0.40f + i * 0.19f, 0.47f, -0.02f), 0.075f, 9);
                    leaf.Solid(M.BoardsDark, V(0f, 0.025f, d * 0.5f + 0.02f), V(w + 0.08f, 0.04f, d + 0.08f), 0.008f);
                    foreach (float s in new[] { -1f, 1f }) leaf.Box(M.WoodWorn, V(s * w * 0.34f, 0.052f, d * 0.5f + 0.02f), V(0.09f, 0.022f, d + 0.02f), 0.005f);
                    return V(0.02f, 0.425f, 0.16f);
                }
                default: // Colmena: cajones pintados sobre patas, con tejadillo de chapa
                {
                    float floor = h - 0.24f;
                    foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) body.Box(M.WoodWorn, V(s * (w * 0.5f - 0.05f), 0.13f, z * (d * 0.5f - 0.05f)), V(0.06f, 0.26f, 0.06f), 0.006f);
                    body.Solid(M.MetalWhite, V(0f, (0.26f + floor) * 0.5f, 0f), V(w, floor - 0.26f, d), 0.008f);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        body.Solid(M.MetalWhite, V(s * (w - 0.03f) * 0.5f, (h + floor) * 0.5f, 0f), V(0.03f, h - floor, d), 0.004f);
                        body.Solid(M.MetalWhite, V(0f, (h + floor) * 0.5f, s * (d - 0.03f) * 0.5f), V(w, h - floor, 0.03f), 0.004f);
                    }
                    foreach (float y in new[] { 0.50f, floor }) body.Box(M.MetalDark, V(0f, y, 0f), V(w + 0.004f, 0.008f, d + 0.004f), 0f);
                    body.Box(M.WoodWorn, V(0f, 0.285f, d * 0.5f + 0.05f), V(w * 0.9f, 0.022f, 0.12f), 0.004f); // piquera
                    body.Box(M.Rubber, V(0f, 0.315f, d * 0.5f + 0.001f), V(w * 0.62f, 0.026f, 0.004f), 0f);
                    foreach (float x in new[] { -0.19f, -0.14f }) body.Box(M.WoodWorn, V(x, floor + 0.10f, 0f), V(0.022f, 0.18f, d - 0.08f), 0.003f); // cuadros que quedan
                    leaf.Solid(M.MetalBare, V(0f, 0.03f, d * 0.5f), V(w + 0.05f, 0.07f, d + 0.05f), 0.008f);
                    leaf.Box(M.Rock, V(0.05f, 0.10f, d * 0.5f), V(0.20f, 0.09f, 0.16f), 0.035f, Quaternion.Euler(0f, 30f, 0f));
                    return V(0.06f, floor + 0.005f, 0f);
                }
            }
        }
    }
}

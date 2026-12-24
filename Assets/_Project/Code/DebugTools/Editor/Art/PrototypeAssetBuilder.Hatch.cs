using System.Collections.Generic;
using System.Linq;
using SomethingWaits.World;
using UnityEngine;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Compuerta en el suelo de la Cisterna (usuario, 2026-12-24): bajo el agua no se abre; con el sótano vacío, sí.
    /// El hueco mide 0,60 m: caben los objetos, pero no una persona, así que nadie se queda dentro.
    /// También pone lo que guardan siempre la compuerta y las dos cajas fuertes, fuera del reparto de la misión.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private const float HatchX = 5f, HatchZ = -15f, HatchHole = 0.60f, HatchDepth = 0.36f;

        /// <summary>El suelo del sótano, en cuatro piezas alrededor del hueco.</summary>
        private static void BasementFloorWithHatch(PropMesh m)
        {
            const float half = HatchHole * 0.5f + 0.04f; // justo por fuera de la chapa del hueco: si coinciden, parpadean
            void Piece(float x0, float x1, float z0, float z1) =>
                m.Solid(M.FloorConcrete, V((x0 + x1) * 0.5f, BaseY - 0.1f, (z0 + z1) * 0.5f), V(x1 - x0, 0.2f, z1 - z0), 0f);
            Piece(BaseX0, HatchX - half, BaseZ0, BaseZ1);
            Piece(HatchX + half, BaseX1, BaseZ0, BaseZ1);
            Piece(HatchX - half, HatchX + half, BaseZ0, HatchZ - half);
            Piece(HatchX - half, HatchX + half, HatchZ + half, BaseZ1);
        }

        private static void BuildDrainHatch()
        {
            const float o = HatchHole, half = o * 0.5f, d = HatchDepth, lid = 0.76f, top = d + 0.03f;
            // La raíz va en el fondo del hueco: así sabe que lo de dentro no se coge con la tapa cerrada.
            var root = Interactive("Compuerta_Cisterna", B(HatchX, -d, HatchZ), 0f, out var audio);
            audio.maxDistance = 34f;
            var body = new PropMesh();
            body.Solid(M.MetalRust, V(0f, -0.02f, 0f), V(o + 0.08f, 0.04f, o + 0.08f), 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                body.Solid(M.MetalRust, V(s * (half + 0.02f), d * 0.5f, 0f), V(0.04f, d, o + 0.08f), 0f);
                body.Solid(M.MetalRust, V(0f, d * 0.5f, s * (half + 0.02f)), V(o, d, 0.04f), 0f);
                // Marco a ras de suelo, con franja de aviso y tornillos.
                body.Solid(M.MetalDark, V(s * (half + 0.10f), d + 0.012f, 0f), V(0.20f, 0.024f, o + 0.40f), 0.004f);
                body.Solid(M.MetalDark, V(0f, d + 0.012f, s * (half + 0.10f)), V(o, 0.024f, 0.20f), 0.004f);
                body.Box(M.Hazard, V(s * (half + 0.145f), d + 0.0255f, 0f), V(0.09f, 0.003f, o + 0.38f), 0f);
                body.Box(M.Hazard, V(0f, d + 0.0255f, s * (half + 0.145f)), V(o + 0.20f, 0.003f, 0.09f), 0f);
                foreach (float z in new[] { -1f, 1f }) body.Cylinder(M.Chrome, V(s * (half + 0.15f), d + 0.024f, z * (half + 0.15f)), V(s * (half + 0.15f), d + 0.036f, z * (half + 0.15f)), 0.018f, 6);
                body.Box(M.GlowAmber, V(s * (half - 0.004f), d - 0.05f, 0f), V(0.006f, 0.012f, o * 0.7f), 0f); // luz de dentro
            }
            body.Box(M.MetalDark, V(0.34f, top + 0.045f, half + 0.12f), V(0.11f, 0.09f, 0.07f), 0.01f); // caja del piloto

            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(root.transform, false);
            hinge.localPosition = V(0f, top, -lid * 0.5f);
            var leaf = new PropMesh();
            leaf.Solid(M.MetalTeal, V(0f, 0.018f, lid * 0.5f), V(lid, 0.036f, lid), 0.012f);
            foreach (float s in new[] { -1f, 1f })
            {
                leaf.Box(M.MetalRust, V(s * lid * 0.34f, 0.042f, lid * 0.5f), V(0.05f, 0.014f, lid - 0.08f), 0.004f); // nervios
                leaf.Cylinder(M.MetalBare, V(s * 0.24f - 0.06f, 0.02f, 0f), V(s * 0.24f + 0.06f, 0.02f, 0f), 0.026f, 14);
                leaf.Box(M.MetalBare, V(s * 0.17f, 0.045f, lid - 0.05f), V(0.09f, 0.03f, 0.05f), 0.006f); // pestillos
            }
            var leafGo = new GameObject("Leaf");
            leafGo.transform.SetParent(hinge, false);
            leaf.Fill(leafGo, labMeshes);

            // Volante de cierre, plano sobre la tapa.
            var w = new PropMesh();
            var round = Enumerable.Range(0, 13).Select(i => i * Mathf.PI * 2f / 12f).Select(a => new Vector2(0.15f + Mathf.Cos(a) * 0.013f, Mathf.Sin(a) * 0.013f + 0.013f)).ToArray();
            w.Lathe(M.MetalRed, V(0f, 0.030f, 0f), Vector3.up, round, 36, smooth: true);
            w.Cylinder(M.MetalDark, V(0f, 0f, 0f), V(0f, 0.055f, 0f), 0.028f, 16, 0.004f);
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
                w.Cylinder(M.MetalRed, V(0f, 0.043f, 0f) + dir * 0.02f, V(0f, 0.043f, 0f) + dir * 0.15f, 0.010f, 10);
            }
            var wheel = w.Build("Volante", hinge, labMeshes, V(0f, 0.036f, lid * 0.5f), isStatic: false).transform;

            GameObject Pilot(string name, Material glow)
            {
                var p = new PropMesh();
                p.Sphere(glow, V(0.34f, top + 0.095f, half + 0.12f), 0.026f, 16);
                return p.Build(name, root.transform, labMeshes, isStatic: false);
            }
            var red = Pilot("Piloto_Cerrada", M.GlowRed);
            var green = Pilot("Piloto_Abierta", M.GlowGreen);
            body.Fill(root, labMeshes);

            var hatch = root.AddComponent<NetworkContainer>();
            SetRef(hatch, "audioSource", audio);
            SetRef(hatch, "hinge", hinge);
            SetString(hatch, "noun", "compuerta");
            SetProperty(hatch, "hingeAxis", p => p.vector3Value = Vector3.right);
            SetProperty(hatch, "insideLocal", p => p.vector3Value = V(0f, 0.004f, 0f));
            SetProperty(hatch, "bodySize", p => p.vector3Value = V(o + 0.1f, top, o + 0.1f));
            SetFloat(hatch, "openAngle", -100f);
            SetFloat(hatch, "swingSeconds", 1.1f);
            SetBool(hatch, "startLocked", true);
            SetInt(hatch, "openStimulus", (int)StimulusType.DoorFast);
            SetInt(hatch, "sound", 2);
            var drain = root.AddComponent<DrainHatch>();
            SetRef(drain, "pump", Object.FindAnyObjectByType<BilgePumpPanel>());
            SetRef(drain, "audioSource", audio);
            SetRef(drain, "wheel", wheel);
            var visual = root.AddComponent<LockedVisual>();
            SetRef(visual, "owner", hatch);
            SetArray(visual, "whileLocked", new Object[] { red });
            SetArray(visual, "whileUnlocked", new Object[] { green });
        }

        /// <summary>
        /// Lo que hay siempre dentro, sea cual sea la dificultad. En las cajas fuertes va al fondo: delante queda el sitio del reparto,
        /// donde puede tocar la tarjeta negra.
        /// </summary>
        private static void BuildGuaranteedLoot(Transform pickups, GameObject prefab)
        {
            var hatch = GameObject.Find("Compuerta_Cisterna").transform;
            Pickup(pickups, prefab, "Compuerta_Lanzadardos", dartGunItem, hatch.TransformPoint(V(0f, 0.004f, -0.12f)));
            Pickup(pickups, prefab, "Compuerta_Jeringa", syringeItem, hatch.TransformPoint(V(0f, 0.004f, 0.15f)));
            var inSafe = new Dictionary<string, Inventory.ItemDefinition> { ["CajaFuerte_Despacho"] = syringeItem, ["CajaFuerte_Oficina_Muelle"] = dartGunItem };
            foreach (var (spec, safe) in builtContainers)
                if (inSafe.TryGetValue(spec.Name, out var item))
                    Pickup(pickups, prefab, spec.Name, item, safe.transform.TransformPoint(V(0f, 0.034f, -0.12f)));
        }
    }
}

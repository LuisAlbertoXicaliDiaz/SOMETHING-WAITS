using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Inventory;
using SomethingWaits.Missions;
using SomethingWaits.World;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using R = SomethingWaits.World.MissionItemRole;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Misión del bosque: juntar las seis muestras del 07, una por zona (SpecimenHunt). Con las seis se encienden los generadores y, con ellos,
    /// se abre la barrera de la carretera. Las tarjetas y herramientas del laboratorio abren aquí las salas cerradas, donde puede estar alguna.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        // ---------------- Datos ----------------

        private static ScatterZone[] ForestZones()
        {
            const R t0 = R.RedKeycard | R.AnyTool | R.BoltCutter | R.Battery, tool = R.BlackKeycard | R.Credential | R.Battery, security = R.AnyTool | R.BlackKeycard | R.Credential | R.Battery;
            return new[]
            {
                new ScatterZone("Vestibulo", -3.8f, 3.8f, -5.8f, 0.8f, easy: true, allowedRoles: t0),
                new ScatterZone("Pasillo", -12.8f, 12.8f, 1.2f, 3.2f, allowedRoles: R.Battery),
                new ScatterZone("Laboratorio", -12.8f, -4.2f, -5.8f, 0.8f, allowedRoles: t0),
                new ScatterZone("Control", 4.2f, 12.8f, -5.8f, 0.8f, easy: true, allowedRoles: R.Battery),
                new ScatterZone("Archivo", -3.8f, 3.8f, 3.6f, 9.8f, allowedRoles: t0),
                new ScatterZone("Comedor", -30.8f, -22.2f, -15.8f, -5.2f, allowedRoles: t0),
                new ScatterZone("Cocina", -35.8f, -31.2f, -15.8f, -9.2f, allowedRoles: t0),
                new ScatterZone("Cabana1", -40.8f, -35.2f, 4.2f, 9.3f, allowedRoles: t0),
                new ScatterZone("Cabana2", -38.8f, -33.2f, 16.7f, 21.8f, allowedRoles: t0),
                new ScatterZone("Cabana3", -25.8f, -20.2f, 17.2f, 22.3f, allowedRoles: t0),
                new ScatterZone("Embarcadero", -8.8f, -2.2f, 19.7f, 25.3f, allowedRoles: t0),
                new ScatterZone("Garaje", 23.7f, 29.8f, -28.8f, -17.2f, allowedRoles: t0),
                new ScatterZone("GarajeOeste", 19.2f, 23.6f, -28.8f, -21.2f, allowedRoles: t0),
                new ScatterZone("Calderas", 30.2f, 38.8f, -28.8f, -17.2f, allowedRoles: t0),
                new ScatterZone("Torre", TowerAt.x - CabinX + 0.1f, TowerAt.x + CabinX - 0.1f, TowerAt.z + CabinFront + 0.1f, TowerAt.z + CabinRear - 0.1f, floor: TowerDeck, allowedRoles: t0),

                new ScatterZone("Enfermeria", -12.8f, -4.2f, 3.6f, 9.8f, requiredAccess: MissionAccessFlags.Screwdriver, allowedRoles: tool),
                new ScatterZone("CabanaGuarda", -40.8f, -34.2f, 30.2f, 35.8f, requiredAccess: MissionAccessFlags.Crowbar, allowedRoles: tool),
                new ScatterZone("Bunker", 26.2f, 39.8f, 24.2f, 35.8f, requiredAccess: MissionAccessFlags.RedKeycard, allowedRoles: security),
                new ScatterZone("Transmision", 24.2f, 31.8f, -2.8f, 3.3f, requiredAccess: MissionAccessFlags.RedKeycard, allowedRoles: security),
                new ScatterZone("CamaraFria", -35.8f, -31.2f, -8.8f, -5.2f, requiredAccess: MissionAccessFlags.BlueKeycard, allowedRoles: t0),
                new ScatterZone("AlmacenGaraje", 19.2f, 23.3f, -20.8f, -17.2f, requiredAccess: MissionAccessFlags.GreenKeycard, allowedRoles: t0),
                new ScatterZone("Direccion", 4.2f, 12.8f, 3.6f, 9.8f, requiredAccess: MissionAccessFlags.FinalZone, allowedRoles: R.Fuse | R.Battery),
            }.Concat(WestZones()).ToArray();
        }

        private static ContainerSpec[] ForestContainers() => new[]
        {
            new ContainerSpec("Armario_Vestibulo", Furniture.LowCabinet, LockBy.None, "Vestibulo", V(-3.4f, 0f, -5.4f)),
            new ContainerSpec("Vitrina_Laboratorio", Furniture.Reagents, LockBy.None, "Laboratorio", V(-4.7f, 0f, -4.8f)),
            new ContainerSpec("Armario_Archivo", Furniture.Cupboard, LockBy.None, "Archivo", V(-3.4f, 0f, 7.6f)),
            new ContainerSpec("Nevera_Enfermeria", Furniture.Fridge, LockBy.None, "Enfermeria", V(-4.6f, 0f, 7.2f)),
            new ContainerSpec("Vitrina_Enfermeria", Furniture.Reagents, LockBy.Blue, "Enfermeria", V(-12.4f, 0f, 8.8f)),
            new ContainerSpec("Armario_Comedor", Furniture.Cupboard, LockBy.None, "Comedor", V(-22.6f, 0f, -12.4f)),
            new ContainerSpec("Taquilla_Comedor", Furniture.Wardrobe, LockBy.None, "Comedor", V(-26.8f, 0f, -15.4f)),
            new ContainerSpec("Nevera_CamaraFria", Furniture.Fridge, LockBy.None, "CamaraFria", V(-35.4f, 0f, -7.6f)),
            new ContainerSpec("Taquilla_Cabana1", Furniture.Trunk, LockBy.None, "Cabana1", V(-37.0f, 0f, 9.0f)),
            new ContainerSpec("Taquilla_Cabana2", Furniture.Wardrobe, LockBy.Green, "Cabana2", V(-33.6f, 0f, 17.4f)),
            new ContainerSpec("Armario_Cabana3", Furniture.Trunk, LockBy.None, "Cabana3", V(-20.6f, 0f, 18.0f)),
            new ContainerSpec("CajaFuerte_Guarda", Furniture.Safe, LockBy.Code, "CabanaGuarda", V(-34.6f, 0f, 32.0f)),
            new ContainerSpec("Taquilla_Guarda", Furniture.Wardrobe, LockBy.None, "CabanaGuarda", V(-37.4f, 0f, 35.4f)),
            new ContainerSpec("Caja_Embarcadero", Furniture.Crate, LockBy.Crowbar, "Embarcadero", V(-2.8f, 0f, 24.8f)),
            new ContainerSpec("Armario_Embarcadero", Furniture.Trunk, LockBy.None, "Embarcadero", V(-2.6f, 0f, 21.6f)),
            new ContainerSpec("Taquilla_Garaje", Furniture.Trunk, LockBy.None, "GarajeOeste", V(19.6f, 0f, -28.0f)),
            new ContainerSpec("Jaula_Garaje", Furniture.Cage, LockBy.BoltCutter, "Garaje", V(24.6f, 0f, -17.6f)),
            new ContainerSpec("CajaFuerte_Garaje", Furniture.Safe, LockBy.Code, "AlmacenGaraje", V(23.0f, 0f, -19.2f)),
            new ContainerSpec("Taquilla_AlmacenGaraje", Furniture.Cupboard, LockBy.None, "AlmacenGaraje", V(21.6f, 0f, -17.6f)),
            new ContainerSpec("Armario_Calderas", Furniture.WoodBox, LockBy.None, "Calderas", V(38.4f, 0f, -20.6f)),
            new ContainerSpec("Armario_Bunker", Furniture.LowCabinet, LockBy.None, "Bunker", V(30.6f, 0f, 31.5f)),
            new ContainerSpec("Caja_Bunker", Furniture.Crate, LockBy.Crowbar, "Bunker", V(26.8f, 0f, 24.8f)),
            new ContainerSpec("Vitrina_Bunker", Furniture.Reagents, LockBy.Blue, "Bunker", V(33.5f, 0f, 32.4f)),
            new ContainerSpec("Taquilla_Transmision", Furniture.Locker, LockBy.None, "Transmision", V(31.4f, 0f, -2.2f)),
            // La torre.
            new ContainerSpec("Baul_Torre", Furniture.Trunk, LockBy.None, "Torre", TowerAt + V(CabinX - 0.40f, TowerDeck, -0.55f), -90f),
            new ContainerSpec("Alacena_Torre", Furniture.Cupboard, LockBy.None, "Torre", TowerAt + V(-2.95f, TowerDeck, CabinRear - 0.30f), 180f),
            new ContainerSpec("Lenera_Torre", Furniture.WoodBox, LockBy.None, "Torre", TowerAt + V(1.42f, TowerDeck, CabinFront + 0.44f), 0f),
            new ContainerSpec("Baul_Cobertizo", Furniture.Trunk, LockBy.None, OutdoorZone, TowerAt + V(1.55f, 0f, -1.26f), 180f),
            // Al aire libre, a un paso de los senderos (usuario, 2026-12-24: menos muebles de laboratorio y más de bosque).
            new ContainerSpec("Hielera_Acampada", Furniture.Cooler, LockBy.None, OutdoorZone, V(-25.7f, 0f, -23.9f), 180f),
            new ContainerSpec("Mochila_Acampada", Furniture.Backpack, LockBy.None, OutdoorZone, V(-19.4f, 0f, -27.0f), -20f),
            new ContainerSpec("Tocon_Cabanas", Furniture.Stump, LockBy.None, OutdoorZone, V(-27.2f, 0f, 15.8f), 215f),
            new ContainerSpec("Tocon_Oeste", Furniture.Stump, LockBy.None, OutdoorZone, V(-20.9f, 0f, 1.2f), -80f),
            new ContainerSpec("Colmena_Guarda", Furniture.Beehive, LockBy.None, OutdoorZone, V(-34.2f, 0f, 26.7f), 10f),
            new ContainerSpec("CajaPesca_Orilla", Furniture.TackleBox, LockBy.None, OutdoorZone, V(10.2f, 0f, 17.9f), 195f),
            new ContainerSpec("Lenera_Comedor", Furniture.WoodBox, LockBy.None, OutdoorZone, V(-36.9f, 0f, -8.6f), -90f),
            new ContainerSpec("Lenera_Cabana1", Furniture.WoodBox, LockBy.None, OutdoorZone, V(-38.6f, 0f, 10.4f), 0f),
            new ContainerSpec("Osera_Merendero", Furniture.BearLocker, LockBy.None, OutdoorZone, V(9.2f, 0f, 12.6f), 10f),
            new ContainerSpec("Tocon_Este", Furniture.Stump, LockBy.None, OutdoorZone, V(21.9f, 0f, 13.6f), -85f),
            new ContainerSpec("Mochila_Bunker", Furniture.Backpack, LockBy.None, OutdoorZone, V(34.2f, 0f, 15.1f), -40f),
            new ContainerSpec("Mochila_Torre", Furniture.Backpack, LockBy.None, OutdoorZone, V(9.2f, 0f, -20.6f), 0f),
            new ContainerSpec("Tocon_Calderas", Furniture.Stump, LockBy.None, OutdoorZone, V(26.2f, 0f, -9.9f), 205f),
            new ContainerSpec("Colmena_Mantenimiento", Furniture.Beehive, LockBy.None, OutdoorZone, V(39.2f, 0f, -5.5f), -90f),
        }.Concat(WestContainers()).ToArray();

        /// <summary>Dónde puede haber una muestra: zona (SpecimenHunt.Areas), si está bajo llave, y el sitio. Con altura, es ese punto exacto; sin ella, el apoyo libre más cercano.</summary>
        private static readonly (int area, bool locked, string name, float x, float z, float? y)[] ForestSpecimens = new (int area, bool locked, string name, float x, float z, float? y)[]
        {
            (0, false, "Laboratorio", -10.5f, -5.4f, null), (0, false, "Control", 8.5f, -5.1f, 0.775f), (0, false, "Archivo", 2.4f, 8.7f, null),
            (0, true, "Enfermeria", -9.7f, 9.3f, null), (0, true, "Direccion", 10.6f, 7.0f, null),
            (1, false, "Comedor", -25.1f, -13.4f, null), (1, false, "Cocina", -34.0f, -12.1f, null), (1, false, "Acampada", -22.9f, -25.6f, 0.38f), (1, true, "CamaraFria", -34.0f, -8.4f, null),
            (2, false, "Cabana1", -38.15f, 4.9f, 0.775f), (2, false, "Cabana2", -34.6f, 21.5f, null), (2, false, "Cabana3", -21.75f, 21.7f, 0.775f), (2, true, "CabanaGuarda", -35.4f, 35.15f, 0.775f),
            (3, false, "Muelle", -5.2f, 33.2f, 0f), (3, false, "Embarcadero", -7.7f, 20.1f, null), (3, false, "Merendero", 5.9f, 12.7f, 0.772f),
            (4, false, "Garaje", 26.9f, -28.4f, null), (4, false, "Calderas", 33.0f, -28.0f, null), (4, true, "AlmacenGaraje", 22.9f, -17.8f, null),
            (5, false, "Antena", 32.85f, 7.85f, 0.352f), (5, true, "Transmision", 29.3f, -2.1f, 0.775f), (5, true, "Bunker", 31.6f, 35.15f, 0.775f), (5, true, "Bunker_Sala", 35.4f, 33.2f, null),
        }.Concat(WestSpecimens).ToArray();

        /// <summary>Como lo dice la antena cuando la línea está conectada.</summary>
        private static string PlaceName(string spot) => spot switch
        {
            "Laboratorio" => "laboratorio",
            "Control" => "sala de control",
            "Archivo" => "archivo",
            "Enfermeria" => "enfermería",
            "Direccion" => "dirección",
            "Comedor" => "comedor",
            "Cocina" => "cocina",
            "Acampada" => "acampada",
            "CamaraFria" => "cámara fría",
            "Cabana1" => "cabaña 1",
            "Cabana2" => "cabaña 2",
            "Cabana3" => "cabaña 3",
            "Cabana4" => "cabaña 4",
            "Cabana6" => "cabaña 6",
            "Cabana7" => "cabaña 7",
            "CabanaGuarda" => "cabaña del guarda",
            "Muelle" => "punta del muelle",
            "Embarcadero" => "embarcadero",
            "Merendero" => "merendero",
            "Garaje" => "garaje",
            "Calderas" => "calderas",
            "AlmacenGaraje" => "almacén del garaje",
            "Antena" => "pie de la antena",
            "Transmision" => "sala de transmisión",
            "Bunker" => "búnker",
            "Bunker_Sala" => "fondo del búnker",
            _ => spot,
        };

        private static Object[] BuildSpecimens()
        {
            var probes = BuildProbes();
            var made = new List<Object>();
            foreach (var (area, locked, name, x, z, y) in ForestSpecimens)
            {
                Vector3 at = V(x, y ?? 0f, z);
                if (y == null)
                {
                    float best = float.PositiveInfinity;
                    for (float dx = -1.3f; dx <= 1.3f; dx += 0.1f)
                        for (float dz = -1.3f; dz <= 1.3f; dz += 0.1f)
                        {
                            if (!Rests(x + dx, z + dz, 0f, out var p)) continue;
                            float cost = dx * dx + dz * dz + (p.y < 0.3f ? 2f : 0f); // mejor sobre un mueble
                            if (cost >= best) continue;
                            best = cost;
                            at = p;
                        }
                    if (float.IsInfinity(best))
                    {
                        Debug.LogWarning($"[PrototypeAssetBuilder] Sin apoyo para la muestra de {name}");
                        continue;
                    }
                }
                else at.y += name == "Acampada" ? GroundHeight(x, z) : 0f;
                made.Add(BuildSpecimen("Muestra_" + name, at, area, locked));
                Physics.SyncTransforms();
            }
            Object.DestroyImmediate(probes.gameObject);
            Debug.Log("[PrototypeAssetBuilder] Muestras del 07: " + string.Join(", ", made.Select(s => $"{s.name} {((Component)s).transform.position}")));
            return made.ToArray();
        }

        private static NetworkSpecimen BuildSpecimen(string name, Vector3 at, int area, bool locked)
        {
            var root = Interactive(name, at, name.Length * 47f, out var audio);
            audio.maxDistance = 12f;
            var m = new PropMesh();
            foreach (float y in new[] { 0.02f, 0.285f })
            {
                m.Cylinder(M.MetalDark, V(0f, y - 0.02f, 0f), V(0f, y + 0.02f, 0f), 0.078f, 24, 0.006f);
                for (int i = 0; i < 6; i++) m.Cylinder(M.MetalBare, Quaternion.Euler(0f, i * 60f, 0f) * V(0f, y + 0.018f, 0.066f), Quaternion.Euler(0f, i * 60f, 0f) * V(0f, y + 0.026f, 0.066f), 0.006f, 6, 0f);
            }
            for (int i = 0; i < 3; i++) m.Cylinder(M.MetalDark, Quaternion.Euler(0f, i * 120f + 60f, 0f) * V(0f, 0.03f, 0.072f), Quaternion.Euler(0f, i * 120f + 60f, 0f) * V(0f, 0.28f, 0.072f), 0.005f, 8);
            m.Cylinder(M.Rubber, V(-0.045f, 0.34f, 0f), V(0.045f, 0.34f, 0f), 0.009f, 8); // asa
            foreach (float s in new[] { -1f, 1f }) m.Cylinder(M.MetalDark, V(s * 0.045f, 0.30f, 0f), V(s * 0.045f, 0.345f, 0f), 0.006f, 8);
            m.Cylinder(M.GlassGreen, V(0f, 0.038f, 0f), V(0f, 0.268f, 0f), 0.064f, 28, 0.004f);
            m.Panel(M.Image("etiqueta_07"), V(0f, 0.115f, -0.0665f), Vector3.back, new Vector2(0.074f, 0.074f));
            var jar = m.Build("Frasco", root.transform, labMeshes, isStatic: false);
            var b = new PropMesh();
            var rng = new System.Random(name.Length * 31 + area);
            b.Sphere(M.Flesh, Vector3.zero, 0.030f, 14);
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0f) * Vector3.forward;
                b.Sphere(i % 4 == 0 ? M.GlowRed : M.Flesh, d * 0.027f, 0.010f + (float)rng.NextDouble() * 0.010f, 10);
                b.Cylinder(M.Flesh, d * 0.02f, d * 0.049f, 0.0035f, 6);
            }
            var content = b.Build("Contenido", jar.transform, labMeshes, V(0f, 0.17f, 0f), isStatic: false);
            var glow = PointLight(jar.transform, V(0f, 0.17f, 0f), new Color(1f, 0.16f, 0.10f), 0.9f, 2.6f);
            var box = root.AddComponent<BoxCollider>();
            box.center = V(0f, 0.18f, 0f);
            box.size = V(0.20f, 0.36f, 0.20f);
            var specimen = root.AddComponent<NetworkSpecimen>();
            SetRef(specimen, "audioSource", audio);
            SetInt(specimen, "area", area);
            SetBool(specimen, "locked", locked);
            SetString(specimen, "place", PlaceName(name.Replace("Muestra_", string.Empty)));
            SetRef(specimen, "jar", jar);
            SetRef(specimen, "content", content.transform);
            SetRef(specimen, "glow", glow);
            return specimen;
        }

        /// <summary>Rejillas a ras de suelo: solo en interiores.</summary>
        private static readonly (Vector3 wall, Vector3 normal)[] ForestVents =
        {
            (V(-12.85f, 0f, -4.5f), Vector3.right), (V(5.4f, 0f, -5.85f), Vector3.forward), (V(-3.85f, 0f, 8.7f), Vector3.right),
            (V(-35.85f, 0f, -12.4f), Vector3.right), (V(-22.15f, 0f, -5.8f), Vector3.left), (V(32.6f, 0f, -28.85f), Vector3.forward), (V(29.85f, 0f, -27.2f), Vector3.left),
            (V(26.15f, 0f, 34.6f), Vector3.right), (V(33.15f, 0f, 27.2f), Vector3.right),
        };

        private static readonly Vector3[] ForestSpawns = new Vector3[]
        {
            V(-28.5f, 0f, 11f), V(27f, 0f, 9.4f), V(-41f, 0f, -6f), V(26f, 0f, -11.8f), V(19.8f, 0f, 17.6f), V(-14.4f, 0f, 25f), V(-33f, 0f, -24.5f), V(35f, 0f, 18f),
        }.Concat(WestSpawns).ToArray();

        private static Vector3[] ForestTerritory() => new[]
        {
            // El primero es el punto abierto de referencia: la carretera.
            V(1.2f, 0f, -17f), V(2f, 0f, -26f), V(0f, 0f, -9.6f), V(10f, 0f, -25.8f), V(-10f, 0f, -10f), V(-18f, 0f, -10f), V(-21.4f, 0f, -2f), V(-25f, 0f, 5f), V(-28.5f, 0f, 11f),
            V(-19f, 0f, 3.6f), V(-41f, 0f, -9f), V(-41.2f, 0f, -2f), V(-33f, 0f, 13f), V(-29.5f, 0f, 21f), V(-24f, 0f, 29f), V(-36f, 0f, 28.9f), V(-14.4f, 0f, 25f), V(-11f, 0f, 16.4f),
            V(-3f, 0f, 13.6f), V(6f, 0f, 14.6f), V(14f, 0f, 16.4f), V(20f, 0f, 20.5f), V(23f, 0f, 26f), V(19.6f, 0f, 14f), V(22f, 0f, 8f), V(30f, 0f, 14f), V(35.6f, 0f, 19f), V(36.6f, 0f, -1f),
            V(37.2f, 0f, -9f), V(22f, 0f, -10f), V(17.5f, 0f, -4f), V(33f, 0f, -15f), V(-7f, 0f, -20.5f), V(-15f, 0f, -23.5f), V(-28f, 0f, -26f), V(-38f, 0f, -19.4f),
            // Interiores sin llave.
            V(0f, 0f, -2.6f), V(-8f, 0f, -3.8f), V(9.6f, 0f, -2.4f), V(0f, 0f, 2.2f), V(-10f, 0f, 2.2f), V(10f, 0f, 2.2f), V(-0.6f, 0f, 6.4f),
            V(-26.8f, 0f, -10.6f), V(-32.4f, 0f, -13.6f), V(-37.4f, 0f, 6.8f), V(-36f, 0f, 19.6f), V(-23f, 0f, 19.8f), V(-5.6f, 0f, 22.4f),
            V(22f, 0f, -24.4f), V(27.4f, 0f, -20.4f), V(33f, 0f, -21f), V(29f, 0f, 29.5f), V(37f, 0f, 29.5f), V(36.4f, 0f, 32.4f), V(28f, 0f, 1f),
            // La torre, al pie y arriba.
            TowerAt + V(0f, 0f, -5.2f), TowerAt + V(-4.15f, TowerDeck, -0.8f),
        }.Concat(WestTerritory).ToArray();

        private static void BuildForestPuddles(Transform parent)
        {
            Puddle(parent, "Charco_Laboratorio", V(-6.2f, 0f, -4.0f), new Vector2(1.1f, 0.8f), 3);
            Puddle(parent, "Charco_Cocina", V(-34.2f, 0f, -13.8f), new Vector2(1.1f, 0.7f), 7);
            Puddle(parent, "Charco_Calderas", V(32.4f, 0f, -25.2f), new Vector2(1.4f, 1.0f), 11);
            Puddle(parent, "Charco_Bunker", V(31.0f, 0f, 29.6f), new Vector2(1.3f, 0.8f), 17);
        }

        // ---------------- Montaje ----------------

        private static void BuildForestMission(GameObject playerPrefab, GameObject pickupPrefab, Scene scene)
        {
            var missionGo = new GameObject("Mision");
            missionGo.AddComponent<NetworkObject>();
            var mission = missionGo.AddComponent<LabMission>();
            BuildIncidentReport(missionGo);
            var introAudio = AddAudio(missionGo);
            introAudio.spatialBlend = 0f;
            var introCamera = missionGo.AddComponent<IntroCamera>();
            BuildIntroGlimpse(missionGo, introCamera, forest: true);
            BuildIntroHeadlights(missionGo.transform, introCamera);
            var intro = missionGo.AddComponent<IntroSequence>();
            SetRef(intro, "audioSource", introAudio);
            SetStrings(intro, "lines",
                "Central: La carretera termina en la valla. Desde ahí, a pie.",
                "En los mapas pone Estación Forestal 02. Olvídense de eso: es la Instalación 02.",
                "Dejó de responder hace once días. La antena sigue encendida y nadie la alimenta.",
                "Hay seis muestras del 07 repartidas por el bosque. Las queremos todas. Después, enciendan los generadores.",
                "Sin corriente la barrera no se levanta, y sin barrera no sale la camioneta. No se salgan de los senderos. Y si oyen que alguien los llama... no contesten.");

            var entry = BuildConsole("Consola_Entrada", V(5.75f, 0f, -36.6f), 90f, "screen_access", "Abrir la verja", "Verja abierta", null);
            var extraction = BuildConsole("Consola_Extraccion", V(2.95f, 0f, -43.6f), 90f, "screen_barrier", "Abrir la barrera de la carretera", "Barrera abriéndose", null);
            SetString(extraction, "unpoweredPrompt", "Sin corriente: faltan los generadores");
            var elevator = BuildForestExit();

            // ---- Puertas ----
            var gate = SlidingDoor("Verja_Entrada", V(-1.88f, 0f, -34f), 0f, 3.76f, 2.45f, null, remote: true);
            DoorZ("Puerta_Garita", 2.6f, -36f);
            DoorX("Puerta_Estacion", 0f, -6f, 1.6f);
            DoorX("Puerta_Estacion_Norte", -1f, 10f);
            DoorZ("Puerta_Estacion_Oeste", -13f, 2.2f);
            DoorZ("Puerta_Estacion_Este", 13f, 2.2f, open: 100f);
            DoorZ("Puerta_Laboratorio", -4f, -2.5f);
            DoorZ("Puerta_Control", 4f, -2.5f, open: 100f);
            DoorX("Puerta_Vestibulo_Pasillo", 0f, 1f, 1.4f);
            DoorX("Puerta_Laboratorio_Pasillo", -8.5f, 1f);
            DoorX("Puerta_Control_Pasillo", 8.5f, 1f);
            WithLock(DoorX("Puerta_Enfermeria", -8.5f, 3.4f, locked: true), screwdriverItem, consume: false);
            DoorX("Puerta_Archivo", 0f, 3.4f);
            WithLock(DoorX("Puerta_Direccion", 8.5f, 3.4f, locked: true), blackKeyItem, consume: false, credentialItem);
            DoorZ("Puerta_Comedor", -22f, -10.5f, 1.6f, open: 100f);
            DoorZ("Puerta_Cocina_Exterior", -36f, -13.5f);
            DoorZ("Puerta_Cocina", -31f, -13.4f);
            WithLock(DoorX("Puerta_CamaraFria", -33.4f, -9f, locked: true), blueKeyItem, consume: false);
            DoorZ("Puerta_Cabana1", -35f, 6.8f, open: 100f);
            DoorX("Puerta_Cabana2", -36f, 16.5f);
            DoorX("Puerta_Cabana3", -23f, 17f);
            WithLock(DoorX("Puerta_CabanaGuarda", -37.4f, 30f, locked: true), crowbarItem, consume: false);
            DoorZ("Puerta_Cabana4", -49f, -0.5f, open: 100f);
            DoorX("Puerta_Cabana5", -62.7f, 6f);
            DoorX("Puerta_Cabana6", -61f, 20f);
            DoorX("Puerta_Cabana7", -53f, 29.5f);
            DoorZ("Puerta_Cabana8", -55f, -18f, open: 100f);
            DoorX("Puerta_Embarcadero", -5.5f, 19.5f);
            WithKey(DoorX("Puerta_Transmision", 28f, 3.5f, locked: true));
            DoorX("Puerta_Garaje_Norte", 27f, -17f);
            DoorZ("Puerta_Garaje_Calderas", 30f, -21f);
            DoorX("Puerta_Calderas", 34.5f, -17f);
            WithLock(DoorX("Puerta_AlmacenGaraje", 21.3f, -21f, locked: true), greenKeyItem, consume: false);
            WithKey(DoorX("Puerta_Bunker_Sur", 36.4f, 24f, 1.4f, locked: true));
            WithKey(DoorZ("Puerta_Bunker_Oeste", 26f, 29.5f, 1.4f, locked: true));
            DoorX("Puerta_Bunker_Almacen", 29.6f, 28f);
            DoorX("Puerta_Bunker_Dormitorio", 29.6f, 31f);
            DoorX("Puerta_Bunker_Sala", 36.4f, 31f);
            SlidingDoor("Puerta_Teleferico_Sur", V(-22f, 0f, 31f), 0f, 2f, 2.2f, null, remote: false);
            SlidingDoor("Puerta_Teleferico_Este", V(-16f, 0f, 33.7f), -90f, 1.6f, 2.2f, null, remote: false);

            var returning = GameObject.Find("Ambiente").AddComponent<PoweredAmbient>();
            SetRef(returning, "source", mission);
            SetFloat(returning, "poweredMultiplier", 1.2f); // es de noche: solo se nota la luz de los edificios
            BuildForestRooms(mission);
            BuildForestPlans();
            SetRef(mission, "signal", BuildForestErrands());
            SetArray(mission, "generatorCandidates", BuildForestGenerators());
            SetInt(mission, "requiredGenerators", 3);
            BuildForestNature();
            BuildForestDread();
            Physics.SyncTransforms();
            var vents = BuildVents();
            SaveDecorativeBodyZones();
            BuildContainers(vents);

            // ---- Objetos: el anfitrión los reparte por semilla; aquí solo tienen un sitio de partida ----
            var pickups = new GameObject("Objetos").transform;
            NetworkPickup Put(string name, ItemDefinition item, float x, float y, float z) => Pickup(pickups, pickupPrefab, name, item, V(x, y, z));
            var items = new[]
            {
                Put("Llave", keyItem, -7.4f, 0.925f, -2.2f), Put("Desarmador", screwdriverItem, -28.6f, 0.775f, -13.6f),
                Put("Palanca", crowbarItem, 27.0f, 0.925f, -28.4f), Put("TarjetaNegra", blackKeyItem, 29.0f, 0.765f, -2.3f), Put("Credencial", credentialItem, -35.0f, 0.765f, 35.4f),
                Put("Bateria_1", batteryItem, -9.4f, 0.925f, -5.35f), Put("Bateria_2", batteryItem, -38.0f, 0.765f, 4.7f), Put("Bateria_3", batteryItem, -21.6f, 0.765f, 21.9f),
                Put("TarjetaAzul", blueKeyItem, -8.0f, 0.925f, -2.2f), Put("TarjetaVerde", greenKeyItem, -25.4f, 0.775f, -13.4f),
                Put("Cizalla", boltCutterItem, 26.8f, 0.925f, -28.4f),
                Put("NotaCodigo", codeNoteItem, -1.4f, 0.765f, -0.9f),
                Put("Bateria_4", batteryItem, -34.4f, 0.925f, -15.4f), Put("Bateria_5", batteryItem, 8.4f, 0.765f, -5.3f), Put("Bateria_6", batteryItem, 31.4f, 0.765f, 35.4f),
                Put("Bateria_7", batteryItem, -51.2f, 0.765f, -2.9f), Put("Bateria_8", batteryItem, -58.5f, 0.765f, 20.6f), // la colonia del oeste: más mapa, más pilas
            };

            SetRef(mission, "entryConsole", entry);
            SetRef(mission, "entryGate", gate);
            SetRef(mission, "extractionConsole", extraction);
            SetArray(mission, "systems", new Object[0]);
            SetRef(extraction, "requiredPower", mission);
            SetRef(mission, "elevator", elevator);

            BuildLabCreature(entry, vents);
            SetArray(mission, "specimens", BuildSpecimens()); // antes del reparto: ningún objeto cae encima
            SetArray(mission, "surprises", BuildForestSurprises());
            BuildItemScatter(items);
            Pickup(pickups, pickupPrefab, "Lanzadardos", dartGunItem, V(5.0f, 0.77f, -35.0f)); // en la mesa de la garita, donde se empieza
            foreach (var (spec, safe) in builtContainers)
                if (spec.Kind == Furniture.Safe)
                    Pickup(pickups, pickupPrefab, spec.Name, spec.Zone == "AlmacenGaraje" ? dartGunItem : syringeItem, safe.transform.TransformPoint(V(0f, 0.034f, -0.12f)));
            FillErrandRewards(pickups, pickupPrefab);
            Note("Bosque_Relojes", V(2.76f, 1.5f, -37.0f), Vector3.right, "Orden de ronda", "Cinco relojes: verja, comedor, cabañas, lago y antena. Se gira la llave en cada uno, da igual el orden. Con los cinco firmados se abre el arcón del vestíbulo de la estación.\n\nSi un reloj aparece ya firmado y no has sido tú, no lo borres. Apunta la hora y sigue.\n\nA. Robles, guardabosques");
            BuildTowerNotes();
            BuildDecoyScatter(pickupPrefab);
            BuildVhs(pickupPrefab);
            BuildSupportItemScatter(pickupPrefab);
            BuildLoreNotes();
            BuildMatchVariations(missionGo);
            missionGo.AddComponent<EscapeSequence>();
            BuildForestEscapeSet(missionGo);
            bakedNavigation.Remove();
            BuildLabSession(playerPrefab);
            ConfigureStaticOcclusionFlags();

            EditorSceneManager.SaveScene(scene, ForestScenePath);
            AssignInSceneNetworkIds(scene);
            EditorSceneManager.SaveScene(scene, ForestScenePath);
            BakeStaticOcclusion();
            EditorSceneManager.SaveScene(scene, ForestScenePath);
            ShadowMeshBuilder.BuildFor(scene);
            AddSceneToBuildSettings(ForestScenePath, first: false);
        }

        /// <summary>Planos de senderos, con el punto rojo de «usted está aquí». Misma escala que trail_map() en Tools/generate-forest-textures.py.</summary>
        private static void BuildForestPlans()
        {
            var m = new PropMesh();
            Plan("Garita", V(4.0f, 1.55f, -37.44f), Vector3.forward, 0.84f);
            Plan("Vestibulo", V(-2.4f, 1.6f, 0.84f), Vector3.back, 0.84f);
            Plan("Comedor", V(-23.4f, 1.6f, -15.84f), Vector3.forward, 0.72f);
            Plan("Calderas", V(36.4f, 1.6f, -17.16f), Vector3.back, 0.84f);
            Plan("Embarcadero", V(-7.4f, 1.6f, 25.34f), Vector3.back, 0.72f);
            Plan("Torre", TowerAt + V(0.50f, TowerDeck + 1.56f, CabinRear - 0.05f), Vector3.back, 0.62f);
            foreach (var (id, x, z, yaw) in new[] { ("Cabanas", -31.2f, 11.6f, 100f), ("Antena", 24.6f, 7.1f, 200f), ("Acampada", -18.4f, -25.6f, 30f), ("Colonia", -49.4f, 14.6f, 160f) })
            {
                // Tablón de sendero con tejadillo.
                Vector3 n = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, -n), at = V(x, GroundHeight(x, z), z);
                foreach (float s in new[] { -0.56f, 0.56f }) m.Cylinder(M.Bark, at + side * s - Vector3.up * 0.3f, at + side * s + Vector3.up * 2.35f, 0.06f, 10);
                var rot = Quaternion.LookRotation(-n);
                m.Box(M.WoodWorn, at + Vector3.up * 1.55f, V(1.04f, 1.24f, 0.05f), 0.01f, rot);
                foreach (float s in new[] { -1f, 1f }) m.Box(M.Shingle, at + Vector3.up * 2.42f + n * (s * 0.17f), V(1.5f, 0.05f, 0.44f), 0f, rot * Quaternion.Euler(s * -28f, 0f, 0f));
                m.Collider(at + Vector3.up * 1.2f, V(1.1f, 2.4f, 0.12f), rot);
                Plan(id, at + Vector3.up * 1.55f + n * 0.03f, n, 0.84f, frame: false);
            }
            m.Build("Planos", labStatic, labMeshes);

            void Plan(string id, Vector3 position, Vector3 normal, float width, bool frame = true)
            {
                float height = width * 1.25f;
                m.Panel(M.Image("plan_bosque"), position, normal, new Vector2(width, height));
                Vector3 right = Vector3.Cross(Vector3.up, -normal), stand = position + normal * 0.7f;
                float metres = 944f / 120f * width / 1024f, dx = (stand.x + 14f) * metres, dy = (stand.z + 2f) * metres;
                Vector3 dot = position + right * dx + Vector3.up * dy;
                m.Cylinder(M.MetalRed, dot, dot + normal * 0.006f, 0.011f, 14);
                var rot = Quaternion.LookRotation(-normal);
                if (frame)
                    foreach (float s in new[] { -1f, 1f })
                    {
                        m.Box(M.WoodWorn, position + right * (s * (width + 0.04f) * 0.5f), V(0.05f, height + 0.09f, 0.03f), 0.005f, rot);
                        m.Box(M.WoodWorn, position + Vector3.up * (s * (height + 0.04f) * 0.5f), V(width + 0.09f, 0.05f, 0.03f), 0.005f, rot);
                    }
                var root = Interactive("Plano_" + id, position, rot.eulerAngles.y, out var audio);
                audio.maxDistance = 8f;
                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = V(0f, 0f, -0.04f);
                box.size = V(width, height, 0.08f);
                var note = root.AddComponent<ReadableNote>();
                SetRef(note, "audioSource", audio);
                SetString(note, "title", "Plano de senderos");
                SetString(note, "body", "Estación Forestal 02. El punto rojo indica la ubicación de este plano.");
                SetRef(note, "mapTexture", M.Texture("plan_bosque"));
                SetVector2(note, "mapMarkerUv", new Vector2(0.5f + dx / width, 0.5f + dy / height));
            }
        }

        // ---------------- Navegación ----------------

        private static void BakeForestNavigation()
        {
            Physics.SyncTransforms();
            var ignored = Object.FindObjectsByType<NetworkDoor>().Select(d => d.transform)
                .Concat(Object.FindObjectsByType<NetworkPickup>().Select(p => p.transform)).Append(GameObject.Find("Ascensor").transform)
                .Select(t => new NavMeshBuildMarkup { root = t, ignoreFromBuild = true }).ToList();
            var sources = new List<NavMeshBuildSource>();
            UnityEngine.AI.NavMeshBuilder.CollectSources(null, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, ignored, sources);
            sources.RemoveAll(s => s.component is Collider c && c.isTrigger);
            void Exclude(float x0, float x1, float y0, float y1, float z0, float z1) => sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = V(x1 - x0, y1 - y0, z1 - z0),
                transform = Matrix4x4.Translate(V((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f)),
            });
            foreach (var s in plan.sites) Exclude(s.x0 - 0.6f, s.x1 + 0.6f, 2.6f, 5f, s.z0 - 0.6f, s.z1 + 0.6f); // los tejados no son suelo
            // Ni lo que hay al otro lado de la valla. El lago sí: se vadea, y dentro no se está a salvo.
            var f = plan.fence;
            Exclude(-100f, f.x0, -20f, 20f, -70f, 70f);
            Exclude(f.x1, 70f, -20f, 20f, -70f, 70f);
            Exclude(-100f, -7f, -20f, 20f, -70f, f.z0);
            Exclude(7f, 70f, -20f, 20f, -70f, f.z0);
            Exclude(-7f, 7f, -20f, 20f, -70f, -47.4f);
            Exclude(-100f, -23f, -20f, 20f, f.z1, 70f);
            Exclude(-19f, 70f, -20f, 20f, f.z1, 70f);
            Exclude(-23f, -19f, -20f, 20f, 41.3f, 70f);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = CreatureRadius;
            settings.agentHeight = CrawlClearance;
            settings.agentClimb = 0.12f;
            settings.agentSlope = 42f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.06f;
            settings.minRegionArea = 0.5f;
            var bounds = new Bounds(V((f.x0 + f.x1) * 0.5f, 4f, -3f), V(f.x1 - f.x0 + 3f, 20f, 90f)); // hasta lo alto de la torre: arriba tampoco se está a salvo
            var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            data.name = "NavMesh_Forest";
            AssetDatabase.DeleteAsset(ForestNavPath);
            AssetDatabase.CreateAsset(data, ForestNavPath);
            var surface = new GameObject("Navegacion").AddComponent<NavMeshSurface>();
            surface.navMeshData = data;
            EditorUtility.SetDirty(surface);
            bakedNavigation = NavMesh.AddNavMeshData(data);
            Debug.Log($"[PrototypeAssetBuilder] Navegación del bosque: {sources.Count} obstáculos.");
            // Todo punto de ronda y de aparición tiene que alcanzarse desde la carretera.
            NavMesh.SamplePosition(ForestTerritory()[0], out var origin, 2f, NavMesh.AllAreas);
            foreach (var p in ForestTerritory().Concat(ForestSpawns).Concat(ForestVents.Select(v => v.wall + v.normal * 0.75f)))
            {
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas) || !NavMesh.CalculatePath(origin.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    Debug.LogWarning($"[PrototypeAssetBuilder] Sin camino desde la carretera hasta {p}");
            }
        }

        // ---------------- Historia ----------------

        /// <summary>La 02, «cuatro años» (Docs/design/LORE.md). Ninguna nota dice dónde hay algo ni cómo se comporta una criatura.</summary>
        private static readonly (string id, string zone, string title, string body)[] ForestLore = new (string id, string zone, string title, string body)[]
        {
            ("Bosque_Libro", "Vestibulo", "Libro de visitas", "14 de mayo. Doce excursionistas, ida y vuelta.\n15 de mayo. Nueve excursionistas.\n16 de mayo. Nueve excursionistas. Los mismos nombres que ayer, la misma letra.\n17 de mayo. Nueve. Hoy no ha subido nadie por la carretera: he estado yo en la verja.\n\nDejo de poner el libro fuera."),
            ("Bosque_Resina", "Laboratorio", "Cuaderno de campo, hoja 40", "Los pinos del sector norte crecen torcidos, pero no hacia la luz. Los hemos medido con la brújula: todos se inclinan hacia el mismo punto, y ese punto está debajo del búnker.\n\nEl año pasado se inclinaban hacia otro sitio."),
            ("Bosque_Traslado", "Archivo", "Orden de cierre", "INSTALACIÓN 02 · CUATRO AÑOS EN SERVICIO\n\nSe trasladan los sujetos a la 03. La fachada de estación forestal se mantiene: hay senderistas que conocen el sitio.\n\nEl 07 viaja a la 03. Lo que el 07 ha ido dejando aquí se queda: seis frascos, cada uno lejos de los demás. Juntos no se callan."),
            ("Bosque_Menu", "Comedor", "Turnos de comedor", "Somos veintiuno. Se ponen veintiún platos.\n\nSi al sentarse falta un sitio, el último en llegar no pregunta quién sobra: coge su plato y cena de pie.\n\nNo es una broma del cocinero. Fírmese."),
            ("Bosque_Cocina", "Cocina", "Nota junto a los fogones", "Lo de la cámara no es carne de caza. A mí me dijeron que era carne de caza.\n\nEl cierre se ha cambiado para que pida tarjeta. Por fuera. No sé por qué hace falta que aguante también por dentro."),
            ("Bosque_Cabana1", "Cabana1", "Carta sin enviar", "Hermana: aquí se duerme bien, es de lo poco bueno. A las tres todos nos despertamos a la vez y nadie sabe por qué. Luego volvemos a dormirnos.\n\nAnoche no me dormí. Anoche los vi a todos levantarse y mirar hacia el lago. Yo también estaba de pie."),
            ("Bosque_Cabana2", "Cabana2", "Escrito en el envés de un mapa", "Regla de la 2: si llaman a la puerta, se cuenta a los de dentro antes de abrir.\n\nAnoche contamos seis. Abrimos porque faltaba Iván. Éramos seis con Iván dentro."),
            ("Bosque_Cabana3", "Cabana3", "Papel junto a la vela", "He dejado la vela para que sepan que aquí hay alguien.\n\nLa enciendo todas las tardes. Hoy, al llegar, ya estaba encendida."),
            ("Bosque_Guarda", "CabanaGuarda", "Diario del guarda", "Treinta años en este monte antes de que llegaran ellos. Nunca hubo una luz en el lago.\n\nEl primer invierno apareció el claro de la acampada. Tres tiendas, siempre las mismas. Las he quemado dos veces.\n\nEn la del medio hay una mochila con un nombre bordado. Es el mío: Andrés Robles. Yo no he tenido nunca una mochila así."),
            ("Bosque_Botes", "Embarcadero", "Registro de barcas", "Salieron dos barcas. Volvieron dos barcas.\n\nEn la segunda venían los remos colocados, las mantas dobladas y el termo todavía caliente. Hemos dragado los primeros diez metros. La sonda no encuentra los siguientes."),
            ("Bosque_Turno", "Calderas", "Parte del turno de noche", "Las calderas se apagaron el día 3. Desde el día 4 sale humo por la chimenea cada madrugada, un cuarto de hora justo.\n\nHe puesto candado. He dormido contra la puerta. El candado estaba caliente."),
            ("Bosque_Antena", "Transmision", "Registro de la antena", "La antena no emite. Solo recibe; siempre fue para eso.\n\nLo que recibe es el parte diario de esta estación, con la clave del operador de guardia. Llega la víspera.\n\nEl de mañana dura cuatro segundos."),
            ("Bosque_Ultima", "Transmision", "Hoja suelta, a lápiz", "Anoche le dimos la vuelta entre los tres. Dos giraban y uno escuchaba. Si recibe, también puede llamar.\n\nContestaron a la primera, con la clave buena y el saludo de siempre. Preguntaron cuántos quedábamos.\n\nLa Central no pregunta eso. La Central tiene la lista."),
            ("Bosque_Bunker", "Bunker", "Pared del búnker, copiada a limpio", "No construimos esto para guardarlo. Lo encontramos hecho: la puerta, el pasillo, la habitación del fondo con su mesa y su silla.\n\nEn la 04 dirán que apareció al cavar los cimientos. Aquí ya estaba cuando plantaron el bosque. Creo que lo plantaron encima para que no se viera."),
            ("Bosque_Llamadas", "Control", "Hoja de empalmes", "La línea de la antena va por postes y salta con nada. Para levantarla, siempre en este orden: garaje, estación, antena. La corriente sube, no baja.\n\nSi se empieza por otra, salta entera y se oye en todo el valle.\n\nCon la línea entera, la antena distingue un frasco del 07 a un kilómetro. Nosotros solo oímos el zumbido."),
            ("Bosque_Enfermo", "Enfermeria", "Parte médico del guarda", "Paciente: el guarda del monte, 57 años. Dice que duerme bien. Tiene las botas mojadas cada mañana y el lago está a doscientos metros de su cama.\n\nLe hemos atado una campanilla a la puerta. Suena a las tres.\n\nHa pedido que no lo despertemos. Dice que ya vuelve solo."),
            ("Bosque_Taller", "Garaje", "Libro del todoterreno", "Lunes: 40.112 km.\nMartes, sin salir del garaje: 40.131 km.\nMiércoles, con las llaves en mi bolsillo: 40.150 km.\n\nDiecinueve kilómetros por noche. Es lo que hay de aquí a la instalación 03, y no hay carretera."),
            ("Bosque_Fria", "CamaraFria", "Etiquetas sin colgar", "Pieza 1: ciervo.\nPieza 2: ciervo.\nPieza 3: ciervo, con reloj.\n\nMe piden que vuelva a contar. Son tres. Ayer también eran tres, y ayer nos comimos una."),
            ("Bosque_Faroles", "AlmacenGaraje", "Encargo de ferretería", "Tres faroles de petróleo: uno para la acampada, otro para la cabaña 3 y otro para el muelle. Los pide el guarda.\n\nPregunté para qué. Dice que mientras ardan los tres, lo del lago mira hacia ellos y no hacia las ventanas.\n\nPreguntad vosotros quién los apaga."),
            ("Bosque_Pasillo", "Pasillo", "Aviso en el corcho", "Se recuerda al personal que el guardabosques NO forma parte de la instalación. No se le contesta si pregunta qué hacemos.\n\nDebajo, a lápiz y con otra letra: «No pregunta. Trae leña, firma sus relojes y mira cuántos somos. Es el único que nos cuenta bien»."),
            ("Bosque_Oeste", "GarajeOeste", "Nota en el parabrisas", "Nos vamos esta noche los cuatro. Hay gasolina para llegar a la carretera.\n\nHemos salido tres veces. El camino baja todo el rato, sin una sola curva, y acaba otra vez en este garaje.\n\nAhora somos cinco. Nadie quiere decirlo en voz alta."),
            ("Bosque_Director", "Direccion", "Última página", "La Central cree que cerramos la 02 porque fracasó. La 02 no fracasó. Aprendió.\n\nCuando se la llevaron de aquí dejaron el bosque tal cual, y el bosque ha seguido ensayando solo, cada noche, con quien pasa.\n\nMientras los seis frascos sigan separados no habrá corriente. No es una avería. Si vuelve la luz, es que alguien los ha juntado."),
        }.Concat(WestLore).ToArray();
    }
}

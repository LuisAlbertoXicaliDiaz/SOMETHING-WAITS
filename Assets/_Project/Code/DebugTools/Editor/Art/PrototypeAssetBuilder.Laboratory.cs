using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// El Nido y Contención, rehechos el 2027-01-01 (usuario: «esos cadáveres y toda esa decoración es aburrida… mejores cadáveres, más objetos, que se sienta
    /// como un laboratorio real»). Muebles: ArtSource/Props/Laboratorio; cuerpos: ArtSource/Props/Cadaveres.
    /// El frente de cada mueble mira a −Z sin girar: con giro 90 mira a −X, con 180 a +Z y con −90 a +X.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>Un cuarto amueblado: las mallas de Blender, con su colisión en cajas para que se pueda apoyar y rodear.</summary>
        private sealed class LabKit
        {
            private readonly Transform root;
            private readonly PropMesh solids;
            private readonly Dictionary<string, Mesh> big, small;
            private readonly Material bigSkin, smallSkin, bigGlass, smallGlass;
            private readonly float floor;

            public LabKit(string name, Transform parent, float floor)
            {
                root = new GameObject(name).transform;
                root.SetParent(parent, false);
                solids = new PropMesh();
                this.floor = floor;
                big = BakedProps.Load("ArtSource/Props/Laboratorio/salida/LabMuebles.bin", labMeshes);
                small = BakedProps.Load("ArtSource/Props/Laboratorio/salida/LabUtiles.bin", labMeshes);
                (bigSkin, smallSkin) = (BakedProps.Skin("LabMuebles"), BakedProps.Skin("LabUtiles"));
                (bigGlass, smallGlass) = (BakedProps.Skin("LabMuebles", file: "LabMuebles_Vidrio", clear: 0.16f), BakedProps.Skin("LabUtiles", file: "LabUtiles_Vidrio", clear: 0.16f));
            }

            /// <param name="y">Altura sobre el suelo del cuarto.</param>
            public LabKit Put(string part, float x, float z, float yaw = 0f, float y = 0f, params (Vector3 centre, Vector3 size)[] solid)
            {
                var at = new Vector3(x, floor + y, z);
                var turn = Quaternion.Euler(0f, yaw, 0f);
                bool large = big.ContainsKey(part);
                var from = large ? big : small;
                BakedProps.Put(part, root, from[part], large ? bigSkin : smallSkin, at, turn, isStatic: true);
                if (from.TryGetValue(part + "_Vidrio", out var glass)) BakedProps.Put(part + "_Vidrio", root, glass, large ? bigGlass : smallGlass, at, turn, isStatic: true, shadows: false);
                solids.At(at, yaw);
                foreach (var (centre, size) in solid) solids.Collider(centre, size);
                solids.At(Vector3.zero);
                return this;
            }

            /// <summary>Un tarro con lo que flota dentro.</summary>
            public LabKit Jar(string inside, float x, float z, float y, float yaw = 0f)
            {
                Put("Frasco", x, z, yaw, y, (V(0f, 0.145f, 0f), V(0.16f, 0.29f, 0.16f)));
                return Put(inside, x, z, yaw, y);
            }

            /// <summary>Un cuerpo de ArtSource/Props/Cadaveres. <paramref name="half"/>: el suelo que ocupa; ahí no cae ningún objeto.</summary>
            public GameObject Body(string who, Vector3 at, float yaw, Vector3 centre, Vector2 half)
            {
                var mesh = BakedProps.Load($"ArtSource/Props/Cadaveres/salida/Cad_{who}.bin", labMeshes)["Cuerpo"];
                var go = BakedProps.Put("Cuerpo_" + who, root, mesh, BakedProps.Skin("Cad_" + who), at, Quaternion.Euler(0f, yaw, 0f), isStatic: true);
                if (half.x > 0f) H.Reserve(Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one), centre, half, "Cuerpo_" + who);
                return go;
            }

            public void Done() => solids.Build("Colision", root, labMeshes);

            // Las cajas de cada mueble, desde su origen.
            public LabKit Hood(float x, float z, float yaw) => Put("Campana", x, z, yaw, 0f, (V(0f, 0.46f, 0f), V(1.52f, 0.92f, 0.80f)), (V(0f, 1.62f, 0.36f), V(1.52f, 1.42f, 0.10f)), (V(-0.72f, 1.5f, 0.02f), V(0.09f, 1.2f, 0.74f)), (V(0.72f, 1.5f, 0.02f), V(0.09f, 1.2f, 0.74f)), (V(0f, 2.20f, 0.02f), V(1.52f, 0.28f, 0.76f)));
            public LabKit Counter(float x, float z, float yaw) => Put("Mesada", x, z, yaw, 0f, (V(0f, 0.458f, 0f), V(2.40f, 0.917f, 0.80f)), (V(-0.30f, 1.28f, 0.17f), V(1.66f, 0.03f, 0.27f)), (V(-0.30f, 1.61f, 0.17f), V(1.66f, 0.03f, 0.27f)));
            public LabKit Fridge(float x, float z, float yaw) => Put("Nevera", x, z, yaw, 0f, (V(0f, 0.99f, 0f), V(0.77f, 1.98f, 0.72f)));
            public LabKit Slab(float x, float z, float yaw) => Put("MesaAutopsia", x, z, yaw, 0f, (V(0f, 0.43f, 0f), V(0.80f, 0.86f, 2.14f)));
            public LabKit Cylinders(float x, float z, float yaw) => Put("Bombonas", x, z, yaw, 0f, (V(0f, 0.75f, -0.14f), V(0.56f, 1.50f, 0.28f)));
            public LabKit Shower(float x, float z, float yaw) => Put("Ducha", x, z, yaw, 0f, (V(0f, 1.1f, -0.14f), V(0.10f, 2.2f, 0.16f)), (V(0f, 1.0f, -0.36f), V(0.30f, 0.08f, 0.30f)));
            public LabKit Breeder(float x, float z, float yaw) => Put("Vitrina", x, z, yaw, 0f, (V(0f, 0.74f, 0f), V(0.90f, 1.49f, 0.54f)));
            public LabKit Restraint(float x, float z, float yaw) => Put("Sujecion", x, z, yaw, 0f, (V(0f, 0.35f, 0.02f), V(0.66f, 0.72f, 0.56f)), (V(0f, 0.80f, 0.42f), V(0.46f, 1.0f, 0.34f)), (V(0f, 0.30f, -0.42f), V(0.42f, 0.44f, 0.36f)));
            public LabKit Trolley(float x, float z, float yaw) => Put("Carro", x, z, yaw, 0f, (V(0f, 0.43f, 0f), V(0.62f, 0.86f, 0.44f)));
            public LabKit Bin(float x, float z, float yaw) => Put("Bidon", x, z, yaw, 0f, (V(0f, 0.38f, 0f), V(0.48f, 0.76f, 0.44f)));
            /// <summary>Un foco de obra con batería: alumbra aunque no haya corriente.</summary>
            public LabKit WorkLight(float x, float z, float yaw, Vector3 at, float intensity, float range)
            {
                Put("Foco", x, z, yaw, 0f, (V(0f, 0.8f, 0f), V(0.36f, 1.6f, 0.36f)));
                var turn = Quaternion.Euler(0f, yaw, 0f);
                var lens = BakedProps.Put("Foco_Luz", root, small["Foco_Luz"], M.GlowAmber, new Vector3(x, floor, z), turn, isStatic: true, shadows: false);
                Vector3 from = lens.transform.position + turn * V(0f, 1.57f, -0.16f);
                var lamp = PointLight(root, root.InverseTransformPoint(from), new Color(1f, 0.80f, 0.56f), intensity, range);
                lamp.name = "Luz_Foco";
                (lamp.type, lamp.spotAngle, lamp.innerSpotAngle, lamp.shadows) = (LightType.Spot, 96f, 30f, LightShadows.Soft);
                lamp.transform.rotation = Quaternion.LookRotation(at - from);
                return this;
            }
        }

        /// <summary>Azulejo blanco de laboratorio, pequeño y gastado.</summary>
        private static Material WallTiles()
        {
            var tiles = M.Asset("Azulejo_Laboratorio", "Universal Render Pipeline/Lit");
            tiles.CopyPropertiesFromMaterial(M.FloorTile);
            foreach (string map in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }) if (tiles.HasProperty(map)) tiles.SetTextureScale(map, M.FloorTile.GetTextureScale(map) * 3.2f);
            tiles.SetColor("_BaseColor", new Color(0.86f, 0.92f, 0.88f));
            UnityEditor.EditorUtility.SetDirty(tiles);
            return tiles;
        }

        /// <summary>Alicatado de media pared y suelo de baldosa: lo que separa un laboratorio de un sótano de hormigón.</summary>
        private static void Tiling(PropMesh m, float x0, float x1, float z0, float z1, float floor, params (char wall, float from, float to)[] gaps)
        {
            m.At(Vector3.zero);
            m.Box(M.FloorTile, V((x0 + x1) * 0.5f, floor - 0.002f, (z0 + z1) * 0.5f), V(x1 - x0, 0.008f, z1 - z0), 0f);
            const float tall = 1.36f, thick = 0.024f;
            foreach (char wall in "SNWE")
            {
                bool along = wall is 'S' or 'N';
                float a = along ? x0 : z0, b = along ? x1 : z1, fixedAt = wall == 'S' ? z0 : wall == 'N' ? z1 : wall == 'W' ? x0 : x1, inward = wall is 'S' or 'W' ? 1f : -1f;
                var cuts = gaps.Where(g => g.wall == wall).OrderBy(g => g.from).Append((wall, b, b));
                foreach (var (_, from, to) in cuts)
                {
                    if (from - a > 0.08f)
                    {
                        Vector3 centre = along ? V((a + from) * 0.5f, floor + tall * 0.5f, fixedAt + inward * thick * 0.5f) : V(fixedAt + inward * thick * 0.5f, floor + tall * 0.5f, (a + from) * 0.5f);
                        m.Box(WallTiles(), centre, along ? V(from - a, tall, thick) : V(thick, tall, from - a), 0f);
                        m.Box(M.MetalBare, centre + Vector3.up * (tall * 0.5f + 0.012f), along ? V(from - a, 0.024f, thick + 0.010f) : V(thick + 0.010f, 0.024f, from - a), 0.004f);
                    }
                    a = to;
                }
            }
        }

        /// <summary>El Nido: un laboratorio de cría que se les fue de las manos. Entradas: arco oeste (z −6), Quirófano (x 26) y Muestras (z −12,7).</summary>
        private static void BuildNest(MonoBehaviour generator)
        {
            var m = new PropMesh();
            Tiling(m, 22.15f, 29.85f, -13.85f, -2.15f, Upper, ('W', -6.92f, -5.08f), ('S', 25.36f, 26.64f), ('E', -13.34f, -12.06f));
            P.Stool(m.At(U(24.0f, -3.55f), 20f));
            P.Papers(m.At(U(25.0f, -4.2f)), 0f, 711, 0.9f);
            P.Papers(m.At(U(24.2f, -11.9f)), 0f, 712, 0.8f);
            P.Monitor(m.At(U(25.02f, -2.45f), -8f), 0.917f, "screen_wave");
            m.At(Vector3.zero);
            P.Duct(m, U(22.6f, 2.9f, -8.6f), U(22.6f, 2.9f, -2.3f), 0.42f, 0.36f);
            m.Cylinder(M.MetalGrey, U(22.58f, 2.32f, -8.6f), U(22.58f, 2.80f, -8.6f), 0.13f, 18); // la salida de la campana
            P.CableTray(m, U(29.3f, 2.98f, -13.6f), U(29.3f, 2.98f, -2.4f));
            m.Pipe(M.MetalRed, 0.04f, U(22.3f, 3.02f, -13.5f), U(29.7f, 3.02f, -13.5f));
            m.Build("Alta_Nido_Obra", upperStatic, labMeshes);

            // Lo que han hecho con ello: en dos mitades, para que la malla no sea una sola.
            m = new PropMesh();
            H.Growth(m.At(U(29.84f, -3.1f), 90f), 1.25f, 11, eggs: true);
            H.Growth(m.At(U(28.9f, -2.16f), 0f), 0.95f, 12, eggs: false);
            foreach (var (x, z, yaw, drop, s) in new[] { (29.25f, -11.3f, -60f, 0.10f, 4), (27.3f, -4.4f, -100f, 0.05f, 5) }) H.Cocoon(m.At(U(x, z), yaw), WallHeight, drop, s);
            m.Build("Alta_Nido_Este", upperStatic, labMeshes);
            m = new PropMesh();
            H.Growth(m.At(U(24.0f, -13.84f), 180f), 1.05f, 13, eggs: false);
            H.Cocoon(m.At(U(25.7f, -3.9f), 170f), WallHeight, 0.25f, 6);
            m.Build("Alta_Nido_Oeste", upperStatic, labMeshes);

            var kit = new LabKit("Alta_Nido_Laboratorio", upperStatic, Upper);
            // Pared norte: la mesada donde los estudiaban y la urna donde los criaban.
            kit.Counter(24.05f, -2.56f, 0f).Put("Microscopio", 23.30f, -2.78f, 12f, 0.917f, (V(0f, 0.2f, 0f), V(0.18f, 0.40f, 0.24f))).Put("Centrifuga", 23.86f, -2.74f, -6f, 0.917f, (V(0f, 0.13f, 0f), V(0.42f, 0.27f, 0.50f)))
                .Put("Gradilla", 24.34f, -2.80f, 14f, 0.917f, (V(0f, 0.07f, 0f), V(0.27f, 0.14f, 0.09f))).Jar("FrascoCria", 24.62f, -2.62f, 0.917f, 20f).Put("Guantes", 25.02f, -2.88f, 30f, 0.917f);
            kit.Breeder(26.30f, -2.50f, 0f).Fridge(27.30f, -2.52f, 0f);
            // Pared oeste: la campana, la pizarra y los gases; al otro lado del arco, el armario.
            kit.Hood(22.57f, -8.60f, -90f).Jar("FrascoOjos", 22.52f, -8.25f, 0.917f, -70f).Put("Matraces", 22.66f, -8.95f, -95f, 0.917f);
            kit.Put("Pizarra", 22.18f, -10.72f, -90f, 1.50f).Cylinders(22.16f, -12.15f, -90f).Put("Armario", 22.18f, -4.05f, -90f, 1.42f, (V(0f, 0.36f, -0.17f), V(1.20f, 0.74f, 0.34f)));
            // La autopsia: alguien la dejó a medias. El foco tiene batería propia.
            kit.Slab(28.15f, -9.35f, 176f).Trolley(27.05f, -10.15f, 68f).Bin(29.52f, -8.25f, 96f).Jar("FrascoMano", 27.12f, -10.28f, 0.868f, 40f);
            kit.WorkLight(29.25f, -10.75f, 140f, U(28.0f, 0.85f, -9.2f), 26f, 9f);
            kit.Body("Autopsia", U(28.15f, 0.847f, -9.35f), 176f, Vector3.zero, Vector2.zero);
            // Los que no salieron.
            kit.Body("Pared", U(29.847f, -5.75f), 90f, V(0f, 0f, -0.2f), new Vector2(0.9f, 0.35f));
            kit.Body("Colgado", U(24.05f, WallHeight, -10.35f), 158f, V(0f, -WallHeight, 0f), new Vector2(0.4f, 0.4f));
            kit.Body("Arrastrado", U(24.75f, -6.05f), 84f, V(0f, 0f, 0.05f), new Vector2(0.5f, 1.15f));
            kit.Done();
            m = new PropMesh();
            H.SurgicalLamp(m.At(U(28.3f, -9.0f), 30f), WallHeight);
            H.IvStand(m.At(U(28.95f, -7.95f), 15f));
            m.Build("Alta_Nido_Quirofano", upperStatic, labMeshes);

            var d = new PropMesh();
            H.Floor(d, M.DecalSmear, U(26.55f, -6.2f), 84f, 1.5f, 3.8f);
            H.Floor(d, M.DecalPool, U(24.9f, -6.0f), 60f, 1.9f, 1.6f);
            H.Floor(d, M.DecalPool, U(28.9f, -9.1f), 0f, 1.5f, 1.4f);
            H.Floor(d, M.DecalSplat, U(24.05f, -10.35f), 20f, 1.5f, 1.5f);
            H.Floor(d, M.DecalSmear, U(26.0f, -12.2f), 2f, 1.2f, 3.0f);
            H.Wall(d, M.DecalHands, U(22.18f, 1.35f, -7.35f), Vector3.right, 1.1f, 0.9f);
            H.Wall(d, M.DecalSplat, U(27.6f, 1.9f, -13.84f), Vector3.forward, 1.7f, 1.7f);
            BuildNoShadow(d, "Alta_Nido_Manchas", upperStatic);

            PointGlow("Brillo_Nido_1", U(26.3f, 1.25f, -3.1f), new Color(1f, 0.34f, 0.14f), 1.5f, 3.6f, upperStatic); // la lámpara de calor
            PointGlow("Brillo_Nido_2", U(28.9f, 0.8f, -4.3f), new Color(1f, 0.20f, 0.10f), 1.4f, 3.8f, upperStatic);
            PointGlow("Brillo_Nido_Nevera", U(27.3f, 1.2f, -3.3f), new Color(0.45f, 1f, 0.86f), 0.9f, 2.6f, upperStatic);
            CeilingLamp("Luz_Nido", U(25.8f, WallHeight, -8.0f), 90f, generator, new Color(0.86f, 0.96f, 1f), 5.6f, shadows: true, flicker: 0.75f);
        }

        /// <summary>Contención: aquí los sujetaban para mirarlos. Entradas: pasillo (sur, x 0), Criogenia (oeste, z 20) y, con corriente, Extracción (este, z 20).</summary>
        private static void BuildZoneF(MonoBehaviour generator)
        {
            var m = new PropMesh();
            Tiling(m, -11.85f, 5.85f, 14.15f, 25.85f, 0f, ('S', -1.24f, 1.24f), ('W', 18.96f, 21.04f), ('E', 19.26f, 20.74f));
            P.Cell(m.At(V(-9.9f, 0f, 24.45f)), 3.4f, 2.7f, open: false);
            P.Cell(m.At(V(-6.0f, 0f, 24.45f)), 3.4f, 2.7f, open: true);
            P.Cell(m.At(V(-2.1f, 0f, 24.45f)), 3.4f, 2.7f, open: false);
            // Tras los barrotes de las dos cerradas no se reparte nada: ya se entra a la sala desde el principio, pero a ellas no.
            foreach (float x in new[] { -9.9f, -2.1f }) H.Reserve(Matrix4x4.Translate(V(x, 0f, 24.45f)), Vector3.zero, new Vector2(1.74f, 1.44f), "CeldaCerrada");
            P.SpecimenTank(m.At(V(-10.7f, 0f, 15.5f), 20f), broken: true);
            P.SpecimenTank(m.At(V(-8.9f, 0f, 15.3f), 160f), broken: false, hair: true);
            // El puesto de observación, de cara a las celdas.
            P.Desk(m.At(V(-4.9f, 0f, 18.2f), 180f), 2.6f);
            P.Monitor(m.At(V(-5.4f, 0f, 18.05f)), 0.765f, "screen_wave");
            P.Monitor(m.At(V(-4.5f, 0f, 18.05f)), 0.765f, "screen_log");
            P.Papers(m.At(V(-5.9f, 0f, 18.2f)), 0.765f, 83);
            P.Chair(m.At(V(-4.4f, 0f, 16.9f), -120f));
            P.Gurney(m.At(V(-8.9f, 0f, 18.05f), 84f));
            H.Sheeted(m.At(V(-8.9f, 0f, 18.05f), 84f), 0.85f);
            P.Locker(m.At(V(4.6f, 0f, 14.45f), 180f), 4);
            P.Papers(m.At(V(-6f, 0f, 22.0f)), 0f, 81, 0.8f);
            P.Papers(m.At(V(1.7f, 0f, 21.9f)), 0f, 82, 0.7f);
            m.At(Vector3.zero);
            // Arañazos: cristales y restos junto a la celda abierta.
            for (int i = 0; i < 10; i++)
                m.Box(M.Glass, V(-6.6f + i * 37 % 11 * 0.13f, 0.010f, 22.3f + i * 53 % 7 * 0.11f), V(0.14f, 0.008f, 0.09f), 0f, Quaternion.Euler(0f, i * 41f, 0f));
            P.Duct(m, V(-11.8f, 2.9f, 20.2f), V(5.8f, 2.9f, 20.2f), 0.6f, 0.4f);
            m.Cylinder(M.MetalGrey, V(-3.0f, 2.32f, 14.58f), V(-3.0f, 3.18f, 14.58f), 0.13f, 18); // la salida de la campana
            m.Pipe(M.MetalRed, 0.05f, V(-11.8f, 2.95f, 21.0f), V(5.8f, 2.95f, 21.0f));
            P.CableTray(m, V(-11.8f, 2.95f, 17.0f), V(5.8f, 2.95f, 17.0f));
            FloorStripe(m, 0f, 14.5f, 2.4f, 0.4f);
            FloorStripe(m, -6f, 22.7f, 11.4f, 0.16f);
            FloorStripe(m, 5.5f, 20f, 0.4f, 1.4f);
            FloorStripe(m, 2.5f, 21.75f, 2.6f, 0.12f); // el círculo de la silla: tres rayas
            FloorStripe(m, 1.25f, 23.0f, 0.12f, 2.6f);
            FloorStripe(m, 3.75f, 23.0f, 0.12f, 2.6f);
            Sign(m, "extraccion", V(5.83f, 2.55f, 20f), Vector3.left);
            Sign(m, "pasillo", V(0f, 2.82f, 14.17f), Vector3.forward);
            Poster(m, "poster_contencion", V(5.84f, 1.9f, 18.55f), Vector3.left);
            m.Build("Zona_F", labStatic, labMeshes);

            var kit = new LabKit("Zona_F_Laboratorio", labStatic, 0f);
            kit.Restraint(2.5f, 23.0f, 8f).Trolley(1.55f, 23.35f, 82f).Put("Guantes", 1.55f, 23.2f, 20f, 0.868f).WorkLight(3.95f, 22.15f, 42f, V(2.5f, 0.9f, 23.1f), 24f, 9f);
            kit.Counter(1.55f, 25.44f, 0f).Put("Centrifuga", 0.75f, 25.26f, 8f, 0.917f, (V(0f, 0.13f, 0f), V(0.42f, 0.27f, 0.50f))).Put("Gradilla", 1.32f, 25.22f, -10f, 0.917f, (V(0f, 0.07f, 0f), V(0.27f, 0.14f, 0.09f)))
                .Jar("FrascoOjos", 1.72f, 25.30f, 0.917f).Put("Matraces", 2.10f, 25.22f, 6f, 0.917f);
            kit.Fridge(3.25f, 25.48f, 0f).Fridge(4.06f, 25.48f, 0f).Cylinders(4.95f, 25.84f, 0f);
            kit.Hood(-3.0f, 14.57f, 180f).Jar("FrascoCria", -2.75f, 14.60f, 0.917f, 190f).Jar("FrascoMano", -3.30f, 14.66f, 0.917f, 160f).Breeder(-4.75f, 14.50f, 180f).Put("Armario", -6.3f, 14.18f, 180f, 1.42f, (V(0f, 0.36f, -0.17f), V(1.20f, 0.74f, 0.34f)));
            kit.Put("Pizarra", 5.83f, 16.35f, 90f, 1.50f).Bin(1.72f, 14.48f, 176f).Shower(-11.84f, 22.15f, -90f);
            kit.Body("Sentado", V(-1.72f, 0f, 14.19f), 180f, V(0f, 0f, -0.55f), new Vector2(0.6f, 0.65f));
            kit.Done();

            var sick = new Color(0.72f, 1f, 0.86f);
            CeilingLamp("Luz_F_1", V(0.6f, WallHeight, 17.6f), 90f, generator, sick, 6f, shadows: true);
            CeilingLamp("Luz_F_2", V(-6.0f, WallHeight, 18.4f), 90f, generator, sick, 5f, shadows: true, flicker: 0.5f);
            CeilingLamp("Luz_F_3", V(2.8f, WallHeight, 23.4f), 0f, generator, sick, 5f, shadows: false);
            foreach (float x in new[] { -9.9f, -6.0f, -2.1f }) PointGlow($"Brillo_Celda_{x:0}", V(x, 2.35f, 23.9f), new Color(1f, 0.22f, 0.12f), 2.4f, 4.5f);
            PointGlow("Brillo_Tanque_F", V(-8.9f, 1.4f, 15.3f), new Color(0.25f, 1f, 0.55f), 2.4f, 4.5f);
            PointGlow("Brillo_Neveras_F", V(3.65f, 1.2f, 24.6f), new Color(0.45f, 1f, 0.86f), 1.1f, 3.2f);
            PointGlow("Brillo_Cria_F", V(-4.75f, 1.25f, 15.2f), new Color(1f, 0.34f, 0.14f), 1.3f, 3.2f);
            EmergencyLight("Emergencia_F", V(-11.82f, 2.5f, 17.9f), Vector3.right, null);
            StatusLight("Estado_F-G", V(5.82f, 1.5f, 18.85f), generator, 90f); // rojo: falta la corriente
        }
    }
}

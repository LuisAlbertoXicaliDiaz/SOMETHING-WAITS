using SomethingWaits.World;
using UnityEngine;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Subestación alta y escalera noroeste (propuesta 001): Observación → subestación → galería → escalera → criogenia.
    /// La puerta de abajo pide palanca, como el despacho por el que se entra a criogenia: la escalera no se salta ninguna cerradura.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        private static void BuildSubstationShell()
        {
            var con = M.WallConcrete;
            // Hueco de la escalera, al oeste de criogenia.
            wallTop = Upper;
            var m = new PropMesh();
            Wall(m, true, 12f, -26f, -20f, con, con);
            Wall(m, true, 22f, -26f, -20f, con, con);
            Wall(m, false, -26f, 12f, 22f, con, con);
            m.Solid(M.FloorConcrete, V(-23f, -0.1f, 17f), V(6f, 0.2f, 10f), 0f);
            Stairs(m, V(-25.85f, 0f, 12.15f));
            m.Build("Escalera_Noroeste", labStatic, labMeshes);
            wallTop = WallHeight;

            m = new PropMesh();
            m.At(V(0f, Upper, 0f));
            Wall(m, true, 12f, -26f, -20f, con, con);
            Wall(m, true, 22f, -26f, -20f, con, con);
            Wall(m, false, -26f, 12f, 22f, con, con);
            Wall(m, false, -20f, 12f, 22f, con, con, new Opening(13.5f, 1.2f));
            // Galería de servicio.
            Wall(m, true, 12f, -20f, -4f, con, con);
            Wall(m, true, 15f, -20f, 6f, con, con);
            // Subestación.
            Wall(m, false, -4f, 2f, 15f, con, con, new Opening(13.5f, 1.8f, 2.3f));
            Wall(m, true, 2f, -4f, 6f, con, con, new Opening(WestSubstationDoorX, 1.2f)); // → ala oeste
            Wall(m, false, 6f, 10f, 15f, con, con);
            Slab(m, -20f, -4f, 12f, 15f, M.FloorConcrete, M.WallConcrete);
            Slab(m, -4f, 6f, 2f, 15f, M.FloorConcrete, M.WallConcrete);
            m.Solid(con, V(-23f, WallHeight + 0.1f, 17f), V(6f, 0.2f, 10f), 0f);
            m.Build("Muros_Subestacion", upperStatic != null ? upperStatic : labStatic, labMeshes);
        }

        private static void BuildSubstation(MonoBehaviour generator)
        {
            WithLock(LabDoor("Puerta_K-Escalera", V(-20f, 0f, 12.4f), -90f, 1.2f, -100f, locked: true), crowbarItem, consume: false);
            LabDoor("Puerta_Alta_Escalera_Noroeste", U(-20f, 12.9f), -90f, 1.2f, 100f);
            LabDoor("Puerta_Alta_Observacion-Subestacion", U(6f, 3.1f), -90f, 1.2f, -100f);

            var m = new PropMesh();
            // Dos filas de transformadores: se rodean por todos los lados.
            for (int i = 0; i < 3; i++) Transformer(m, U(-1.4f, 5.2f + i * 2.7f), 90f, i == 1);
            for (int i = 0; i < 2; i++) Transformer(m, U(2.4f, 6.6f + i * 2.7f), -90f, false);
            foreach (float x in new[] { -1.3f, -0.4f }) P.ElectricalPanel(m.At(U(x, 2.15f), 180f), 1.45f);
            P.ElectricalPanel(m.At(U(-3.85f, 5.5f), -90f), 1.45f);
            P.Rack(m.At(U(1.2f, 2.65f), 180f), 910);
            P.Rack(m.At(U(2.0f, 2.65f), 180f), 911);
            P.Bench(m.At(U(4.2f, 14.45f), 0f), 2.4f);
            P.Papers(m.At(U(4.6f, 14.4f)), 0.925f, 912);
            P.Stool(m.At(U(3.8f, 13.5f)));
            P.Crate(m.At(U(3.3f, 2.75f), 8f), 0.8f); // fuera del giro de la puerta de Observación
            P.Barrel(m.At(U(-3.4f, 10.9f)), M.MetalYellow);
            P.Extinguisher(m.At(U(5.85f, 5.6f), 90f));
            m.At(Vector3.zero);
            foreach (float z in new[] { 5.2f, 7.9f, 10.6f }) P.CableTray(m, U(-3.8f, 2.95f, z), U(5.8f, 2.95f, z));
            P.CableTray(m, U(-19.8f, 2.95f, 14.5f), U(5.8f, 2.95f, 14.5f));
            FloorStripe4(m, -1.4f, 7.9f, 2.6f, 7.6f);
            FloorStripe4(m, 2.4f, 7.95f, 2.6f, 4.9f);
            H.BodyBag(m.At(U(4.9f, 11.6f), 12f), 0f);
            H.Floor(m, M.DecalSmear, U(0.5f, 12.4f), 84f, 1.2f, 3.4f);
            H.Floor(m, M.DecalPool, U(0.5f, 8.0f), 0f, 1.5f, 1.4f);
            H.Wall(m, M.DecalClaws, U(5.84f, 1.6f, 8.2f), Vector3.left, 2.0f, 1.6f);
            H.Wall(m, M.DecalHands, U(-3.84f, 1.3f, 4.0f), Vector3.right, 1.2f, 1.1f);
            // Galería: tuberías frías que suben de criogenia.
            m.At(Vector3.zero);
            m.Pipe(M.MetalWhite, 0.09f, U(-19.8f, 2.75f, 12.35f), U(-4.2f, 2.75f, 12.35f));
            m.Pipe(M.MetalWhite, 0.05f, U(-19.8f, 2.50f, 12.28f), U(-4.2f, 2.50f, 12.28f));
            m.Pipe(M.MetalRed, 0.05f, U(-19.8f, 2.30f, 12.28f), U(-4.2f, 2.30f, 12.28f));
            P.Crate(m.At(U(-9.0f, 14.45f), -6f), 0.7f);
            P.Barrel(m.At(U(-14.6f, 14.5f)), M.MetalWhite);
            P.Papers(m.At(U(-11.6f, 13.2f)), 0f, 913, 0.7f);
            H.Floor(m, M.DecalSmear, U(-12.8f, 13.5f), 88f, 1.2f, 3.4f);
            H.Wall(m, M.DecalSplat, U(-6.6f, 1.6f, 14.84f), Vector3.back, 1.6f, 1.6f);
            H.Wall(m, M.DecalClaws, V(-25.84f, 3.4f, 20.4f), Vector3.right, 1.6f, 1.4f);
            H.Floor(m, M.DecalPool, V(-22.4f, 2f, 20.2f), 30f, 1.4f, 1.3f);
            m.At(Vector3.zero);
            Poster(m, "poster_tension", U(5.84f, 1.7f, 2.65f), Vector3.left);
            Sign(m, "subestacion", U(6.17f, 2.55f, 3.7f), Vector3.right);
            Sign(m, "observacion", U(5.83f, 2.55f, 3.7f), Vector3.left);
            Sign(m, "subestacion", U(-4.17f, 2.62f, 13.5f), Vector3.left);
            Sign(m, "planta1", U(-19.83f, 2.55f, 13.5f), Vector3.right);
            Sign(m, "planta2", V(-19.83f, 2.50f, 13.0f), Vector3.right);
            Sign(m, "criogenia", V(-20.17f, 2.55f, 13.0f), Vector3.left);
            m.Build("Subestacion", upperStatic != null ? upperStatic : labStatic, labMeshes);

            var cold = new Color(0.78f, 0.92f, 1f);
            var warm = new Color(1f, 0.84f, 0.62f);
            CeilingLamp("Luz_Subestacion_1", U(0.5f, WallHeight, 6.4f), 90f, generator, warm, 8f, shadows: true, flicker: 0.5f);
            CeilingLamp("Luz_Subestacion_2", U(1.6f, WallHeight, 12.6f), 0f, generator, warm, 8f, shadows: false);
            CeilingLamp("Luz_Galeria", U(-12f, WallHeight, 13.5f), 90f, generator, cold, 8f, shadows: true, flicker: 0.35f);
            CeilingLamp("Luz_Escalera_Noroeste", U(-23f, WallHeight, 19.6f), 90f, generator, cold, 8f, shadows: true, flicker: 0.45f);
            EmergencyLight("Emergencia_Subestacion", U(-3.82f, 2.5f, 7.0f), Vector3.right, generator);
            EmergencyLight("Emergencia_Galeria", U(-8f, 2.5f, 14.82f), Vector3.back, generator);
            EmergencyLight("Emergencia_Escalera_Noroeste", V(-25.82f, 2.5f, 13.4f), Vector3.right, generator);
            PointGlow("Brillo_Subestacion", U(-0.8f, 1.5f, 2.9f), new Color(1f, 0.55f, 0.18f), 1.2f, 4f);
            StatusLight("Estado_Subestacion", U(0.3f, 1.6f, 2.18f), generator, 180f);
            SteamLeak("Vapor_Galeria", U(-16.2f, 2.45f, 12.4f), new Vector3(0.2f, -0.8f, 1f));

            Hide("Taquilla_Subestacion", HidingKind.Locker, U(5.5f, 9.2f), 90f);
            Hide("Contenedor_Galeria", HidingKind.Bin, U(-6.0f, 12.6f), 180f);
            Note("Subestacion", U(3.4f, 1.5f, 2.16f), Vector3.forward, "Libro de guardia · Subestación",
                "La línea baja a criogenia por la escalera del fondo. Abajo la puerta está atrancada: solo cede con palanca.\n\nLos transformadores zumban aunque no haya corriente. He puesto la mano encima y están fríos.\n\nNo es un zumbido. Es alguien tarareando, muy despacio.");
        }

        /// <summary>Franja de peligro alrededor de un rectángulo del suelo de la planta alta.</summary>
        private static void FloorStripe4(PropMesh m, float x, float z, float w, float d)
        {
            foreach (float s in new[] { -0.5f, 0.5f })
            {
                m.Box(M.Hazard, U(x, 0.003f, z + s * d), V(w, 0.006f, 0.10f), 0f);
                m.Box(M.Hazard, U(x + s * w, 0.003f, z), V(0.10f, 0.006f, d), 0f);
            }
        }

        /// <summary>Transformador de 1,9 m de alto con aletas, bornes y cables hasta la bandeja del techo.</summary>
        private static void Transformer(PropMesh m, Vector3 at, float yaw, bool burst)
        {
            m.At(at, yaw);
            m.Solid(M.MetalGrey, V(0f, 0.10f, 0f), V(1.7f, 0.20f, 1.15f), 0.02f);
            m.Solid(burst ? M.MetalDark : M.MetalTeal, V(0f, 0.90f, 0f), V(1.5f, 1.40f, 0.80f), 0.03f);
            for (int i = 0; i < 9; i++)
                foreach (float s in new[] { -1f, 1f })
                    m.Box(M.MetalGrey, V(-0.64f + i * 0.16f, 0.88f, s * 0.47f), V(0.035f, 1.10f, 0.16f), 0.005f);
            m.Box(M.MetalDark, V(0f, 1.63f, 0f), V(1.56f, 0.06f, 0.86f), 0.01f);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 0.46f;
                for (int k = 0; k < 4; k++) m.Cylinder(M.Ceramic, V(x, 1.67f + k * 0.07f, 0f), V(x, 1.72f + k * 0.07f, 0f), 0.085f - k * 0.008f, 18, 0.01f);
                m.Cylinder(M.Copper, V(x, 1.95f, 0f), V(x, 2.02f, 0f), 0.02f, 12);
                if (!burst || i != 0) m.Pipe(M.Rubber, 0.022f, V(x, 2.0f, 0f), V(x, 2.55f, 0.12f), V(x, 2.95f, 0f));
            }
            m.Box(M.Hazard, V(0f, 1.25f, 0.555f), V(0.34f, 0.16f, 0.006f), 0f);
            m.At(Vector3.zero);
        }
    }
}

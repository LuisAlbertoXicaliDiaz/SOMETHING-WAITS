using System.Linq;
using SomethingWaits.World;
using UnityEngine;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;
using P = SomethingWaits.DebugTools.Editor.LabProps;
using R = SomethingWaits.World.MissionItemRole;
using W = SomethingWaits.DebugTools.Editor.WardProps;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// La colonia del oeste (usuario, 2026-12-26: «expande un poco mas grande el mapa con otras cabañas»): cinco cabañas, de la 4 a la 8, en 27 m
    /// ganados al bosque. Dos senderos la unen con las de siempre y otros dos con el guarda y la acampada, así que también se recorre en anillo.
    /// Las listas son propiedades, no campos: las usan otros campos estáticos de la clase y el orden entre archivos no está garantizado.
    /// Paredes, senderos y valla salen de Tools/forest-layout.json; aquí está lo de dentro y las listas que se suman a las de la misión.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        /// <summary>Claros donde no crece nada: el corro del fuego y la mesa.</summary>
        private static readonly (Vector2 at, float r)[] WestClearings = { (new Vector2(-55.5f, 9.6f), 3.4f), (new Vector2(-59.6f, 14.2f), 2.6f) };

        private static ScatterZone[] WestZones()
        {
            const R any = R.RedKeycard | R.AnyTool | R.BoltCutter | R.Battery;
            return new[]
            {
                new ScatterZone("Cabana4", -54.8f, -49.2f, -3.3f, 2.3f, allowedRoles: any),
                new ScatterZone("Cabana5", -65.8f, -59.7f, 6.2f, 11.8f, allowedRoles: any),
                new ScatterZone("Cabana6", -64.8f, -57.2f, 20.2f, 26.8f, allowedRoles: any),
                new ScatterZone("Cabana7", -55.8f, -50.2f, 29.7f, 35.3f, allowedRoles: any),
                new ScatterZone("Cabana8", -60.8f, -55.2f, -20.8f, -15.2f, allowedRoles: any),
            };
        }

        private static ContainerSpec[] WestContainers() => new[]
        {
            new ContainerSpec("Baul_Cabana4", Furniture.Trunk, LockBy.None, "Cabana4", V(-51.0f, 0f, 2.0f)),
            new ContainerSpec("Ropero_Cabana5", Furniture.Wardrobe, LockBy.None, "Cabana5", V(-60.1f, 0f, 6.6f)),
            new ContainerSpec("Alacena_Cabana6", Furniture.Cupboard, LockBy.None, "Cabana6", V(-57.6f, 0f, 22.4f)),
            new ContainerSpec("Baul_Cabana6", Furniture.Trunk, LockBy.None, "Cabana6", V(-64.4f, 0f, 24.5f)),
            new ContainerSpec("Lenera_Cabana7", Furniture.WoodBox, LockBy.None, "Cabana7", V(-50.6f, 0f, 32.9f)),
            new ContainerSpec("Caja_Cabana8", Furniture.Crate, LockBy.Crowbar, "Cabana8", V(-55.8f, 0f, -15.8f)),
            new ContainerSpec("Tocon_Colonia", Furniture.Stump, LockBy.None, OutdoorZone, V(-50.6f, 0f, 10.6f), 100f),
            new ContainerSpec("Mochila_Colonia", Furniture.Backpack, LockBy.None, OutdoorZone, V(-57.7f, 0f, 10.6f), 110f),
            new ContainerSpec("Lenera_Cabana8", Furniture.WoodBox, LockBy.None, OutdoorZone, V(-58.6f, 0f, -14.1f), 0f),
            new ContainerSpec("Colmena_Colonia", Furniture.Beehive, LockBy.None, OutdoorZone, V(-66.9f, 0f, 13.4f), 90f),
        };

        /// <summary>Son de la zona «cabañas», como las tres de siempre: sigue habiendo una sola muestra entre todas.</summary>
        private static (int area, bool locked, string name, float x, float z, float? y)[] WestSpecimens => new (int area, bool locked, string name, float x, float z, float? y)[]
        {
            (2, false, "Cabana4", -51.35f, -2.6f, 0.775f), (2, false, "Cabana6", -57.95f, 20.9f, 0.775f), (2, false, "Cabana7", -51.75f, 34.7f, 0.775f),
        };

        private static Vector3[] WestTerritory => new Vector3[]
        {
            V(-46f, 0f, 1.5f), V(-49f, 0f, 11.8f), V(-55f, 0f, 4.6f), V(-62.7f, 0f, 4.6f), V(-68.9f, 0f, 12f), V(-61f, 0f, 18.4f), V(-53.3f, 0f, 21f), V(-53f, 0f, 28f), V(-45f, 0f, 27.3f),
            V(-46f, 0f, -16.4f), V(-53.2f, 0f, -17.8f), V(-51f, 0f, -9f),
            V(-51.6f, 0f, 0f), V(-62.7f, 0f, 8.6f), V(-61f, 0f, 22f), V(-60.4f, 0f, 24.8f), V(-53f, 0f, 32.2f), V(-57f, 0f, -18f),
        };

        private static Vector3[] WestSpawns => new Vector3[] { V(-54f, 0f, 15f), V(-68.6f, 0f, 7f), V(-52f, 0f, -12f) };

        private static (string id, string zone, string title, string body)[] WestLore => new (string id, string zone, string title, string body)[]
        {
            ("Bosque_Cabana4", "Cabana4", "Inventario de la cabaña 4", "Cuatro platos, cuatro vasos, cuatro mantas.\n\nSomos tres. Cada mañana, el cuarto plato está usado y la cuarta manta, doblada.\n\nNosotros no doblamos las mantas."),
            ("Bosque_Cabana5", "Cabana5", "Lista del campamento", "Cabaña 5, grupo de los pequeños. Nueve nombres, cada uno con su dibujo al lado.\n\nLa 02 nunca tuvo campamento de verano. Lo he preguntado tres veces.\n\nLos nombres son los nuestros."),
            ("Bosque_Cabana6", "Cabana6", "Acta de la cabaña 6", "Votamos marcharnos: siete a favor, uno en contra.\n\nVolvimos a votar con papeletas, para saber quién era. Siete a favor, uno en contra.\n\nEn la 6 dormimos siete."),
            ("Bosque_Cabana7", "Cabana7", "Cuaderno del cazador", "Puse las cámaras a la altura del pecho, como para ciervo. Seis cámaras, seis árboles.\n\nEn todas las fotos sale lo mismo: esta cabaña, con la ventana encendida, y yo dentro de espaldas.\n\nHoy he ido a recogerlas. Sigo viéndome la espalda."),
            ("Bosque_Cabana8", "Cabana8", "Escrito detrás de una puerta", "Las sillas estaban mirando a la pared cuando llegamos. Las pusimos mirando a la puerta.\n\nPor la mañana miraban otra vez a la pared. Había una más.\n\nNo hemos vuelto a tocarlas. Cada semana hacen falta más sillas de las que hay en el campamento."),
        };

        private static void BuildWestShells(PropMesh m)
        {
            // La 6, la grande: sala delante y dormitorio detrás, con hueco sin puerta.
            Wall(m, true, 23.6f, -64.85f, -57.15f, M.Boards, M.Boards, Door(-60.4f, 1.3f));
            var six = Site("Cabana6").Rect;
            var tilt = Quaternion.Euler(9f, 0f, 0f);
            m.Box(M.Shingle, V(six.center.x, 2.94f, six.yMin - 1.15f), V(5.4f, 0.09f, 2.3f), 0f, Quaternion.Inverse(tilt));
            foreach (float x in new[] { -2.4f, 2.4f }) m.Solid(M.Logs, V(six.center.x + x, 1.32f, six.yMin - 2.0f), V(0.18f, 2.66f, 0.18f), 0.03f);
            m.Box(M.WoodWorn, V(six.center.x, 2.62f, six.yMin - 2.0f), V(5.2f, 0.16f, 0.14f), 0.01f);
            // Tubos de las estufas.
            foreach (var (x, z) in new[] { (-49.85f, 1.75f), (-64.2f, 21.0f) })
            {
                m.Cylinder(M.MetalRust, V(x, 3.0f, z), V(x, 5.7f, z), 0.075f, 14);
                m.Cylinder(M.MetalRust, V(x, 5.72f, z), V(x, 5.82f, z), 0.13f, 14);
            }
        }

        /// <summary>Estufa de hierro apagada; el tubo sube hasta el techo. Origen en el suelo, puerta hacia -Z.</summary>
        private static void IronStove(PropMesh m)
        {
            m.Solid(M.MetalRust, V(0f, 0.02f, 0f), V(0.80f, 0.03f, 0.80f), 0.004f);
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) m.Cylinder(M.MetalDark, V(sx * 0.18f, 0.03f, sz * 0.18f), V(sx * 0.15f, 0.20f, sz * 0.15f), 0.022f, 8);
            m.Cylinder(M.MetalDark, V(0f, 0.18f, 0f), V(0f, 0.74f, 0f), 0.25f, 24, 0.02f);
            m.Cylinder(M.MetalDark, V(0f, 0.74f, 0f), V(0f, 0.78f, 0f), 0.29f, 24, 0.008f);
            m.Collider(V(0f, 0.42f, 0f), V(0.52f, 0.78f, 0.52f));
            m.Box(M.MetalBare, V(0f, 0.44f, -0.245f), V(0.24f, 0.22f, 0.03f), 0.01f);
            m.Cylinder(M.MetalDark, V(0f, 0.76f, 0f), V(0f, WallHeight + 0.05f, 0f), 0.065f, 16);
            m.Cylinder(M.MetalWhite, V(0.10f, 0.78f, -0.10f), V(0.10f, 0.96f, -0.10f), 0.062f, 16, 0.014f);
        }

        private static void BuildWestCabins(MonoBehaviour power)
        {
            var m = new PropMesh();
            // Cabaña 4: puesta para cuatro.
            W.Bunk(m.At(V(-53.7f, 0f, 2.3f)), 81);
            P.Desk(m.At(V(-51.6f, 0f, -2.85f)), 1.4f);
            P.Papers(m.At(V(-51.9f, 0f, -2.85f)), 0.765f, 82);
            P.Chair(m.At(V(-52.5f, 0f, -1.6f), 60f));
            IronStove(m.At(V(-49.85f, 0f, 1.75f), 90f));
            // Cabaña 5: literas y dibujos.
            W.Bunk(m.At(V(-64.7f, 0f, 11.8f)), 83);
            W.Bunk(m.At(V(-61.0f, 0f, 11.8f)), 84);
            P.Papers(m.At(V(-63.0f, 0f, 9.4f)), 0f, 85, 1.0f);
            m.Matrix = Matrix4x4.TRS(V(-61.4f, 0.26f, 9.2f), Quaternion.Euler(90f, -30f, 0f), Vector3.one);
            P.Chair(m);
            // Cabaña 6: la sala, con mesa y estufa; detrás, el dormitorio.
            P.Desk(m.At(V(-58.2f, 0f, 20.65f)), 1.6f);
            P.Papers(m.At(V(-58.6f, 0f, 20.65f)), 0.765f, 86);
            P.Chair(m.At(V(-59.3f, 0f, 21.7f), 40f));
            P.Chair(m.At(V(-62.9f, 0f, 22.6f), 200f));
            IronStove(m.At(V(-64.2f, 0f, 21.0f), -90f));
            P.Shelf(m.At(V(-63.0f, 0f, 23.25f)), 1.4f, 87);
            W.Bunk(m.At(V(-63.7f, 0f, 26.8f)), 88);
            W.Bunk(m.At(V(-61.4f, 0f, 26.8f)), 89);
            // Cabaña 7: la del cazador.
            P.Desk(m.At(V(-51.2f, 0f, 34.85f), 180f), 1.5f);
            P.Papers(m.At(V(-51.0f, 0f, 34.75f)), 0.765f, 90);
            P.Chair(m.At(V(-51.2f, 0f, 33.9f), 180f));
            W.Bunk(m.At(V(-55.8f, 0f, 31.5f), -90f), 91);
            P.Crate(m.At(V(-50.7f, 0f, 30.3f), 8f), 0.6f);
            foreach (float x in new[] { -53.9f, -52.7f }) { m.At(V(x, 1.95f, 35.22f), 180f); DeerSkull(m); }
            // Cabaña 8: las sillas.
            foreach (float z in new[] { -20.2f, -19.3f, -18.4f, -17.5f, -16.6f }) P.Chair(m.At(V(-59.2f, 0f, z), z < -20f ? 78f : 90f)); // de cara a la pared del fondo
            P.Barrel(m.At(V(-55.7f, 0f, -20.3f)), M.MetalRust);
            m.At(Vector3.zero);
            m.Build("Colonia_Muebles", labStatic, labMeshes);

            var d = new PropMesh();
            H.Wall(d, M.DecalTally, V(-54.84f, 1.5f, -1.9f), Vector3.right, 1.5f, 1.2f);
            H.Floor(d, M.DecalSmear, V(-61.6f, 0f, 24.8f), 80f, 1.2f, 3.0f);
            H.Wall(d, M.DecalHands, V(-64.84f, 1.3f, 25.9f), Vector3.right, 1.2f, 1.1f);
            H.Wall(d, M.DecalClaws, V(-60.84f, 1.5f, -19.2f), Vector3.right, 1.7f, 1.5f);
            H.Wall(d, M.DecalNoSleep, V(-58.4f, 1.75f, -15.16f), Vector3.back, 1.9f, 1.1f);
            H.Floor(d, M.DecalPool, V(-54.2f, 0f, 33.4f), 20f, 1.2f, 1.0f);
            d.At(Vector3.zero);
            Drawing(d, "dibujo_muchos", V(-65.84f, 1.5f, 7.4f), Vector3.right, -4f);
            Drawing(d, "dibujo_amigo", V(-65.84f, 1.45f, 10.7f), Vector3.right, 5f);
            Drawing(d, "dibujo_puerta", V(-62.9f, 1.5f, 11.84f), Vector3.back, 3f);
            Shade(d, "Colonia_Manchas");

            Hide("Bosque_Cabana4", HidingKind.Bed, V(-53.8f, 0f, -2.7f), 180f);
            Hide("Bosque_Cabana5", HidingKind.Locker, V(-65.35f, 0f, 8.9f), -90f);
            Hide("Bosque_Cabana6", HidingKind.Bed, V(-58.5f, 0f, 26.2f), 0f);
            Hide("Bosque_Cabana7", HidingKind.Bin, V(-55.0f, 0f, 34.75f), 0f);
            Hide("Bosque_Cabana8", HidingKind.Locker, V(-56.4f, 0f, -20.35f), 180f);
            foreach (var (n, x, z) in new[] { ("4", -52f, -0.5f), ("5", -62.7f, 9f), ("6", -61f, 21.8f), ("6_Dormitorio", -61f, 25.3f), ("7", -53f, 32.5f), ("8", -58f, -18f) })
                CeilingLamp("Luz_Cabana_" + n, V(x, WallHeight, z), 0f, power, WarmLamp, 4.6f, shadows: n is "6" or "8", flicker: n is "8" or "5" ? 0.5f : 0f);
        }

        private static void BuildWestOutdoors(PropMesh m)
        {
            SignPost(m, -43.4f, -3.6f, ("cabanas_oeste", -70f), ("comedor", 175f), ("estacion", 80f));
            SignPost(m, -41.6f, 15.8f, ("cabanas_oeste", -110f), ("cabanas", 90f));
            SignPost(m, -51.6f, 16.2f, ("cabanas", 100f), ("teleferico", 50f), ("estacion", 125f));
            SignPost(m, -42.4f, -13.0f, ("cabanas_oeste", -110f), ("comedor", 75f));
            Vector3 fire = V(-55.5f, GroundHeight(-55.5f, 9.6f), 9.6f);
            Campfire(m.At(fire), 116);
            foreach (float a in new[] { 70f, 190f, 310f })
            {
                Vector3 p = fire + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.8f, s = Quaternion.Euler(0f, a + 90f, 0f) * Vector3.forward;
                p.y = GroundHeight(p.x, p.z);
                m.At(Vector3.zero);
                m.Cylinder(M.Bark, p - s * 0.75f + Vector3.up * 0.18f, p + s * 0.75f + Vector3.up * 0.18f, 0.2f, 12);
                m.Collider(p + Vector3.up * 0.2f, V(0.9f, 0.4f, 0.9f));
            }
            PicnicTable(m.At(V(-59.6f, GroundHeight(-59.6f, 14.2f), 14.2f), 20f));
            WoodPile(m.At(V(-52.4f, 0f, -4.35f)), 2.4f, 117);
            WoodPile(m.At(V(-49.1f, 0f, 33.4f), 90f), 2.2f, 118);
            m.At(Vector3.zero);
        }

        private static void BuildWestLamps()
        {
            LampPost("Farol_Colonia", -51.9f, 13.0f, -60f, on: true, flicker: 0.25f);
            LampPost("Farol_Colonia_Sur", -47.6f, -2.6f, 20f, on: false);
            LampPost("Farol_Colonia_Norte", -55.2f, 27.2f, 80f, on: true, flicker: 0.5f);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using H = SomethingWaits.DebugTools.Editor.HorrorProps;
using M = SomethingWaits.DebugTools.Editor.LabMaterials;

namespace SomethingWaits.DebugTools.Editor
{
    /// <summary>
    /// Conductos largos de la planta alta (plano aprobado por el usuario, 2026-12-23). Se cruzan agachado.
    /// A: Depósito – Archivo médico – Recepción – Quirófano, por fuera del muro oeste y del sur. B: Quirófano – Entreplanta, colgado sobre el Muelle.
    /// </summary>
    public static partial class PrototypeAssetBuilder
    {
        // Eje de cada tramo. Las bocas caen en el eje del muro que atraviesan.
        private const float DuctMorgueZ = -10.5f, DuctWestX = 4.5f, DuctSouthZ = -25.5f, DuctReceptionX = 15.4f, DuctSurgeryX = 26.4f, DuctSurgeryZ = -19f, DuctDockX = 37.2f;
        private const float DuctHalf = 0.76f, DuctPlate = 0.12f, DuctOuter = DuctHalf + DuctPlate * 0.5f;

        /// <summary>Un tramo recto: rectángulo de paso (x, z) y si cada extremo es una boca abierta.</summary>
        private readonly struct DuctRun
        {
            public readonly bool AlongX, OpenStart, OpenEnd;
            public readonly float At, From, To;
            public DuctRun(bool alongX, float at, float from, float to, bool openStart = false, bool openEnd = false)
            {
                AlongX = alongX;
                At = at;
                From = from;
                To = to;
                OpenStart = openStart;
                OpenEnd = openEnd;
            }
            private const float Inner = DuctHalf - DuctPlate * 0.5f;
            public bool Contains(float x, float z) => AlongX ? x > From && x < To && Mathf.Abs(z - At) < Inner : z > From && z < To && Mathf.Abs(x - At) < Inner;
        }

        private const float DuctInner = DuctHalf - DuctPlate * 0.5f;

        private static readonly DuctRun[] DuctA =
        {
            new(true, DuctMorgueZ, DuctWestX - DuctInner, 6f, openEnd: true),
            new(false, DuctWestX, DuctSouthZ - DuctInner, DuctMorgueZ + DuctInner),
            new(true, RecordsDuctZ, RecordsX1, DuctWestX + DuctInner, openStart: true), // ramal al Archivo médico
            new(true, DuctSouthZ, DuctWestX - DuctInner, DuctSurgeryX + DuctInner),
            new(false, DuctReceptionX, DuctSouthZ - DuctInner, -24f, openEnd: true),
            new(false, DuctSurgeryX, DuctSouthZ - DuctInner, -24f, openEnd: true),
        };

        private static readonly DuctRun[] DuctB =
        {
            new(true, DuctSurgeryZ, 30f, DuctDockX + DuctInner, openStart: true),
            new(false, DuctDockX, DuctSurgeryZ - DuctInner, MezzZ0, openEnd: true),
        };

        /// <summary>Delante de cada boca: que no se ponga ahí ningún mueble.</summary>
        private static Vector3[] UpperDuctMouths => new[]
        {
            U(6.9f, DuctMorgueZ), U(2.2f, RecordsDuctZ), U(DuctReceptionX, -23.1f), U(DuctSurgeryX, -23.1f), U(29.1f, DuctSurgeryZ), U(DuctDockX, MezzZ0 + 0.9f),
        };

        private static void BuildUpperDucts()
        {
            var m = new PropMesh();
            DuctShell(m, DuctA);
            // Lo que se ve arrastrándose: marcas de quien pasó antes, y una tubería que guía hasta la salida.
            m.Pipe(M.Copper, 0.022f, U(6f, 1.06f, DuctMorgueZ + 0.64f), U(DuctWestX - 0.64f, 1.06f, DuctMorgueZ + 0.64f),
                U(DuctWestX - 0.64f, 1.06f, RecordsDuctZ + 0.80f), U(DuctWestX - 0.64f, 1.20f, RecordsDuctZ + 0.80f), U(DuctWestX - 0.64f, 1.20f, RecordsDuctZ - 0.80f), U(DuctWestX - 0.64f, 1.06f, RecordsDuctZ - 0.80f), // por encima de la boca del archivo
                U(DuctWestX - 0.64f, 1.06f, DuctSouthZ - 0.64f), U(DuctSurgeryX + 0.64f, 1.06f, DuctSouthZ - 0.64f), U(DuctSurgeryX + 0.64f, 1.06f, -24f));
            H.Wall(m, M.DecalHands, U(DuctWestX - 0.695f, 0.62f, -14.2f), Vector3.right, 0.9f, 0.7f);
            H.Wall(m, M.DecalClaws, U(10.4f, 0.62f, DuctSouthZ - 0.695f), Vector3.forward, 1.2f, 0.8f);
            H.Wall(m, M.DecalHands, U(20.6f, 0.62f, DuctSouthZ + 0.695f), Vector3.back, 0.9f, 0.7f);
            H.Floor(m, M.DecalSmear, U(DuctWestX, -18.8f), 3f, 0.9f, 3.0f);
            H.Floor(m, M.DecalSmear, U(18.2f, DuctSouthZ), 88f, 0.9f, 3.0f);
            m.At(Vector3.zero);
            m.Build("Conducto_Alta_A", labStatic, labMeshes);

            m = new PropMesh();
            DuctShell(m, DuctB);
            // Cuelga del techo del Muelle con varillas y una cuna de perfil en cada una.
            for (float z = DuctSurgeryZ + 1.4f; z < MezzZ0 - 0.6f; z += 2.8f)
            {
                foreach (float s in new[] { -0.9f, 0.9f })
                    m.Cylinder(M.MetalDark, V(DuctDockX + s, Upper - 0.3f, z), V(DuctDockX + s, s < 0f && z > -16f ? DockHeight - 0.6f : DockHeight, z), 0.018f, 8); // al oeste, del carril de la grúa
                m.Box(M.MetalDark, V(DuctDockX, Upper - 0.26f, z), V(1.96f, 0.08f, 0.1f), 0.006f);
            }
            H.Floor(m, M.DecalSmear, U(DuctDockX, -9.6f), 2f, 0.9f, 3.2f);
            H.Wall(m, M.DecalHands, U(DuctDockX + 0.695f, 0.62f, -14.6f), Vector3.left, 0.9f, 0.7f);
            m.At(Vector3.zero);
            // Marco amarillo de la boca de la Entreplanta: sale de una barandilla, no de un muro.
            foreach (float s in new[] { -0.76f, 0.76f }) m.Box(M.MetalYellow, U(DuctDockX + s, 0.66f, MezzZ0 + 0.01f), V(0.16f, 1.32f, 0.06f), 0.006f);
            m.Box(M.MetalYellow, U(DuctDockX, 1.33f, MezzZ0 + 0.01f), V(1.68f, 0.16f, 0.06f), 0.006f);
            m.Build("Conducto_Alta_B", labStatic, labMeshes);

            // Pilotos rojos en los codos: sin ellos, 38 m a oscuras no se leen.
            var pilot = new Color(1f, 0.30f, 0.20f);
            PointGlow("Piloto_Conducto_A1", U(DuctWestX, 1.05f, DuctSouthZ + 0.3f), pilot, 0.7f, 3.2f);
            PointGlow("Piloto_Conducto_A2", U(DuctReceptionX, 1.05f, DuctSouthZ), pilot, 0.7f, 3.2f);
            PointGlow("Piloto_Conducto_B", U(DuctDockX, 1.05f, DuctSurgeryZ), pilot, 0.7f, 3.2f);

            DuctEcho("A", DuctA);
            DuctEcho("B", DuctB);
        }

        private static void DuctEcho(string name, DuctRun[] runs)
        {
            for (int i = 0; i < runs.Length; i++)
            {
                var r = runs[i];
                float mid = (r.From + r.To) * 0.5f, length = r.To - r.From;
                Crawlway($"Eco_Conducto_Alta_{name}_{i + 1}", r.AlongX ? U(mid, 0.6f, r.At) : U(r.At, 0.6f, mid), r.AlongX ? V(length, 1.3f, 1.5f) : V(1.5f, 1.3f, length));
            }
        }

        /// <summary>Chapa alrededor de la unión de los tramos: cada cara se corta donde desemboca otro tramo, así codos y cruces quedan abiertos.</summary>
        private static void DuctShell(PropMesh m, DuctRun[] runs)
        {
            m.At(U(0f, 0f));
            foreach (var r in runs)
            {
                // Suelo y techo: los tramos en x van enteros; los de z, sin lo que ya cubren aquellos.
                float a = r.OpenStart ? r.From : r.From - DuctPlate, b = r.OpenEnd ? r.To : r.To + DuctPlate;
                var decks = new List<(float, float)> { (a, b) };
                if (!r.AlongX)
                    foreach (var o in runs.Where(o => o.AlongX && r.At > o.From - DuctPlate - 0.01f && r.At < o.To + DuctPlate + 0.01f))
                        decks = Cut(decks, o.At - DuctOuter, o.At + DuctOuter);
                foreach (var (from, to) in decks)
                {
                    Place(m, M.Grate, r, (from + to) * 0.5f, 0f, -0.1f, to - from, 0.2f, DuctOuter * 2f);
                    Place(m, M.MetalBare, r, (from + to) * 0.5f, 0f, 1.31f, to - from, 0.12f, DuctOuter * 2f);
                }

                foreach (float s in new[] { -1f, 1f })
                {
                    var walls = new List<(float, float)> { (a, b) };
                    foreach (var o in runs)
                    {
                        if (o.AlongX == r.AlongX) continue;
                        float line = r.At + s * (DuctInner + 0.05f);
                        if (!(r.AlongX ? o.Contains(o.At, line) : o.Contains(line, o.At))) continue;
                        // El poste de la esquina lo pone el tramo en z.
                        float cut = DuctInner + (r.AlongX ? DuctPlate : 0f);
                        walls = Cut(walls, o.At - cut, o.At + cut);
                    }
                    foreach (var (from, to) in walls)
                        if (to - from > DuctPlate + 0.03f) Place(m, M.MetalBare, r, (from + to) * 0.5f, s * DuctHalf, 0.63f, to - from, 1.26f, DuctPlate);
                }
                // Tapas de los extremos que no son boca ni dan a otro tramo.
                foreach (var (open, end, s) in new[] { (r.OpenStart, r.From, -1f), (r.OpenEnd, r.To, 1f) })
                {
                    float beyond = end + s * 0.05f;
                    if (open || runs.Any(o => r.AlongX ? o.Contains(beyond, r.At) : o.Contains(r.At, beyond))) continue;
                    if (runs.Any(o => o.AlongX != r.AlongX && Mathf.Abs(o.At + s * DuctInner - end) < 0.01f)) continue; // codo: ya la pone la cara del otro
                    Place(m, M.MetalBare, r, end + s * DuctPlate * 0.5f, 0f, 0.63f, DuctPlate, 1.26f, DuctInner * 2f);
                }

                // Costillas cada 1,1 m, menos en los cruces.
                for (float t = r.From + 0.7f; t < r.To - 0.3f; t += 1.1f)
                {
                    if (runs.Any(o => o.AlongX != r.AlongX && (r.AlongX ? o.Contains(t, r.At) : o.Contains(r.At, t)))) continue;
                    foreach (float s in new[] { -0.69f, 0.69f }) Rib(t, s, 0.62f, 1.24f, 0.03f);
                    Rib(t, 0f, 1.235f, 0.03f, 1.4f);
                }
                void Rib(float t, float side, float y, float h, float w) =>
                    m.Box(M.MetalGrey, r.AlongX ? V(t, y, r.At + side) : V(r.At + side, y, t), r.AlongX ? V(0.08f, h, w) : V(w, h, 0.08f), 0.005f);
            }
            m.At(Vector3.zero);
        }

        private static void Place(PropMesh m, Material mat, DuctRun r, float t, float side, float y, float length, float height, float width) =>
            m.Solid(mat, r.AlongX ? V(t, y, r.At + side) : V(r.At + side, y, t), r.AlongX ? V(length, height, width) : V(width, height, length), 0f);

        private static List<(float, float)> Cut(List<(float, float)> pieces, float from, float to)
        {
            var left = new List<(float, float)>();
            foreach (var (a, b) in pieces)
            {
                if (from > a + 0.01f) left.Add((a, Mathf.Min(b, from)));
                if (to < b - 0.01f) left.Add((Mathf.Max(a, to), b));
            }
            return left;
        }
    }
}

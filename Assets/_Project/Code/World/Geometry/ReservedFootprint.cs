using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Huella horizontal (OBB en el plano XZ) reservada durante la construcción del escenario para elementos del decorado
    /// sin colisionador (p. ej. cuerpos sentados o tendidos). Evita que los muebles generados invadan esos cuerpos
    /// sin añadir colisionadores que estorben a jugadores o criaturas.
    /// </summary>
    [Serializable]
    public struct ReservedFootprint
    {
        public Vector3 Center;
        public Vector2 HalfSize;
        public float Yaw;
        public string Kind;

        public ReservedFootprint(Vector3 center, Vector2 halfSize, float yaw, string kind)
        {
            Center = center;
            HalfSize = new Vector2(Mathf.Max(0.01f, halfSize.x), Mathf.Max(0.01f, halfSize.y));
            Yaw = yaw;
            Kind = kind ?? string.Empty;
        }

        /// <summary>Comprueba si esta huella solapa en XZ (y misma planta) con una caja orientada.</summary>
        public bool Overlaps(Vector3 boxCenter, Vector2 boxHalfSize, float boxYaw, float margin = 0f, float maxFloorDelta = 1.5f)
        {
            if (Mathf.Abs(Center.y - boxCenter.y) > maxFloorDelta) return false;
            return BoxesOverlap2D(
                new Vector2(Center.x, Center.z),
                HalfSize + Vector2.one * Mathf.Max(0f, margin),
                Yaw,
                new Vector2(boxCenter.x, boxCenter.z),
                boxHalfSize,
                boxYaw);
        }

        /// <summary>Devuelve true si alguna huella de la lista solapa con la caja indicada.</summary>
        public static bool OverlapsAny(IReadOnlyList<ReservedFootprint> footprints, Vector3 boxCenter, Vector2 boxHalfSize, float boxYaw, float margin = 0f, float maxFloorDelta = 1.5f)
        {
            if (footprints == null) return false;
            for (int i = 0; i < footprints.Count; i++)
                if (footprints[i].Overlaps(boxCenter, boxHalfSize, boxYaw, margin, maxFloorDelta))
                    return true;
            return false;
        }

        /// <summary>Distancia mínima entre dos cajas orientadas en XZ (0 si se solapan).</summary>
        public static float EdgeDistance2D(Vector2 centerA, Vector2 halfA, float yawA, Vector2 centerB, Vector2 halfB, float yawB)
        {
            if (BoxesOverlap2D(centerA, halfA, yawA, centerB, halfB, yawB)) return 0f;
            Axes(yawA, out var ax, out var az);
            Axes(yawB, out var bx, out var bz);
            float minDist = float.MaxValue;
            Vector2[] cornersA = Corners(centerA, halfA, ax, az);
            Vector2[] cornersB = Corners(centerB, halfB, bx, bz);
            for (int i = 0; i < 4; i++)
            {
                minDist = Mathf.Min(minDist, PointToBoxDistance2D(cornersA[i], centerB, halfB, bx, bz));
                minDist = Mathf.Min(minDist, PointToBoxDistance2D(cornersB[i], centerA, halfA, ax, az));
            }
            return minDist;
        }

        /// <summary>Teorema del eje separador (SAT) en 2D para dos rectángulos orientados por ángulo Y de Unity.</summary>
        public static bool BoxesOverlap2D(Vector2 centerA, Vector2 halfA, float yawA, Vector2 centerB, Vector2 halfB, float yawB)
        {
            Axes(yawA, out var ax, out var az);
            Axes(yawB, out var bx, out var bz);
            Vector2 delta = centerB - centerA;

            return OverlapOnAxis(delta, ax, halfA, ax, az, halfB, bx, bz)
                && OverlapOnAxis(delta, az, halfA, ax, az, halfB, bx, bz)
                && OverlapOnAxis(delta, bx, halfA, ax, az, halfB, bx, bz)
                && OverlapOnAxis(delta, bz, halfA, ax, az, halfB, bx, bz);
        }

        private static void Axes(float yawDegrees, out Vector2 right, out Vector2 forward)
        {
            float rad = yawDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            // En Unity: Euler(0, yaw, 0) * Vector3.right = (cos, 0, -sin); * Vector3.forward = (sin, 0, cos)
            right = new Vector2(cos, -sin);
            forward = new Vector2(sin, cos);
        }

        private static bool OverlapOnAxis(Vector2 delta, Vector2 axis, Vector2 halfA, Vector2 ax, Vector2 az, Vector2 halfB, Vector2 bx, Vector2 bz)
        {
            float projDelta = Mathf.Abs(Vector2.Dot(delta, axis));
            float projA = halfA.x * Mathf.Abs(Vector2.Dot(ax, axis)) + halfA.y * Mathf.Abs(Vector2.Dot(az, axis));
            float projB = halfB.x * Mathf.Abs(Vector2.Dot(bx, axis)) + halfB.y * Mathf.Abs(Vector2.Dot(bz, axis));
            return projDelta < projA + projB;
        }

        private static Vector2[] Corners(Vector2 center, Vector2 half, Vector2 rx, Vector2 rz) => new[]
        {
            center + rx * half.x + rz * half.y,
            center - rx * half.x + rz * half.y,
            center - rx * half.x - rz * half.y,
            center + rx * half.x - rz * half.y,
        };

        private static float PointToBoxDistance2D(Vector2 point, Vector2 center, Vector2 half, Vector2 rx, Vector2 rz)
        {
            Vector2 d = point - center;
            float px = Vector2.Dot(d, rx);
            float pz = Vector2.Dot(d, rz);
            float dx = Mathf.Max(0f, Mathf.Abs(px) - half.x);
            float dz = Mathf.Max(0f, Mathf.Abs(pz) - half.y);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}

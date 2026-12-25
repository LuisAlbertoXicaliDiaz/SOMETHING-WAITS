using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Mueve a la figura que se asoma en el bosque y cruza el menú (usuario, 2026-12-24: «se ven muy flojas»): asomarse agarrada al tronco,
    /// andar arrastrando una pierna y quedarse de pie torciendo la cabeza. Los huesos vienen sin giro en reposo: los ángulos son los del modelo, que mira a +Z.
    /// </summary>
    public sealed class WatcherPose : MonoBehaviour
    {
        /// <summary>El orden de siluetas.py.</summary>
        private enum Bone { Hips, Chest, Head, ArmL, ForearmL, HandL, ArmR, ForearmR, HandR, ThighL, ShinL, FootL, ThighR, ShinR, FootR }
        private static readonly string[] Names = { "Cadera", "Pecho", "Cabeza", "BrazoIzq", "AntebrazoIzq", "ManoIzq", "BrazoDer", "AntebrazoDer", "ManoDer", "MusloIzq", "PiernaIzq", "PieIzq", "MusloDer", "PiernaDer", "PieDer" };

        /// <summary>Metros que avanza en cada paso de <see cref="Walk"/>.</summary>
        public const float Stride = 0.52f;

        [SerializeField] private Transform[] bones = System.Array.Empty<Transform>();

        private Transform[] sorted;
        private Vector3 hips;

        private void Ready()
        {
            if (sorted != null) return;
            sorted = new Transform[Names.Length];
            for (int i = 0; i < Names.Length; i++) sorted[i] = System.Array.Find(bones, b => b.name == Names[i]);
            hips = sorted[0].localPosition;
        }

        private void Turn(Bone bone, float x, float y = 0f, float z = 0f) => sorted[(int)bone].localRotation = Quaternion.Euler(x, y, z);

        private void Leg(bool left, float thigh, float knee, float side)
        {
            Turn(left ? Bone.ThighL : Bone.ThighR, thigh, 0f, side);
            Turn(left ? Bone.ShinL : Bone.ShinR, knee);
            Turn(left ? Bone.FootL : Bone.FootR, -(thigh + knee) * 0.75f);
        }

        /// <summary>Andar encorvado, con la pierna izquierda a rastras. <paramref name="metres"/>: lo recorrido.</summary>
        public void Walk(float metres)
        {
            Ready();
            float a = metres / Stride * Mathf.PI, s = Mathf.Sin(a), c = Mathf.Cos(a);
            sorted[0].localPosition = hips + new Vector3(0.022f * s, -0.055f - 0.030f * s * s, 0f);
            Turn(Bone.Hips, 7f, s * 7f, s * 3.5f);
            Turn(Bone.Chest, 19f, -s * 10f, -s * 5f + 3f);
            Turn(Bone.Head, 14f + 6f * c, 8f, 24f + 5f * s);
            Leg(false, -s * 25f - 9f, 10f + 40f * Mathf.Max(0f, c), 0f);
            Leg(true, s * 15f - 6f, 9f + 12f * Mathf.Max(0f, -c), 0f);
            // Los brazos cuelgan y llegan tarde al paso.
            float late = Mathf.Sin(a - 0.9f);
            Turn(Bone.ArmL, -21f - late * 9f, 0f, -4f);
            Turn(Bone.ForearmL, -10f - Mathf.Max(0f, late) * 10f);
            Turn(Bone.HandL, 8f);
            Turn(Bone.ArmR, -21f + late * 14f, 0f, 4f);
            Turn(Bone.ForearmR, -14f - Mathf.Max(0f, -late) * 14f);
            Turn(Bone.HandR, 10f);
        }

        /// <summary>De pie, mirando. <paramref name="tilt"/> (0…1): cuánto ha torcido ya la cabeza; <paramref name="t"/>: el tiempo, para que respire.</summary>
        public void Stand(float tilt, float t)
        {
            Ready();
            float breath = Mathf.Sin(t * 1.3f);
            sorted[0].localPosition = hips + Vector3.down * 0.02f;
            Turn(Bone.Hips, 2f, 0f, 1.5f);
            Turn(Bone.Chest, 9f + breath * 1.2f, 0f, -2f);
            Turn(Bone.Head, 5f, 6f * tilt, 8f + 34f * Mathf.SmoothStep(0f, 1f, tilt));
            Leg(true, -7f, 10f, 1f);
            Leg(false, -2f, 5f, -2f);
            Turn(Bone.ArmL, -11f + breath, 0f, -3f);
            Turn(Bone.ForearmL, -9f);
            Turn(Bone.HandL, 6f);
            Turn(Bone.ArmR, -9f - breath, 0f, 3f);
            Turn(Bone.ForearmR, -15f);
            Turn(Bone.HandR, 4f);
        }

        /// <summary>
        /// Asomada junto a un tronco: el cuerpo se ladea hacia fuera y una mano se agarra a la corteza.
        /// <paramref name="side"/>: a qué lado suyo está el tronco (1, su +X); <paramref name="out01"/>: cuánto se ha asomado.
        /// </summary>
        public void Peek(float side, float out01, float t)
        {
            Ready();
            float k = Mathf.SmoothStep(0f, 1f, out01), breath = Mathf.Sin(t * 1.7f);
            sorted[0].localPosition = hips + new Vector3(0f, -0.05f, 0f);
            Turn(Bone.Hips, 4f, 0f, side * 7f * k);
            Turn(Bone.Chest, 13f + breath, side * -6f, side * 9f * k);
            Turn(Bone.Head, 2f, side * -8f, side * (10f + 24f * k) + breath * 1.5f);
            Leg(side > 0f, -10f, 18f, -side * 7f * k);
            Leg(side < 0f, -4f, 9f, -side * 9f * k);
            bool right = side > 0f;
            Turn(right ? Bone.ArmR : Bone.ArmL, -48f, side * 12f, side * 34f);
            Turn(right ? Bone.ForearmR : Bone.ForearmL, -58f, 0f, side * 30f);
            Turn(right ? Bone.HandR : Bone.HandL, 22f, 0f, side * 20f);
            Turn(right ? Bone.ArmL : Bone.ArmR, -12f + breath, 0f, -side * 9f * k);
            Turn(right ? Bone.ForearmL : Bone.ForearmR, -16f);
            Turn(right ? Bone.HandL : Bone.HandR, 6f);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Zona de agua que se pisa: el sótano inundado (Parte 4) y el lago del bosque. El host consulta aquí si los pasos de un jugador
    /// pisan agua; cuando el panel de achique vacía el sótano, deja de amplificar el ruido.
    /// En su propio archivo para que Unity serialice el MonoBehaviour correctamente en la escena.
    /// </summary>
    public sealed class FloodedWaterZone : MonoBehaviour
    {
        private static readonly List<FloodedWaterZone> Active = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        [SerializeField] private Bounds worldBounds = new(new Vector3(5f, -4f, -6f), new Vector3(50f, 1.2f, 36f));
        [SerializeField] private Rect[] dryRects = System.Array.Empty<Rect>();
        [Tooltip("Orilla ovalada alrededor del centro de la caja (x, z). Cero = toda la caja.")]
        [SerializeField] private Vector2 radii;
        [SerializeField] private BasementWaterSettings settings;

        private float waterLevel01 = 1f;

        public static IReadOnlyList<FloodedWaterZone> All => Active;
        public float WaterLevel01 => waterLevel01;
        public bool IsFlooded => BasementWaterLogic.IsFlooded(waterLevel01);
        public Bounds WorldBounds => worldBounds;

        private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        private void OnDisable() => Active.Remove(this);

        public void SetWaterLevel(float level01) => waterLevel01 = Mathf.Clamp01(level01);

        public bool ContainsWaterAt(Vector3 feet)
        {
            if (!IsFlooded) return false;
            if (!worldBounds.Contains(feet)) return false;
            if (feet.y > worldBounds.center.y + 0.45f) return false; // plataformas secas elevadas
            if (radii.x > 0f && radii.y > 0f)
            {
                float x = (feet.x - worldBounds.center.x) / radii.x, z = (feet.z - worldBounds.center.z) / radii.y;
                if (x * x + z * z > 1f) return false;
            }
            for (int i = 0; i < dryRects.Length; i++)
                if (dryRects[i].Contains(new Vector2(feet.x, feet.z))) return false;
            return true;
        }

        public static bool IsFloodedAt(Vector3 feet)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var z = Active[i];
                if (z == null) { Active.RemoveAt(i); continue; }
                if (z.ContainsWaterAt(feet)) return true;
            }
            return false;
        }

        public static bool TryGetStepFactor(Vector3 feet, StimulusType step, out float factor)
        {
            factor = 1f;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var z = Active[i];
                if (z == null) { Active.RemoveAt(i); continue; }
                if (!z.ContainsWaterAt(feet)) continue;
                float walkF = z.settings != null ? z.settings.WalkWaterFactor : 1.45f;
                float runF = z.settings != null ? z.settings.RunWaterFactor : 1.85f;
                float crouchF = z.settings != null ? z.settings.CrouchWaterFactor : 0.85f;
                factor = BasementWaterLogic.StepNoiseFactor(step, true, walkF, runF, crouchF);
                return true;
            }
            return false;
        }
    }
}

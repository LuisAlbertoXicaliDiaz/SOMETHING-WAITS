using System;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Intensidades de los estímulos (escala 0–100) y cadencia de pasos. Valores de PROTOTIPO:
    /// la tabla principal viene del handoff 003; lo marcado como Claude Code es provisional.
    /// </summary>
    [CreateAssetMenu(menuName = "SOMETHING WAITS/Ajustes de estímulos", fileName = "StimulusSettings")]
    public sealed class StimulusSettings : ScriptableObject
    {
        public const float MaxIntensity = 100f;

        [Serializable]
        public struct Entry
        {
            public StimulusType Type;
            [Range(0f, MaxIntensity)] public float Intensity;
        }

        [SerializeField] private Entry[] intensities = Defaults();

        [Header("Pasos (Claude Code, provisional)")]
        [Min(0.05f)] public float WalkStepInterval = 0.5f;
        [Min(0.05f)] public float RunStepInterval = 0.35f;
        [Min(0.05f)] public float CrouchStepInterval = 0.8f;
        [Tooltip("Velocidad horizontal por debajo de la cual no hay pasos.")]
        [Min(0f)] public float MinStepSpeed = 0.5f;

        [Header("Cristales y latas (propuesta 001, provisional)")]
        [Tooltip("Parte de la intensidad de los restos al pisarlos caminando. Corriendo, entera.")]
        [Range(0f, 1f)] public float DebrisWalkFactor = 0.7f;
        [Tooltip("Lo mismo, agachado y despacio.")]
        [Range(0f, 1f)] public float DebrisCrouchFactor = 0.1f;

        [Header("Registro y depuración (Claude Code, provisional)")]
        [Min(16)] public int LogCapacity = 256;
        [Tooltip("Metros de alcance por punto de intensidad en la regla de distancia provisional (sin criaturas todavía).")]
        [Min(0f)] public float RangePerIntensityPoint = 0.6f;

        public static Entry[] Defaults() => new[]
        {
            new Entry { Type = StimulusType.Walk, Intensity = 10f },
            new Entry { Type = StimulusType.Crouch, Intensity = 3f },
            new Entry { Type = StimulusType.Run, Intensity = 25f },
            new Entry { Type = StimulusType.DoorSlow, Intensity = 8f },
            new Entry { Type = StimulusType.DoorFast, Intensity = 20f },
            new Entry { Type = StimulusType.PickupItem, Intensity = 5f },
            new Entry { Type = StimulusType.StructureHit, Intensity = 35f },
            new Entry { Type = StimulusType.Machinery, Intensity = 45f },
            new Entry { Type = StimulusType.DropItem, Intensity = 5f },
            new Entry { Type = StimulusType.Switch, Intensity = 6f },
            new Entry { Type = StimulusType.BrokenGlass, Intensity = 42f },
            new Entry { Type = StimulusType.LooseCans, Intensity = 30f },
            new Entry { Type = StimulusType.Toy, Intensity = 40f },
            new Entry { Type = StimulusType.Gunshot, Intensity = 90f },
        };

        /// <summary>Intensidad configurada (0 si el tipo no está en la tabla).</summary>
        public float IntensityOf(StimulusType type)
        {
            foreach (var e in intensities) if (e.Type == type) return Mathf.Clamp(e.Intensity, 0f, MaxIntensity);
            return 0f;
        }

        /// <summary>Parte de la intensidad de unos restos según cómo se pisan.</summary>
        public float DebrisFactor(StimulusType step) => step switch
        {
            StimulusType.Run => 1f,
            StimulusType.Crouch => DebrisCrouchFactor,
            _ => DebrisWalkFactor,
        };

        public void SetIntensity(StimulusType type, float value)
        {
            for (int i = 0; i < intensities.Length; i++)
            {
                if (intensities[i].Type != type) continue;
                intensities[i].Intensity = value;
                return;
            }
            Array.Resize(ref intensities, intensities.Length + 1);
            intensities[^1] = new Entry { Type = type, Intensity = value };
        }
    }
}

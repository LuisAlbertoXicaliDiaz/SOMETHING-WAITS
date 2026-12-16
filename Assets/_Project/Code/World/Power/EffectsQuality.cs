using System;

namespace SomethingWaits.World
{
    /// <summary>
    /// Nivel de efectos de este equipo (0 bajos, 1 medios, 2 altos). Lo fija la interfaz de opciones;
    /// lo leen los efectos del mundo para aligerarse en equipos modestos. Solo presentación.
    /// </summary>
    public static class EffectsQuality
    {
        private static int level = 2;

        public static int Level
        {
            get => level;
            set
            {
                int clamped = Math.Clamp(value, 0, 2);
                if (clamped == level) return;
                level = clamped;
                Changed?.Invoke();
            }
        }

        public static event Action Changed;

        /// <summary>Lámparas del edificio que pueden calcular sombras a la vez en este nivel.</summary>
        public static int LampShadowBudget(int full) => level switch { 0 => Math.Min(full, 3), 1 => Math.Min(full, 5), _ => full };

        /// <summary>Parte de las motas de polvo que se emiten (1 = todas).</summary>
        public static float DustShare => level switch { 0 => 0.35f, 1 => 0.65f, _ => 1f };

        /// <summary>El polvo denso del haz de la linterna solo con efectos medios o altos.</summary>
        public static bool BeamDust => level >= 1;

        /// <summary>Sombras blandas en las lámparas solo con efectos altos: las duras cuestan menos.</summary>
        public static bool SoftLampShadows => level >= 2;
    }
}

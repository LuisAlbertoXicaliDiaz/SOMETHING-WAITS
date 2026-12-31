using System;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Cuándo volver a entrar en la voz tras perderla. Epic dice que se recupera sola, pero no siempre lo hace (partida del usuario del 2026-12-30:
    /// un equipo salió y en dos minutos no volvió): se le da un momento y después se insiste, cada vez con más calma, sin rendirse. Lógica pura.
    /// </summary>
    internal sealed class VoiceRecovery
    {
        /// <summary>Segundos: margen para Epic, primer reintento, el más espaciado, y lo que se espera una respuesta.</summary>
        public const double Grace = 4, First = 3, Most = 20, NoAnswer = 20;

        private double at = double.PositiveInfinity;
        private int failures;

        /// <summary>Se ha caído estando dentro.</summary>
        public void Lost(double now) { failures = 0; at = now + Grace; }

        /// <summary>Se ha pedido entrar: si nadie contesta, se vuelve a pedir.</summary>
        public void Asked(double now) => at = now + NoAnswer;

        public void Failed(double now) => at = now + Math.Min(Most, First * Math.Pow(2, Math.Min(failures++, 8)));

        /// <summary>Dentro, o sin remedio: no hay nada que reintentar.</summary>
        public void Settle() { failures = 0; at = double.PositiveInfinity; }

        /// <summary>Toca intentarlo. Una sola vez por aviso.</summary>
        public bool IsDue(double now)
        {
            if (now < at) return false;
            at = double.PositiveInfinity;
            return true;
        }
    }
}

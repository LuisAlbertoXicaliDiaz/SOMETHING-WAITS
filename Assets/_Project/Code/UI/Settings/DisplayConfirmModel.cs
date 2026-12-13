using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Estado de confirmación tras cambiar resolución o modo de pantalla:
    /// guarda el estado anterior y revierte automáticamente si pasan 15 segundos sin confirmar.
    /// Lógica pura, sin escena de Unity: testeable en EditMode.
    /// </summary>
    internal struct DisplayConfirmModel
    {
        public const float TimeoutSeconds = 15f;

        public bool IsPending { get; private set; }
        public float Remaining { get; private set; }
        public int PreviousWidth { get; private set; }
        public int PreviousHeight { get; private set; }
        public FullScreenMode PreviousMode { get; private set; }
        public int PreviousResolutionIndex { get; private set; }
        public int PreviousWindowIndex { get; private set; }

        /// <summary>Empieza una cuenta atrás de 15 s. Si ya había una pendiente, conserva el estado seguro original.</summary>
        public void Begin(int prevWidth, int prevHeight, FullScreenMode prevMode, int prevResIndex, int prevWindowIndex)
        {
            if (!IsPending)
            {
                PreviousWidth = prevWidth;
                PreviousHeight = prevHeight;
                PreviousMode = prevMode;
                PreviousResolutionIndex = prevResIndex;
                PreviousWindowIndex = prevWindowIndex;
            }
            IsPending = true;
            Remaining = TimeoutSeconds;
        }

        /// <summary>Avanza el contador. Devuelve true si agotó los 15 s y hay que revertir.</summary>
        public bool Tick(float dt)
        {
            if (!IsPending) return false;
            Remaining = Mathf.Max(0f, Remaining - Mathf.Max(0f, dt));
            if (Remaining > 0f) return false;
            IsPending = false;
            return true;
        }

        /// <summary>Acepta el cambio actual.</summary>
        public void Confirm()
        {
            IsPending = false;
            Remaining = 0f;
        }

        /// <summary>Cancela y pide revertir al estado anterior. Devuelve true si había cambio pendiente.</summary>
        public bool Cancel()
        {
            if (!IsPending) return false;
            IsPending = false;
            Remaining = 0f;
            return true;
        }

        public void Reset()
        {
            IsPending = false;
            Remaining = 0f;
        }
    }
}

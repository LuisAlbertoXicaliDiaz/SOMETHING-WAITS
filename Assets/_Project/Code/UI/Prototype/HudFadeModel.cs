using UnityEngine;

namespace SomethingWaits.UI
{
    /// <summary>
    /// Atenuación automática de los bloques secundarios del HUD (estamina, linterna, inventario):
    /// aparecen al cambiar o cuando hacen falta, y se atenúan suavemente en calma para no tapar la partida.
    /// Los avisos de peligro nunca se ocultan. Lógica pura, sin Unity scene, testeable en EditMode.
    /// </summary>
    internal struct HudAutoFade
    {
        public float Alpha { get; private set; }
        private float holdUntil;

        public void Reset(float initialAlpha = 0f)
        {
            Alpha = initialAlpha;
            holdUntil = float.NegativeInfinity;
        }

        public void Wake(float now, float holdSeconds)
        {
            if (now + holdSeconds > holdUntil) holdUntil = now + holdSeconds;
        }

        /// <param name="urgent">Peligro o alerta: nunca se atenúa (siempre 1).</param>
        /// <param name="restAlpha">Nivel en reposo (0 = oculto, p. ej. estamina; ~0.26 = tenue, p. ej. inventario/batería).</param>
        public float Tick(float now, float dt, bool urgent, float restAlpha, float fadeInSpeed = 7f, float fadeOutSpeed = 1.4f)
        {
            float target = urgent || now < holdUntil ? 1f : restAlpha;
            float speed = target > Alpha ? fadeInSpeed : fadeOutSpeed;
            Alpha = Mathf.MoveTowards(Alpha, target, Mathf.Max(0f, dt) * speed);
            return Alpha;
        }
    }
}

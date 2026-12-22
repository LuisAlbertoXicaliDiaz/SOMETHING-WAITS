using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Qué hace la criatura en la cinemática final.</summary>
    public enum EscapeAct : byte { Run, Reach, Slam, Watch }

    /// <summary>Copia visual de una criatura para la cinemática: se anima sola con su animador de siempre, sin cerebro ni red.</summary>
    public interface IEscapeFigure
    {
        /// <param name="look">Punto del mundo al que mira.</param>
        /// <param name="rightHand">Adónde lleva la mano derecha (mundo) y con qué fuerza (w, 0–1).</param>
        void Show(EscapeAct act, Vector3 look, Vector4 rightHand, Vector4 leftHand);
        /// <summary>Altura de los hombros ahora mismo, sobre el suelo de la figura.</summary>
        float ShoulderHeight { get; }
    }
}

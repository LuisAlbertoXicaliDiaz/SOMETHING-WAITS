using System.Collections;
using System.Reflection;
using SomethingWaits.Players;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Mantiene la vista del jugador fija mientras se mide: el ratón de quien tiene la ventana delante la movía y las
    /// mediciones de un día no se podían comparar con las del otro.
    /// </summary>
    [DefaultExecutionOrder(-30000)]
    internal sealed class PerfView : MonoBehaviour
    {
        private static readonly FieldInfo Pitch = typeof(PlayerMotor).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly object Level = 0f;
        private PlayerMotor motor;

        public float Yaw { get; set; }

        public static PerfView On(GameObject player)
        {
            var view = player.AddComponent<PerfView>();
            view.motor = player.GetComponent<PlayerMotor>();
            return view;
        }

        private void Update()
        {
            Pitch.SetValue(motor, Level);
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
        }

        /// <summary>La preparación de carga trabaja unos segundos: midiendo encima, ensucia los tiempos.</summary>
        public static IEnumerator WaitForWarmup(float atMost = 60f)
        {
            for (float left = atMost; LoadWarmup.Busy && left > 0f; left -= Time.unscaledDeltaTime) yield return null;
        }
    }
}

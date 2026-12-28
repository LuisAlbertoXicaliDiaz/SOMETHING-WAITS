using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Los volantes de las bombas de achique: giran según baja el agua y se paran al vaciarse. Solo se ve; el giro sale del nivel
    /// que ya replica <see cref="BilgePumpPanel"/>, así que todos lo ven igual, también quien entra tarde.
    /// </summary>
    public sealed class PumpWheels : MonoBehaviour
    {
        [SerializeField] private BilgePumpPanel panel;
        [Tooltip("Cada uno gira sobre su eje Z local.")]
        [SerializeField] private Transform[] wheels = System.Array.Empty<Transform>();
        [Tooltip("Vueltas desde el sótano lleno hasta vacío.")]
        [SerializeField] private float turns = 10f;

        private Quaternion[] rest;
        private float shown = -1f;

        private void Awake()
        {
            rest = new Quaternion[wheels.Length];
            for (int i = 0; i < wheels.Length; i++) rest[i] = wheels[i].localRotation;
        }

        private void Update()
        {
            if (panel == null || !panel.IsSpawned) return;
            float target = (1f - panel.WaterLevel01) * turns * 360f;
            if (Mathf.Approximately(shown, target)) return;
            // El nivel llega a saltos por la red: se alcanza con suavidad. Al entrar, directo a su sitio.
            shown = shown < 0f || Mathf.Abs(target - shown) < 0.05f ? target : Mathf.Lerp(shown, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            var turn = Quaternion.AngleAxis(shown, Vector3.forward);
            for (int i = 0; i < wheels.Length; i++) wheels[i].localRotation = rest[i] * turn;
        }
    }
}

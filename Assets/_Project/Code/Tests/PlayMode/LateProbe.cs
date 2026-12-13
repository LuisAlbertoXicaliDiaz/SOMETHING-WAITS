using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Dónde queda la cámara al final del fotograma, que es lo que se dibuja (en batch no hay WaitForEndOfFrame).</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class LateProbe : MonoBehaviour
    {
        public Vector3 CameraAt { get; private set; }
        public Quaternion CameraTurn { get; private set; } = Quaternion.identity;
        /// <summary>Lo máximo que ha girado la imagen de un fotograma a otro, en grados.</summary>
        public float WorstTurn { get; set; }
        private void LateUpdate()
        {
            var view = GetComponent<PlayerCameraRig>().PlayerCamera.transform;
            WorstTurn = Mathf.Max(WorstTurn, Quaternion.Angle(CameraTurn, view.rotation));
            CameraAt = view.position;
            CameraTurn = view.rotation;
        }
    }
}

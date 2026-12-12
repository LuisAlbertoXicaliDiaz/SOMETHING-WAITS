using SomethingWaits.Players;
using UnityEngine;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>Dónde queda la cámara al final del fotograma, que es lo que se dibuja (en batch no hay WaitForEndOfFrame).</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class LateProbe : MonoBehaviour
    {
        public Vector3 CameraAt { get; private set; }
        private void LateUpdate() => CameraAt = GetComponent<PlayerCameraRig>().PlayerCamera.transform.position;
    }
}

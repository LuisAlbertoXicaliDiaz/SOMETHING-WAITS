using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Mantiene el polvo en suspensión alrededor de la cámara activa. Solo estética, en cada equipo.</summary>
    public sealed class AirDust : MonoBehaviour
    {
        private readonly Camera[] cameras = new Camera[8];

        private void LateUpdate()
        {
            int n = Camera.allCamerasCount <= cameras.Length ? Camera.GetAllCameras(cameras) : 0;
            for (int i = 0; i < n; i++)
            {
                if (cameras[i].targetTexture != null && n > 1) continue;
                transform.position = cameras[i].transform.position + cameras[i].transform.forward * 2f;
                return;
            }
        }
    }
}

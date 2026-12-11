using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Separa lo local de lo remoto: solo el propietario tiene cámara, AudioListener y entrada activos.
    /// </summary>
    public sealed class PlayerCameraRig : NetworkBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private AudioListener audioListener;
        [SerializeField] private PlayerInputReader input;
        [Tooltip("Renderers que el jugador local no debe ver de sí mismo (cuerpo provisional).")]
        [SerializeField] private Renderer[] hideForOwner;

        public Camera PlayerCamera => playerCamera;

        public override void OnNetworkSpawn()
        {
            bool local = IsOwner;
            if (playerCamera != null) playerCamera.enabled = local;
            if (audioListener != null) audioListener.enabled = local;
            if (input != null) input.enabled = local;

            if (hideForOwner != null)
            {
                foreach (var r in hideForOwner)
                {
                    if (r != null) r.shadowCastingMode = local
                        ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                        : UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }

            if (local)
            {
                OverviewCamera.SetVisible(false);
                SetCursorLocked(true);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner) return;
            SetCursorLocked(false);
            OverviewCamera.SetVisible(true);
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

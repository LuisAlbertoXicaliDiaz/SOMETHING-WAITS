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
        [Tooltip("Renderers que el jugador local no debe ver de sí mismo (cuerpo). Tampoco proyectan sombra: taparían su propia linterna.")]
        [SerializeField] private Renderer[] hideForOwner;

        public Camera PlayerCamera => playerCamera;
        private float appliedFov;

        private void Update()
        {
            // Solo al cambiar la preferencia: otros efectos pueden mover el campo de visión un instante.
            if (!IsSpawned || !IsOwner || Mathf.Approximately(appliedFov, PlayerPreferences.FieldOfView)) return;
            appliedFov = PlayerPreferences.FieldOfView;
            playerCamera.fieldOfView = appliedFov;
        }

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
                    if (r != null) r.enabled = !local;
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

        /// <summary>Tras morir, la cámara se va y el cuerpo se queda: el propietario también tiene que verlo.</summary>
        public void ShowOwnBody()
        {
            foreach (var r in hideForOwner) if (r != null) r.enabled = true;
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Cierre de la compuerta sumergida de la Cisterna (usuario, 2026-12-24): el peso del agua la mantiene cerrada.
    /// Cuando las bombas dejan el sótano seco, el host suelta el cerrojo y ya se abre a mano. No pide llave ni herramienta.
    /// </summary>
    [RequireComponent(typeof(NetworkContainer))]
    public sealed class DrainHatch : MonoBehaviour, ILockPromptProvider
    {
        [SerializeField] private BilgePumpPanel pump;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Transform wheel;

        private NetworkContainer hatch;
        private bool known, wasLocked;
        private float turned;

        private void Awake() => hatch = GetComponent<NetworkContainer>();

        public string GetLockedPrompt() => pump != null && pump.IsDraining
            ? "Compuerta cerrada por el agua: ya está bajando"
            : "Compuerta cerrada por el agua: hay que vaciar el sótano";

        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => "El agua la aprieta. Vacía el sótano con las bombas de achique";

        private void Update()
        {
            if (!hatch.IsSpawned || pump == null || !pump.IsSpawned) return;
            if (hatch.IsServer && hatch.IsLocked && pump.IsDry) hatch.ServerSetLocked(false);
            bool locked = hatch.IsLocked;
            if (known && wasLocked && !locked && audioSource != null) audioSource.PlayOneShot(SoundFiles.Get("compuerta_suelta"));
            if (!known && !locked) turned = 1f; // quien entra después la ve ya suelta
            known = true;
            wasLocked = locked;
            if (locked || turned >= 1f || wheel == null) return;
            turned = Mathf.MoveTowards(turned, 1f, Time.deltaTime / 1.6f);
            wheel.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, 1f, turned) * 300f, 0f);
        }
    }
}

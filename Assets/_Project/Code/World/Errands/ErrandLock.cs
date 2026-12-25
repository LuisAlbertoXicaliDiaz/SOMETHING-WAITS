using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Cierre del mueble que guarda la recompensa de un encargo: ni llave ni herramienta, solo acabarlo.</summary>
    [RequireComponent(typeof(NetworkContainer))]
    public sealed class ErrandLock : MonoBehaviour, ILockPromptProvider
    {
        [SerializeField] private NetworkErrand errand;
        [SerializeField] private string noun = "Arcón";

        public string GetLockedPrompt() => $"{noun} cerrado: {Pending()}";
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => $"Se abre al completar «{(errand != null ? errand.Title : string.Empty)}»";

        private string Pending() => errand == null ? string.Empty : $"«{errand.Title}», {errand.Done} de {errand.Total}";
    }
}

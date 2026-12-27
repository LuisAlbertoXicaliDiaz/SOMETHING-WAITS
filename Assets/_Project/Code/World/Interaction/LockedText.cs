using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>Texto fijo de algo cerrado que se abre desde otro sitio (la reja de la celda, con su candado).</summary>
    public sealed class LockedText : MonoBehaviour, ILockPromptProvider
    {
        [SerializeField] private string text = "";
        public string GetLockedPrompt() => text;
        public string DescribeMissingForClient(NetworkInteractable target, ulong clientId) => text;
    }
}

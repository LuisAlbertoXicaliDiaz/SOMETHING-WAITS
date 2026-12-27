using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>Un solo reloj para todos los contornos. Lo crea <see cref="ItemOutline"/> cuando hace falta.</summary>
    internal sealed class ItemOutlineDriver : MonoBehaviour
    {
        private const float Interval = 0.1f;
        private float next;

        private void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Interval;
            ItemOutline.Refresh();
        }
    }
}

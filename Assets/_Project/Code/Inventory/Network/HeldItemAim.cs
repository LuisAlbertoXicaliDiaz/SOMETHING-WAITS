using UnityEngine;

namespace SomethingWaits.Inventory
{
    /// <summary>Coloca el arma apuntada después de que HandRig (orden 50) balancee la mano.</summary>
    [DefaultExecutionOrder(60)]
    [DisallowMultipleComponent]
    public sealed class HeldItemAim : MonoBehaviour
    {
        private HeldItemVisuals held;

        private void Awake() => held = GetComponent<HeldItemVisuals>();

        private void LateUpdate()
        {
            if (held != null) held.AlignSight();
        }
    }
}

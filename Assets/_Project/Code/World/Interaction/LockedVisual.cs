using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Muestra u oculta piezas según la cerradura de su dueño (D-20): la cadena desaparece al cortarla,
    /// el piloto del lector se apaga al abrirlo. Solo presentación, en cada equipo, a partir del estado replicado.
    /// </summary>
    public sealed class LockedVisual : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour owner;
        [Tooltip("Visibles mientras está cerrado con llave.")]
        [SerializeField] private GameObject[] whileLocked = System.Array.Empty<GameObject>();
        [Tooltip("Visibles cuando ya está abierto.")]
        [SerializeField] private GameObject[] whileUnlocked = System.Array.Empty<GameObject>();

        private ILockable target;
        private int shown = -1;

        private void Awake() => target = owner as ILockable;

        private void LateUpdate()
        {
            if (target == null) return;
            int now = target.IsLocked ? 1 : 0;
            if (now == shown) return;
            shown = now;
            foreach (var g in whileLocked) if (g != null) g.SetActive(now == 1);
            foreach (var g in whileUnlocked) if (g != null) g.SetActive(now == 0);
        }
    }
}

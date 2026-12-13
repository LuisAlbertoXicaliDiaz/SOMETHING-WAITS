using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Inventory
{
    /// <summary>
    /// Enseña en la mano izquierda el objeto del hueco elegido, en el equipo del propietario y en los demás.
    /// Solo dibuja lo que dice el inventario replicado: nunca hay más de un objeto visible y cambiar de hueco no toca el contenido.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    [DefaultExecutionOrder(40)] // antes que HandRig
    public sealed class HeldItemVisuals : MonoBehaviour, IHeldItem
    {
        [Tooltip("Palma de la mano izquierda: los modelos se colocan aquí.")]
        [SerializeField] private Transform palm;
        [SerializeField] private Transform grip;
        [SerializeField] private GameObject firstPersonArm;
        [Tooltip("Luz mínima para que el propietario distinga a oscuras lo que lleva.")]
        [SerializeField] private Light fill;

        private readonly Dictionary<int, GameObject> models = new();
        private PlayerInventory inventory;
        private IVitals vitals;
        private int shown = InventoryModel.Empty;

        /// <summary>Id del objeto que se ve en la mano izquierda (0 = ninguno).</summary>
        public int ShownId => shown;
        public bool ShowsItem => shown != InventoryModel.Empty;
        public Transform ItemGrip => grip;
        public bool EquipmentSelected => Selected() is { Kind: ItemKind.Flashlight };

        /// <summary>Modelos activos a la vez (pruebas: como mucho uno).</summary>
        public int ActiveModels
        {
            get
            {
                int n = 0;
                foreach (var m in models.Values) if (m != null && m.activeSelf) n++;
                return n;
            }
        }

        private ItemDefinition Selected() => inventory.Catalog != null ? inventory.Catalog.Get(inventory.HeldItemId) : null;

        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            vitals = GetComponent<IVitals>();
            firstPersonArm.SetActive(false);
            fill.enabled = false;
        }

        private void LateUpdate()
        {
            var item = inventory.IsSpawned && !(vitals != null && vitals.IsDowned) ? Selected() : null;
            int wanted = item != null && item.Kind != ItemKind.Flashlight ? item.Id : InventoryModel.Empty;
            if (wanted != shown)
            {
                if (models.TryGetValue(shown, out var old) && old != null) old.SetActive(false);
                shown = wanted;
                if (wanted != InventoryModel.Empty) ModelOf(item).SetActive(true);
            }
            bool arm = ShowsItem && inventory.IsOwner;
            if (firstPersonArm.activeSelf != arm) firstPersonArm.SetActive(arm);
            fill.enabled = arm;
        }

        private GameObject ModelOf(ItemDefinition item)
        {
            if (models.TryGetValue(item.Id, out var made) && made != null) return made;
            GameObject go;
            if (item.Model != null) go = Instantiate(item.Model, palm, false);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(palm, false);
            }
            go.name = "EnMano_" + item.DisplayName;
            go.transform.localPosition = item.HeldPosition;
            go.transform.localRotation = Quaternion.Euler(item.HeldEuler);
            go.transform.localScale = item.Model != null ? Vector3.one * item.HeldScale : Vector3.one * 0.08f;
            // Es un dibujo: no choca, no proyecta sombra y no se puede apuntar a él.
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) { c.enabled = false; Destroy(c); }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return models[item.Id] = go;
        }
    }
}

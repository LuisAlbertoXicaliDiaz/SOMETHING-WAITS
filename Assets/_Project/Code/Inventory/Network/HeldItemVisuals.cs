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
        [Tooltip("Cámara del propietario: al apuntar, la mira del arma se pone en su centro.")]
        [SerializeField] private Camera view;

        private readonly Dictionary<int, GameObject> models = new();
        private PlayerInventory inventory;
        private IVitals vitals;
        private int shown = InventoryModel.Empty;
        private Vector3 palmRest;
        private Quaternion palmTurn;
        private float drawn, used = 9f;
        private const float DrawSeconds = 0.22f, UseSeconds = 0.45f;
        /// <summary>Apuntar: tiempo en llevar el arma al centro, distancia de la mira al ojo (m) y cuánto se cierra la vista.</summary>
        private const float AimSeconds = 0.16f, AimDistance = 0.26f, AimZoom = 0.82f;
        private float aim, baseFov;
        private bool zoomed;

        /// <summary>Pruebas: apunta sin pulsar nada.</summary>
        public bool AimForTests { get; set; }
        /// <summary>0 = a la cadera, 1 = con la mira en el centro de la vista (solo el propietario).</summary>
        public float AimAmount => aim;
        /// <summary>Al usar algo la mano se adelanta esto (m). Cabe en el margen que HandRig guarda ante las paredes.</summary>
        private static readonly Vector3 UseReach = new(0.02f, 0.015f, 0.055f);

        /// <summary>Haciendo el gesto de usar (pruebas).</summary>
        public bool IsUsing => used < UseSeconds;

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
            palmRest = palm.localPosition;
            palmTurn = palm.localRotation;
            gameObject.AddComponent<HeldItemAim>();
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
                drawn = 0f;
                used = 9f;
            }
            Pose(item);
            bool aiming = item != null && item.CanAim && inventory.IsOwner && view != null && (AimForTests || ControlInput.Held("Aim"));
            aim = Mathf.MoveTowards(aim, aiming ? 1f : 0f, Time.deltaTime / AimSeconds);
            Zoom();
            bool arm = ShowsItem && inventory.IsOwner;
            if (firstPersonArm.activeSelf != arm) firstPersonArm.SetActive(arm);
            fill.enabled = arm;
        }

        private void OnDisable()
        {
            if (zoomed && view != null) view.fieldOfView = baseFov;
            zoomed = false;
            aim = 0f;
        }

        private void Zoom()
        {
            if (view == null) return;
            if (aim > 0f && !zoomed)
            {
                baseFov = view.fieldOfView;
                zoomed = true;
            }
            if (!zoomed) return;
            view.fieldOfView = baseFov * Mathf.Lerp(1f, AimZoom, Mathf.SmoothStep(0f, 1f, aim));
            if (aim <= 0f)
            {
                view.fieldOfView = baseFov;
                zoomed = false;
            }
        }

        /// <summary>
        /// Después de HandRig, que balancea la mano (lo llama <see cref="HeldItemAim"/>): gira y mueve la mano para que la mira
        /// quede en el centro de la vista, que es por donde sale el dardo. La próxima pose la vuelve a calcular desde cero.
        /// </summary>
        internal void AlignSight()
        {
            var cam = view;
            if (cam == null || aim <= 0f || !models.TryGetValue(shown, out var go) || go == null || !go.activeSelf) return;
            var item = Selected();
            if (item == null || !item.CanAim) return;
            float s = Mathf.SmoothStep(0f, 1f, aim);
            var model = go.transform;
            var eye = cam.transform;
            Quaternion now = Quaternion.LookRotation(model.TransformDirection(item.SightForward), model.TransformDirection(item.SightUp));
            Quaternion wanted = Quaternion.LookRotation(eye.forward, eye.up);
            palm.rotation = Quaternion.Slerp(Quaternion.identity, wanted * Quaternion.Inverse(now), s) * palm.rotation;
            Vector3 sight = model.TransformPoint(item.SightPoint);
            palm.position += (eye.position + eye.forward * AimDistance - sight) * s;
        }

        public void PlayUse()
        {
            if (ShowsItem && !IsUsing) used = 0f;
        }

        /// <summary>Mueve la mano entera, no el objeto dentro de ella: guante, brazo y objeto van siempre juntos.</summary>
        private void Pose(ItemDefinition item)
        {
            drawn = Mathf.MoveTowards(drawn, 1f, Time.deltaTime / DrawSeconds);
            used += Time.deltaTime;
            if (shown == InventoryModel.Empty)
            {
                palm.SetLocalPositionAndRotation(palmRest, palmTurn);
                return;
            }
            float away = 1f - Mathf.SmoothStep(0f, 1f, drawn), t = used / UseSeconds;
            float use = t < 1f ? Mathf.SmoothStep(0f, 1f, t / 0.3f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f)) : 0f;
            palm.localPosition = palmRest + item.HandPosition + UseReach * use + new Vector3(0f, -0.16f, -0.04f) * away;
            palm.localRotation = palmTurn * Quaternion.Euler(item.HandEuler) * Quaternion.Euler(item.UseEuler * use + new Vector3(22f, 0f, 0f) * away);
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

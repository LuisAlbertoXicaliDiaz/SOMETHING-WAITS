using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Espejo de cuerpo entero de la sala de aparición: el jugador local se ve con el personaje elegido. Solo presentación, nada va por la red.
    /// La cámara está siempre apagada y se dibuja a mano, solo con el jugador delante y cerca: otros sistemas buscan la cámara
    /// activa y no deben encontrar esta. El cuerpo propio (oculto para su dueño) se enciende únicamente durante ese dibujo.
    /// </summary>
    [DefaultExecutionOrder(200)] // después del animador (100) y del esqueleto (110)
    public sealed class FullBodyMirror : MonoBehaviour
    {
        [Tooltip("Ancho y alto del cristal en metros. Mira hacia +Z.")]
        [SerializeField] private Vector2 size = new Vector2(1.2f, 2.1f);
        [Tooltip("Cristal: material sin luz.")]
        [SerializeField] private Material glass;
        [SerializeField] private float distance = 7f;

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Dark = new Color(0.015f, 0.018f, 0.02f), Tint = new Color(0.86f, 0.90f, 0.90f);

        private Camera cam;
        private Renderer pane;
        private Mesh mesh;
        private Material material;
        private RenderTexture target;
        private PlayerCameraRig rig;

        private void Awake()
        {
            // El espejo se ve desde delante pero la imagen se toma desde detrás: por eso U crece hacia +X.
            float w = size.x * 0.5f, h = size.y * 0.5f;
            mesh = new Mesh { name = "Cristal", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[] { new Vector3(-w, -h), new Vector3(w, -h), new Vector3(w, h), new Vector3(-w, h) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();

            material = new Material(glass) { hideFlags = HideFlags.DontSave };
            material.SetColor(BaseColor, Dark);
            var go = new GameObject("Cristal");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            pane = go.AddComponent<MeshRenderer>();
            pane.sharedMaterial = material;
            pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var eye = new GameObject("Reflejo");
            eye.transform.SetParent(transform, false);
            cam = eye.AddComponent<Camera>();
            cam.enabled = false;
            cam.useOcclusionCulling = false; // mira desde detrás de la pared: la oclusión estática taparía toda la sala
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
        }

        private void OnDestroy()
        {
            if (target != null) { cam.targetTexture = null; target.Release(); Destroy(target); }
            Destroy(material);
            Destroy(mesh);
        }

        private void LateUpdate()
        {
            var viewer = Viewer();
            float light = 0f;
            Vector3 eye = default;
            if (viewer != null)
            {
                eye = transform.InverseTransformPoint(viewer.transform.position);
                if (eye.z > 0.12f && eye.z < distance) light = Mathf.Clamp01((distance - eye.magnitude) / 1.5f);
            }
            material.SetColor(BaseColor, Color.Lerp(Dark, Tint, light));
            if (light <= 0f || !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(viewer), pane.bounds)) return;
            if (EffectsQuality.Level == 0 && (Time.frameCount & 1) == 1) return; // efectos bajos: la mitad de las veces
            Draw(eye);
        }

        private Camera Viewer()
        {
            var net = NetworkManager.Singleton;
            var player = net != null && net.IsListening ? net.LocalClient?.PlayerObject : null;
            if (player == null) { rig = null; return null; }
            if (rig == null || rig.gameObject != player.gameObject)
            {
                rig = player.GetComponent<PlayerCameraRig>();
            }
            return rig != null && rig.PlayerCamera != null && rig.PlayerCamera.isActiveAndEnabled ? rig.PlayerCamera : null;
        }

        /// <summary>Desde el ojo reflejado, con el marco del espejo como ventana: es exactamente lo que devuelve un espejo plano.</summary>
        private void Draw(Vector3 eye)
        {
            int tall = EffectsQuality.Level switch { 0 => 512, 1 => 768, _ => 1080 };
            if (target == null || target.height != tall)
            {
                if (target != null) { cam.targetTexture = null; target.Release(); Destroy(target); }
                target = new RenderTexture(Mathf.RoundToInt(tall * size.x / size.y), tall, 24, RenderTextureFormat.DefaultHDR) { name = "Espejo", antiAliasing = 2 };
                cam.targetTexture = target;
                material.SetTexture(BaseMap, target);
            }
            float gap = eye.z + 0.02f, far = 14f, w = size.x * 0.5f, h = size.y * 0.5f, k = gap / eye.z; // el plano cercano deja fuera el propio cristal
            cam.transform.localPosition = new Vector3(eye.x, eye.y, -eye.z);
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = gap;
            cam.farClipPlane = gap + far;
            cam.projectionMatrix = Matrix4x4.Frustum((-w - eye.x) * k, (w - eye.x) * k, (-h - eye.y) * k, (h - eye.y) * k, gap, gap + far);

            var own = rig.GetComponentsInChildren<Renderer>(false);
            var was = new bool[own.Length];
            for (int i = 0; i < own.Length; i++)
            {
                was[i] = own[i].enabled;
                if (own[i] is SkinnedMeshRenderer && own[i].GetComponentInParent<CharacterSkeleton>() != null) own[i].enabled = true;
                else if (own[i].name.StartsWith("FirstPersonArm", System.StringComparison.Ordinal)) own[i].enabled = false;
            }
            try { cam.Render(); }
            finally { for (int i = 0; i < own.Length; i++) if (own[i] != null) own[i].enabled = was[i]; }
        }
    }
}

using System.Collections.Generic;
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
        private MaterialPropertyBlock apart;
        private RenderTexture target;
        private PlayerCameraRig rig;
        private HandRig hands;
        private PlayerFlashlight torch;
        private Light returned, lamp;
        private float lampFull;
        private readonly List<Renderer> own = new(); // reutilizadas: se dibuja muchas veces por segundo
        private readonly List<bool> was = new();
        private readonly Plane[] planes = new Plane[6];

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
            apart = new MaterialPropertyBlock();
            apart.SetFloat("_VistoEnElEspejo", 1f);

            var eye = new GameObject("Reflejo");
            eye.transform.SetParent(transform, false);
            cam = eye.AddComponent<Camera>();
            cam.enabled = false;
            cam.useOcclusionCulling = false; // mira desde detrás de la pared: la oclusión estática taparía toda la sala
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            lamp = GetComponentInChildren<Light>(true); // la que ilumina a quien se mira
            if (lamp != null) lampFull = lamp.intensity;

            // Un espejo devuelve la luz de la linterna a quien la lleva; sin esto la cara queda a oscuras y solo brillan los bordes.
            var bounce = new GameObject("Luz devuelta");
            bounce.transform.SetParent(transform, false);
            returned = bounce.AddComponent<Light>();
            returned.type = LightType.Point;
            returned.range = 6f;
            returned.shadows = LightShadows.None;
            returned.enabled = false;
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
            if (lamp != null)
            {
                // Con la lámpara fija, a medio palmo quemaba la cara y los brazos: baja al acercarse y la claridad no cambia.
                float close = viewer != null ? Vector3.Distance(viewer.transform.position, lamp.transform.position) / LampDistance : 1f;
                lamp.intensity = lampFull * Mathf.Clamp(close * close, 0.03f, 1f);
            }
            if (light <= 0f || !InView(viewer)) return;
            if (EffectsQuality.Level == 0 && (Time.frameCount & 1) == 1) return; // efectos bajos: la mitad de las veces
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return; // sin tarjeta gráfica (pruebas en lote), dibujar cierra Unity
            Draw(eye);
        }

        private bool InView(Camera viewer)
        {
            GeometryUtility.CalculateFrustumPlanes(viewer, planes);
            return GeometryUtility.TestPlanesAABB(planes, pane.bounds);
        }

        private Camera Viewer()
        {
            var net = NetworkManager.Singleton;
            var player = net != null && net.IsListening ? net.LocalClient?.PlayerObject : null;
            if (player == null) { rig = null; return null; }
            if (rig == null || rig.gameObject != player.gameObject)
            {
                rig = player.GetComponent<PlayerCameraRig>();
                hands = player.GetComponent<HandRig>();
                torch = player.GetComponent<PlayerFlashlight>();
            }
            return rig != null && rig.PlayerCamera != null && rig.PlayerCamera.isActiveAndEnabled ? rig.PlayerCamera : null;
        }

        /// <summary>La linterna que da en el cristal vuelve, suave y sin sombras, desde su propio reflejo. Solo durante este dibujo.</summary>
        private void LightTheViewer(Vector3 eye)
        {
            var beam = torch != null ? torch.Beam : null;
            if (beam == null || !beam.enabled) return;
            float facing = Mathf.InverseLerp(0.35f, 0.9f, Vector3.Dot(beam.transform.forward, -transform.forward));
            if (facing <= 0f) return;
            returned.transform.localPosition = new Vector3(eye.x + 0.2f, eye.y + 0.12f, -eye.z); // donde se ve la linterna reflejada
            returned.color = Color.Lerp(beam.color, Color.white, 0.4f);
            float away = Vector3.Distance(returned.transform.localPosition, eye);
            returned.intensity = ReturnedLight * facing * away * away; // la misma claridad en la cara, se acerque lo que se acerque
            returned.enabled = true;
        }

        private const float ReturnedLight = 0.55f, LampDistance = 1.9f;

        /// <summary>Desde el ojo reflejado, con el marco del espejo como ventana: es exactamente lo que devuelve un espejo plano.</summary>
        private void Draw(Vector3 eye)
        {
            int tall = EffectsQuality.Level switch { 0 => 512, 1 => 768, _ => 1080 };
            if (target == null || target.height != tall)
            {
                if (target != null) { cam.targetTexture = null; target.Release(); Destroy(target); }
                target = new RenderTexture(Mathf.RoundToInt(tall * size.x / size.y), tall, 24, RenderTextureFormat.DefaultHDR) { name = "Espejo", antiAliasing = EffectsQuality.Level == 0 ? 2 : 4 };
                cam.targetTexture = target;
                material.SetTexture(BaseMap, target);
            }
            float gap = eye.z + 0.02f, far = 14f, w = size.x * 0.5f, h = size.y * 0.5f, k = gap / eye.z; // el plano cercano deja fuera el propio cristal
            cam.transform.localPosition = new Vector3(eye.x, eye.y, -eye.z);
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = gap;
            cam.farClipPlane = gap + far;
            cam.projectionMatrix = Matrix4x4.Frustum((-w - eye.x) * k, (w - eye.x) * k, (-h - eye.y) * k, (h - eye.y) * k, gap, gap + far);

            rig.GetComponentsInChildren(false, own);
            was.Clear();
            for (int i = 0; i < own.Count; i++)
            {
                was.Add(own[i].enabled);
                // Unity guarda la posición de las mallas rígidas una vez por fotograma, después de este dibujo: sin esto el espejo
                // enseñaría el brazo y la linterna de primera persona donde los ve su dueño, y no en las manos del cuerpo.
                // Una malla con propiedades propias queda fuera de esa copia (GPU Resident Drawer).
                if (own[i] is MeshRenderer && !own[i].HasPropertyBlock()) own[i].SetPropertyBlock(apart);
                if (own[i] is SkinnedMeshRenderer && own[i].GetComponentInParent<CharacterSkeleton>() != null) own[i].enabled = true;
                else if (own[i].name.StartsWith("FirstPersonArm", System.StringComparison.Ordinal)) own[i].enabled = false;
            }
            // La linterna y lo que se lleve van en las manos del cuerpo, no flotando delante de los ojos.
            bool outside = hands != null && hands.IsOutside; // en la cinemática ya van ahí
            if (hands != null) hands.ShowOutside(true);
            LightTheViewer(eye);
            try { cam.Render(); }
            finally
            {
                returned.enabled = false;
                if (hands != null) hands.ShowOutside(outside);
                for (int i = 0; i < own.Count; i++) if (own[i] != null) own[i].enabled = was[i];
            }
        }
    }
}

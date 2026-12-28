using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// El resplandor de los ojos y, a oscuras, el de la sonrisa. De lejos cada ojo mide dos píxeles; este halo crece con la distancia para que los dos puntos rojos se vean siempre.
    /// De cerca se apaga y queda el ojo de verdad. No alumbra nada, y una pared o una puerta lo tapan.
    /// </summary>
    public sealed class HoundEyeShine : MonoBehaviour
    {
        /// <summary>Tamaño por metro de distancia, y desde dónde hasta dónde aparece.</summary>
        private const float PerMetre = 0.036f, Smallest = 0.06f, GoneAt = 1.2f, FullAt = 4f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private HoundAnimator animator;
        [SerializeField] private Renderer[] halos;
        [SerializeField] private Transform[] eyes;
        [SerializeField, ColorUsage(false, true)] private Color glow = new(4f, 0f, 0f);

        [SerializeField] private Renderer grin;
        [SerializeField] private Transform jaw;

        /// <summary>La sonrisa, por metro de distancia: ancho y cuánto cae por debajo de los ojos. De cerca se ven sus dientes de verdad.</summary>
        private const float GrinWide = 0.14f, GrinBelow = 0.040f, GrinGlow = 0.5f, SwapAt = 2.2f, SwapOver = 0.35f;

        private MaterialPropertyBlock block;

        /// <summary>Cuánto se ve cada sonrisa a esta distancia. Nunca las dos a la vez: se verían dos bocas.</summary>
        public static (float teeth, float drawn) Smiles(float away) => (Mathf.InverseLerp(SwapAt, SwapAt - SwapOver, away), Mathf.InverseLerp(SwapAt, SwapAt + SwapOver, away));

        /// <summary>
        /// El bloque va puesto desde el principio: así el dibujado por GPU (GPU Resident Drawer) no se queda con los halos.
        /// Si se los queda antes de recibir color, no se ven.
        /// </summary>
        private void Awake()
        {
            block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, Color.clear);
            foreach (var halo in halos) halo.SetPropertyBlock(block);
            grin.SetPropertyBlock(block);
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += Face;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= Face;

        private void Face(ScriptableRenderContext context, Camera view)
        {
            Vector3 from = view.transform.position, middle = (eyes[0].position + eyes[1].position) * 0.5f;
            for (int i = 0; i < halos.Length; i++)
            {
                Vector3 to = from - eyes[i].position;
                float distance = to.magnitude;
                // Visto desde atrás no brilla: los ojos miran hacia delante.
                float facing = Mathf.InverseLerp(0.05f, 0.45f, Vector3.Dot(to / Mathf.Max(distance, 0.01f), animator.Head.forward));
                float strength = animator.EyeOpenness * facing * Mathf.InverseLerp(GoneAt, FullAt, distance);
                block.SetColor(BaseColor, glow * strength);
                halos[i].SetPropertyBlock(block);
                float size = Mathf.Max(Smallest, distance * PerMetre);
                // Al crecer se juntarían en una sola mancha: se apartan lo justo para seguir siendo dos ojos.
                Vector3 side = Vector3.ProjectOnPlane(eyes[i].position - middle, to);
                Vector3 at = eyes[i].position + side.normalized * Mathf.Max(0f, size * 0.42f - side.magnitude);
                var t = halos[i].transform;
                t.SetPositionAndRotation(at + to.normalized * 0.05f, view.transform.rotation);
                t.localScale = Vector3.one * size;
            }

            Vector3 way = from - middle;
            float away = way.magnitude, front = Mathf.InverseLerp(0.2f, 0.6f, Vector3.Dot(way / Mathf.Max(away, 0.01f), animator.Head.forward));
            var (teeth, drawn) = Smiles(away);
            animator.GlowTeeth(teeth);
            block.SetColor(BaseColor, glow * (GrinGlow * animator.SmileGlow * animator.EyeOpenness * front * drawn));
            grin.SetPropertyBlock(block);
            // Al ladrar se le abre: el dibujo se estira con la mandíbula.
            float open = 1f + Quaternion.Angle(Quaternion.identity, jaw.localRotation) / 45f, wide = away * GrinWide, tall = wide * 0.5f * open;
            // Delante del hocico, para que no lo corte.
            grin.transform.SetPositionAndRotation(middle + way.normalized * Mathf.Min(0.3f, away * 0.2f) - view.transform.up * (away * GrinBelow + (tall - wide * 0.5f) * 0.5f), view.transform.rotation);
            grin.transform.localScale = new Vector3(wide, tall, 1f);
        }
    }
}

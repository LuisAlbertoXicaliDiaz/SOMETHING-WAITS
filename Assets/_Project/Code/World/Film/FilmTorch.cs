using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.World
{
    /// <summary>La linterna de un jugador, desmontada para copiarla: todo respecto al punto de la palma por donde cruza, con +Z hacia la luz.</summary>
    public struct FilmTorchParts
    {
        public Transform Model, Glow;
        public Pose ModelAt, GlowAt;
    }

    /// <summary>Copia de la linterna del jugador en la mano de un personaje de la cinemática, con su propia luz.</summary>
    public sealed class FilmTorch
    {
        private static readonly int Strength = Shader.PropertyToID("_Strength");
        private const float Full = 15f;

        private readonly Transform root;
        private readonly Light light;
        private readonly Renderer beam, halo;
        private readonly Vector3 haloSize;
        private readonly MaterialPropertyBlock block = new();

        public FilmTorch(in FilmTorchParts from, Transform parent, bool shadows)
        {
            root = new GameObject("Linterna_Cine").transform;
            root.SetParent(parent, false);
            Copy(from.Model, from.ModelAt, "Cuerpo");
            if (from.Glow != null)
            {
                var glow = Copy(from.Glow, from.GlowAt, "Brillo");
                foreach (var r in glow.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    string n = r.name.ToLowerInvariant();
                    if (n.Contains("beam") || n.Contains("haz")) beam = r;
                    else if (n.Contains("halo")) halo = r;
                }
                if (halo != null) haloSize = halo.transform.localScale;
            }
            light = new GameObject("Luz").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = from.GlowAt.position + Vector3.forward * 0.03f;
            light.type = LightType.Spot;
            light.color = new Color(1f, 0.93f, 0.80f);
            (light.spotAngle, light.innerSpotAngle, light.range) = (46f, 20f, 22f);
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        private Transform Copy(Transform source, Pose at, string name)
        {
            var copy = Object.Instantiate(source.gameObject, root, false);
            copy.name = name;
            foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.Destroy(b);
            copy.transform.SetLocalPositionAndRotation(at.position, at.rotation);
            copy.SetActive(true);
            foreach (var r in copy.GetComponentsInChildren<Renderer>()) { r.enabled = true; r.forceRenderingOff = false; }
            return copy.transform;
        }

        public void Hide() => FilmProps.Show(root, false);

        /// <param name="power">0 apagada, 1 encendida.</param>
        public void Place(Vector3 at, Quaternion aim, Camera eye, float power)
        {
            FilmProps.Show(root, true);
            root.SetPositionAndRotation(at, aim);
            light.intensity = Full * power;
            light.enabled = power > 0.01f;
            Vector3 toEye = eye != null ? eye.transform.position - light.transform.position : Vector3.forward;
            float facing = Mathf.Clamp01(Vector3.Dot(aim * Vector3.forward, toEye.normalized));
            if (beam != null)
            {
                beam.enabled = power > 0.01f;
                // De frente, la cámara queda dentro del haz: se apaga para no velar la imagen.
                Set(beam, 0.30f * power * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 0.95f, facing))));
            }
            if (halo == null) return;
            halo.enabled = power > 0.01f;
            if (eye != null) halo.transform.rotation = Quaternion.LookRotation(-toEye, eye.transform.up);
            halo.transform.localScale = haloSize * 0.38f;
            Set(halo, Mathf.Lerp(0.10f, 0.7f, facing * facing) * power);
        }

        private void Set(Renderer r, float value)
        {
            block.SetFloat(Strength, value);
            r.SetPropertyBlock(block);
        }
    }
}

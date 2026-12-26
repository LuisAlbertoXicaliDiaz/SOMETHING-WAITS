using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// La camioneta que acaba de traer al equipo, en el primer plano del bosque: el motor al ralentí y los faros en la niebla hasta que se apagan.
    /// Solo existe durante ese plano. Presentación pura.
    /// </summary>
    public sealed class IntroHeadlights : MonoBehaviour
    {
        [SerializeField] private Light[] lamps;
        [SerializeField] private Renderer[] halos;
        [SerializeField] private Renderer[] shafts;
        [SerializeField] private Renderer[] tails;
        [SerializeField] private Light back;
        [SerializeField] private AudioSource engine;
        [SerializeField, Min(0f)] private float haloStrength = 0.85f, shaftStrength = 0.16f;

        private static readonly int Strength = Shader.PropertyToID("_Strength");
        private float[] full;
        private float backFull;
        private MaterialPropertyBlock block;

        /// <param name="t">Segundo de la cinemática; negativo, fuera de ella.</param>
        public void Set(float t, Camera view)
        {
            bool on = t >= 0f && t < IntroCamera.HeadlightsOff + 0.45f;
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (!on) return;
            if (full == null)
            {
                full = System.Array.ConvertAll(lamps, l => l.intensity);
                backFull = back.intensity;
                block = new MaterialPropertyBlock();
            }
            // El filamento tarda un suspiro en morir.
            float off = Mathf.Clamp01((t - IntroCamera.HeadlightsOff) / 0.4f), power = (1f - off) * (1f - off);
            for (int i = 0; i < lamps.Length; i++)
            {
                lamps[i].intensity = full[i] * power;
                Vector3 to = view.transform.position - halos[i].transform.position;
                halos[i].transform.rotation = Quaternion.LookRotation(-to, view.transform.up);
                float facing = Mathf.Clamp01(Vector3.Dot(lamps[i].transform.forward, to.normalized));
                Glow(halos[i], haloStrength * power * Mathf.Lerp(0.25f, 1f, facing * facing));
                Glow(shafts[i], shaftStrength * power);
            }
            back.intensity = backFull * power;
            foreach (var r in tails)
            {
                r.transform.rotation = Quaternion.LookRotation(r.transform.position - view.transform.position, view.transform.up);
                Glow(r, 0.9f * power);
            }
            if (engine == null) return;
            if (!engine.isPlaying && off <= 0f)
            {
                engine.clip = SoundFiles.Get("camioneta_ralenti");
                if (engine.clip != null) engine.Play();
            }
            engine.volume = 0.55f * Mathf.Clamp01(t / 0.6f) * (1f - off);
            engine.pitch = 1f - 0.35f * off; // el motor cae
        }

        private void Glow(Renderer r, float value)
        {
            block.SetFloat(Strength, value);
            r.SetPropertyBlock(block);
        }
    }
}

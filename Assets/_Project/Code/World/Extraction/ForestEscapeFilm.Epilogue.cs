using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// El giro del final del bosque: la carretera vuelve siempre al mismo sitio. Un cartel que ya han pasado, un cruce que no existe y una mesa puesta
    /// en mitad del asfalto, con un plato para cada uno y la silla de la cabecera mirando a los faros. Entonces se para el motor.
    /// </summary>
    public sealed partial class ForestEscapeFilm
    {
        private const float BrakeAt = TableAt + 1.5f, Stops = 1.0f, DiesAt = EyesAt + 2.7f, FirstEyes = EyesAt + 4.6f;
        /// <summary>Cuándo pasa junto a cada uno de los dos carteles, que son el mismo.</summary>
        private const float SignOne = SignAt + 2.1f, SignTwo = SignAt + 4.5f;

        private FilmTable table;
        private Transform firstSign, secondSign, smoke;
        private Renderer glass, tails;
        private Light far;
        private Vector3[] eyesHome;
        private int guests;
        private bool crowded; // hay alguien sentado en medio, justo donde iría la cámara

        /// <summary>Dónde queda la camioneta parada, y la mesa delante.</summary>
        private static float StopZ => TruckZ(EyesAt);
        private static Vector3 TableSpot => new(0.05f, 0.015f, StopZ + 8.6f);

        private void Dress()
        {
            Undress();
            (firstSign, secondSign) = (FilmProps.Make("Cartel", transform), FilmProps.Make("Cartel", transform));
            if (firstSign != null) firstSign.localPosition = new Vector3(3.75f, 0f, TruckZ(SignOne) + 1.2f);
            if (secondSign != null) secondSign.localPosition = new Vector3(3.75f, 0f, TruckZ(SignTwo) + 1.2f);
            foreach (var s in new[] { firstSign, secondSign }) if (s != null) s.localRotation = Quaternion.Euler(0f, 9f, 0f); // un poco vuelto hacia quien llega
            table = new FilmTable("Mesa", transform);
            if (table.Root != null) table.Root.SetLocalPositionAndRotation(TableSpot, Quaternion.Euler(0f, 90f, 0f)); // la cabecera, al fondo, de cara a los faros
            smoke = FilmProps.Make("Humo", transform);
            if (smoke != null) smoke.localPosition = new Vector3(-7.5f, 0f, StopZ + 46f);
            far = new GameObject("Fuego_Lejos").AddComponent<Light>();
            far.transform.SetParent(transform, false);
            far.transform.localPosition = new Vector3(-6.5f, 2.2f, StopZ + 42f);
            (far.type, far.color, far.range, far.shadows) = (LightType.Point, new Color(1f, 0.46f, 0.18f), 24f, LightShadows.None);
            (glass, tails) = (Part("Vidrio"), Part("Pilotos"));
            eyesHome ??= System.Array.ConvertAll(eyes, e => e.localPosition);
            guests = 0;
            crowded = false;

            Renderer Part(string name) => truck.Find(name) is { } t ? t.GetComponent<Renderer>() : null;
        }

        private void Undress()
        {
            foreach (var t in new[] { firstSign, secondSign, smoke, table?.Root, far != null ? far.transform : null }) if (t != null) Destroy(t.gameObject);
            (firstSign, secondSign, smoke, table, far) = (null, null, null, null, null);
            Dim(0f);
            if (glass != null) glass.enabled = true;
            if (tails != null) tails.enabled = true;
        }

        /// <summary>El motor y los faros: 1 en marcha, 0 muertos.</summary>
        private static float Alive(float t)
        {
            if (t < DiesAt - 0.9f) return 1f;
            if (t >= DiesAt) return 0f;
            return AccessibilityPreferences.ReduceFlicker ? Mathf.InverseLerp(DiesAt, DiesAt - 0.9f, t) : Mathf.PerlinNoise(t * 15f, 3.3f) > 0.45f ? 0.85f : 0.2f;
        }

        /// <summary>Siguen el cartel con la cabeza al pasar: la segunda vez, antes y más rato.</summary>
        private static float SignGlance(float t) =>
            0.7f * Mathf.Sin(Mathf.InverseLerp(SignOne - 0.9f, SignOne + 0.3f, t) * Mathf.PI) + Mathf.Sin(Mathf.InverseLerp(SignTwo - 1.3f, SignTwo + 0.7f, t) * Mathf.PI);

        private void Props(float t, Vector3 camera)
        {
            if (glass != null) glass.enabled = t < SignAt || t >= CabAt; // desde dentro solo devolvería el reflejo de la luz
            if (tails != null) tails.enabled = Alive(t) > 0.5f;
            bool signs = t >= CalmAt && t < CabAt, laid = t >= TableAt;
            FilmProps.Show(firstSign, signs);
            FilmProps.Show(secondSign, signs);
            if (guests == 0) table.Lay(guests = Mathf.Clamp(EscapeCamera.Script != null ? EscapeCamera.Riders : 1, 1, 6));
            FilmProps.Show(table.Root, laid);
            FilmProps.Show(smoke, t >= DiesAt);
            // La seña: tres veces, al fondo de la carretera. Después, los ojos.
            float beat = 0f;
            foreach (float at in new[] { DiesAt + 0.5f, DiesAt + 1.1f, DiesAt + 1.7f })
                beat = Mathf.Max(beat, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(at, at + 0.1f, t)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(at + 0.28f, at + 0.42f, t)));
            far.intensity = 220f * beat;
        }

        private readonly System.Collections.Generic.List<(Light moon, float full)> moons = new();
        private Color ambient, mist;
        private bool dimmed;
        private static readonly int SkyDim = Shader.PropertyToID("_SkyDim");

        /// <summary>Sin faros, el bosque se queda casi a oscuras: baja la luna y el cielo. Se devuelven al acabar.</summary>
        private void Dim(float k)
        {
            if (!dimmed && k <= 0f) return;
            if (!dimmed)
            {
                dimmed = true;
                ambient = RenderSettings.ambientLight;
                mist = RenderSettings.fogColor;
                moons.Clear();
                foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional) moons.Add((l, l.intensity));
            }
            foreach (var (moon, full) in moons) if (moon != null) moon.intensity = full * Mathf.Lerp(1f, 0.16f, k);
            RenderSettings.ambientLight = ambient * Mathf.Lerp(1f, 0.22f, k);
            RenderSettings.fogColor = Color.Lerp(mist, mist * 0.13f, k); // la niebla es lo que más clarea: sin ella, los troncos se pierden
            Shader.SetGlobalFloat(SkyDim, 0.90f * k); // y el cielo (NightSky.shader)
            if (k <= 0f) dimmed = false;
        }

        private void PoseEyes(float t, Vector3 camera)
        {
            // Lejos y entre los troncos, donde ya no llega nada de luz (usuario, 2027-01-01): los horneados marcan el reparto; aquí se abren y se alejan.
            float shift = eyes.Length > 0 ? StopZ - 5.5f - (eyesHome[0].z - 6f) : 0f;
            Dim(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DiesAt, DiesAt + 1.6f, t)));
            for (int i = 0; i < eyes.Length; i++)
            {
                float opens = FirstEyes + i * 0.23f, open = Mathf.Clamp01((t - opens) * 5f), blink = Mathf.Repeat(t * 0.37f + i * 0.31f, 1f) > 0.965f ? 0.1f : 1f;
                bool show = t >= opens;
                if (eyes[i].gameObject.activeSelf != show) eyes[i].gameObject.SetActive(show);
                if (!show) continue;
                Vector3 home = eyesHome[i] + new Vector3(0f, 0f, shift - StopZ);
                home = new Vector3(home.x * 1.75f + Mathf.Sign(home.x) * 2.2f, home.y + 0.35f, StopZ + 17f + home.z * 1.25f);
                eyes[i].localPosition = home;
                eyes[i].localScale = new Vector3(2.3f, 2.3f * open * blink, 2.3f);
                eyes[i].localRotation = Quaternion.LookRotation(home - camera);
            }
        }

        private void Epilogue(float t, out Vector3 pos, out Vector3 look, out float fov, out float fog, out float shake)
        {
            shake = 0f;
            if (t < CabAt)
            {
                // 8. Desde dentro, entre los dos asientos: los faros, la carretera y el cartel. Y otra vez el cartel.
                float u = Mathf.InverseLerp(SignAt, CabAt, t), glance = SignGlance(t);
                pos = Rolling(t, new Vector3(TruckX(t) + 0.02f, crowded ? 1.58f : 1.55f, crowded ? 0.16f : -0.40f));
                look = Rolling(t, new Vector3(TruckX(t) + 0.55f + 1.9f * glance, 1.34f, 9f));
                (fov, fog, shake) = (Mathf.Lerp(52f, 48f, u), 0.024f, 0.18f);
            }
            else if (t < TableAt)
            {
                // 9. Quien conduce, a un palmo del cristal. «No hay ningún cruce».
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CabAt, TableAt, t));
                pos = Rolling(t, Vector3.Lerp(new Vector3(0.30f, 1.60f, 2.55f), new Vector3(0.02f, 1.58f, 2.05f), u));
                look = Rolling(t, Vector3.Lerp(new Vector3(-0.22f, 1.47f, 0f), new Vector3(-0.33f, 1.46f, 0f), u));
                (fov, fog, shake) = (Mathf.Lerp(26f, 22f, u), 0.030f, 0.14f);
            }
            else if (t < PlatesAt)
            {
                // 10. Por encima de la cabina: frena. En el límite de los faros hay una mesa.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(TableAt, PlatesAt, t));
                pos = Rolling(t, Vector3.Lerp(new Vector3(1.25f, 2.75f, -3.9f), new Vector3(0.95f, 2.45f, -2.6f), u));
                look = new Vector3(0.1f, 0.9f, Mathf.Lerp(TruckZ(t) + 9f, TableSpot.z, Mathf.InverseLerp(0.2f, 0.9f, u)));
                (fov, fog, shake) = (Mathf.Lerp(48f, 38f, u), 0.022f, 0.14f * (1f - u));
            }
            else if (t < EyesAt)
            {
                // 11. Desde detrás de la silla de la cabecera: los platos, y los faros encima de ellos.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PlatesAt, EyesAt, t));
                pos = TableSpot + Vector3.Lerp(new Vector3(0.62f, 1.18f, 2.35f), new Vector3(0.30f, 1.34f, 1.95f), u);
                look = TableSpot + Vector3.Lerp(new Vector3(0f, 0.66f, -0.3f), new Vector3(0f, 0.86f, -2.2f), u);
                (fov, fog) = (46f, 0.020f);
            }
            else
            {
                // 12. La camioneta, parada ante la mesa. Mueren los faros; al fondo, la seña. El bosque abre los ojos, uno tras otro.
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(EyesAt, EndAt, t));
                pos = new Vector3(Mathf.Lerp(3.1f, 0.9f, u), Mathf.Lerp(2.0f, 4.6f, u), StopZ - Mathf.Lerp(6.2f, 7.4f, u));
                look = new Vector3(Mathf.Lerp(0.5f, 0f, u), Mathf.Lerp(1.05f, 1.5f, u), StopZ + Mathf.Lerp(8f, 14f, u));
                (fov, fog) = (Mathf.Lerp(46f, 50f, u), 0.021f);
            }
        }
    }
}

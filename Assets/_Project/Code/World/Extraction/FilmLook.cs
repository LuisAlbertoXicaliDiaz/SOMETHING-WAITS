using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SomethingWaits.World
{
    /// <summary>
    /// Lo que hace de una cámara cualquiera una de cine: el acabado de imagen del juego (curva, resplandor, viñeta, grano), enfoque,
    /// una luz principal y otra de relleno que se colocan en cada plano, y un sonido de fondo. Todo local y solo mientras dura la cinemática.
    /// </summary>
    public sealed class FilmLook
    {
        private static readonly int AmountId = Shader.PropertyToID("_Amount"), LitId = Shader.PropertyToID("_Lit"), RoomsId = Shader.PropertyToID("_FogRooms"), RoomCountId = Shader.PropertyToID("_FogRoomCount");
        private static readonly Vector4[] dry = new Vector4[16];
        private static MaterialPropertyBlock block;

        private readonly Volume volume;
        private readonly DepthOfField focus;
        private readonly ColorAdjustments faded;
        private readonly Vignette edges;
        private readonly FilmGrain dust;
        private bool remembering;
        private float mapExposure, mapContrast, mapSaturation;
        private Color mapFilter = Color.white;
        private readonly Light key, fill, back;
        private readonly Camera cam;
        private readonly Color indoors;
        private Color? mapFog; // el del mapa, para dejarlo como estaba
        private readonly AudioSource bed;

        public FilmLook(Transform parent, Camera cam)
        {
            this.cam = cam;
            indoors = cam.backgroundColor;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var go = new GameObject("Aspecto de cine");
            go.transform.SetParent(parent, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 40f; // por debajo de los ajustes gráficos de cada uno
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            focus = volume.profile.Add<DepthOfField>();
            focus.mode.Override(DepthOfFieldMode.Bokeh);
            (faded, edges, dust) = (volume.profile.Add<ColorAdjustments>(), volume.profile.Add<Vignette>(), volume.profile.Add<FilmGrain>());
            key = Lamp("Luz principal", LightType.Spot, LightShadows.Soft);
            fill = Lamp("Luz de relleno", LightType.Point, LightShadows.None);
            back = Lamp("Contraluz", LightType.Spot, LightShadows.Soft);
            bed = go.AddComponent<AudioSource>();
            bed.playOnAwake = false;
            bed.loop = true;
            bed.spatialBlend = 0f;
            Off();

            Light Lamp(string name, LightType type, LightShadows shadows)
            {
                var lamp = new GameObject(name).AddComponent<Light>();
                lamp.transform.SetParent(go.transform, false);
                lamp.type = type;
                lamp.shadows = shadows;
                return lamp;
            }
        }

        /// <summary>Empieza un plano: sin luces propias ni desenfoque hasta que se pidan.</summary>
        public void Begin()
        {
            volume.enabled = true;
            focus.active = false;
            faded.active = edges.active = dust.active = false;
            key.enabled = fill.enabled = back.enabled = false;
            cam.backgroundColor = indoors;
            if (mapFog is { } fog) RenderSettings.fogColor = fog;
            mapFog = null;
        }

        public void Off()
        {
            Begin();
            volume.enabled = false;
            if (bed.isPlaying) bed.Stop();
        }

        /// <summary>Un recuerdo (0–1): color gastado y cálido, los bordes que se pierden y el grano de una película vieja.</summary>
        public void Old(float k)
        {
            bool on = k > 0.01f;
            faded.active = edges.active = dust.active = on;
            if (!on) { remembering = false; return; }
            if (!remembering)
            {
                // Lo que ya corrige el mapa (y el brillo elegido en Opciones): se parte de ahí, no de cero.
                remembering = true;
                var now = VolumeManager.instance.stack?.GetComponent<ColorAdjustments>();
                if (now != null) (mapExposure, mapContrast, mapSaturation, mapFilter) = (now.postExposure.value, now.contrast.value, now.saturation.value, now.colorFilter.value);
            }
            faded.saturation.Override(Mathf.Lerp(mapSaturation, -34f, k));
            faded.contrast.Override(Mathf.Lerp(mapContrast, 4f, k));
            faded.postExposure.Override(mapExposure + 0.70f * k);
            faded.colorFilter.Override(Color.Lerp(mapFilter, new Color(1f, 0.83f, 0.66f), k));
            edges.intensity.Override(Mathf.Lerp(0.2f, 0.42f, k));
            edges.smoothness.Override(0.62f);
            edges.color.Override(new Color(0.06f, 0.035f, 0.02f));
            dust.type.Override(FilmGrainLookup.Medium4);
            dust.intensity.Override(0.55f * k);
            dust.response.Override(0.55f);
        }

        /// <param name="metres">A qué distancia está lo nítido.</param>
        /// <param name="lens">Milímetros: cuanto más larga, más se deshace el fondo.</param>
        public void Focus(float metres, float lens = 50f)
        {
            focus.active = EffectsQuality.Level >= 2;
            focus.focusDistance.Override(Mathf.Max(0.1f, metres));
            focus.focalLength.Override(lens);
            focus.aperture.Override(3.2f);
        }

        public void Key(Vector3 from, Vector3 at, Color color, float intensity, float angle = 70f, float range = 16f)
        {
            Aim(key, from, at, color, intensity, angle, range);
        }

        public void Back(Vector3 from, Vector3 at, Color color, float intensity, float angle = 70f, float range = 16f) => Aim(back, from, at, color, intensity, angle, range);

        private static void Aim(Light lamp, Vector3 from, Vector3 at, Color color, float intensity, float angle, float range)
        {
            lamp.enabled = intensity > 0.001f;
            lamp.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            (lamp.color, lamp.intensity, lamp.spotAngle, lamp.innerSpotAngle, lamp.range) = (color, intensity, angle, angle * 0.45f, range);
        }

        /// <summary>Al aire libre: cielo de tormenta y bruma azulada, para que el edificio se recorte.</summary>
        public void Night()
        {
            mapFog ??= RenderSettings.fogColor;
            cam.backgroundColor = RenderSettings.fogColor = new Color(0.046f, 0.062f, 0.090f);
        }

        public void Fill(Vector3 at, Color color, float intensity, float range = 7f)
        {
            fill.enabled = intensity > 0.001f;
            fill.transform.position = at;
            (fill.color, fill.intensity, fill.range) = (color, intensity, range);
        }

        public void Bed(string clip, float volume01)
        {
            var wanted = volume01 > 0.001f ? SoundFiles.Get(clip) : null;
            bed.volume = volume01;
            if (bed.clip == wanted && bed.isPlaying == (wanted != null)) return;
            bed.Stop();
            bed.clip = wanted;
            if (wanted != null) bed.Play();
        }

        /// <summary>Lluvia de trazos alrededor de la cámara; <paramref name="roof"/> (x0, z0, x1, z1) queda seco.</summary>
        public static void Rain(Renderer drops, float amount, Vector4 roof)
        {
            if (drops == null) return;
            drops.enabled = amount > 0.01f;
            block ??= new MaterialPropertyBlock();
            dry[0] = roof;
            block.SetFloat(AmountId, amount * Mathf.Max(0.45f, EffectsQuality.DustShare));
            block.SetFloat(LitId, 0.13f);
            block.SetVectorArray(RoomsId, dry);
            block.SetFloat(RoomCountId, 1f);
            drops.SetPropertyBlock(block);
        }
    }
}

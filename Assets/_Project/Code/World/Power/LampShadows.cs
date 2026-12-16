using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Reparte las sombras de las lámparas del edificio: solo las calculan las más cercanas cuya luz de verdad se está viendo.
    /// Con todas a la vez, al volver la energía se dibujaban las sombras de 40 lámparas en cada fotograma.
    /// Ninguna luz se quita de la vista; las de la otra planta se apagan si están lejos, porque sin sombra atravesarían el suelo.
    /// Solo presentación, en cada equipo.
    /// </summary>
    public sealed class LampShadows : MonoBehaviour
    {
        [Tooltip("Lámparas con sombra a la vez (prototipo).")]
        [SerializeField, Min(1)] private int budget = 7;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.35f;
        [Tooltip("Cada cuánto se comprueba si una pared tapa lo que ilumina cada lámpara.")]
        [SerializeField, Min(0.02f)] private float occlusionSeconds = 0.12f;
        [Tooltip("Cuánto sigue contando como visible tras taparse: evita parpadeos en los marcos.")]
        [SerializeField, Min(0f)] private float clearHoldSeconds = 0.6f;

        private sealed class Lamp
        {
            public Light Light;
            public LightShadows Kind;
            public float Strength, Distance;
            public bool Seen, OtherFloor, Walled, Discarded;
            public Vector3[] Lit;            // puntos de lo que ilumina, para saber si se ve algo suyo
            public float ClearUntil, NextCheck;
        }

        private readonly List<Lamp> lamps = new(), seen = new();
        // Todo menos los cristales (TransparentFX): a través de ellos se ve.
        private const int Solid = ~((1 << 1) | (1 << 2));
        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private readonly Plane[] planes = new Plane[6];
        private readonly Camera[] cameras = new Camera[8];

        /// <summary>Lámparas que están calculando sombras ahora mismo (pruebas).</summary>
        public int Casting { get; private set; }
        /// <summary>Lámparas con sombra a la vez con el nivel de efectos actual.</summary>
        public int Budget => EffectsQuality.LampShadowBudget(budget);
        public int Known => lamps.Count;
        /// <summary>Lámparas dentro de la vista descartadas porque una pared tapa todo lo que iluminan.</summary>
        public int Hidden { get; private set; }
        /// <summary>De las que calculan sombras, cuántas están del todo tapadas (medición).</summary>
        public int CastingOccluded { get; private set; }
        /// <summary>Falso = reparto anterior, solo por distancia (para comparar en las mediciones).</summary>
        public bool ChecksWalls { get; set; } = true;

        private void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.shadows != LightShadows.None && l.type == LightType.Spot && l.gameObject.isStatic == false && l.GetComponentInParent<Unity.Netcode.NetworkObject>() == null)
                    lamps.Add(new Lamp { Light = l, Kind = l.shadows, Strength = l.shadowStrength });
        }

        /// <summary>
        /// Puntos del suelo y las paredes que alcanza la lámpara. Las puertas no cuentan: al abrirse, su luz pasa.
        /// Se calcula una vez; el edificio no se mueve.
        /// </summary>
        private static Vector3[] LitPoints(Light l)
        {
            Vector3 at = l.transform.position + Vector3.down * 0.1f;
            var points = new Vector3[10];
            points[0] = at;
            points[1] = Reach(at, Vector3.down, 2.7f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                points[2 + i] = Reach(at, new Vector3(Mathf.Cos(a), -0.62f, Mathf.Sin(a)).normalized, 4.2f);
            }
            return points;
        }

        private static Vector3 Reach(Vector3 from, Vector3 direction, float length)
        {
            float free = length;
            int n = Physics.RaycastNonAlloc(from, direction, Hits, length, Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Hits[i].collider is not CharacterController && Hits[i].collider.GetComponentInParent<NetworkDoor>() == null) free = Mathf.Min(free, Hits[i].distance);
            return from + direction * Mathf.Max(0f, free - 0.12f);
        }

        /// <summary>¿Se ve desde aquí la lámpara o algo de lo que ilumina?</summary>
        private bool IsClear(Lamp lamp, Vector3 eye)
        {
            float now = Time.unscaledTime;
            if (now < lamp.NextCheck) return now < lamp.ClearUntil;
            lamp.NextCheck = now + occlusionSeconds;
            lamp.Lit ??= LitPoints(lamp.Light);
            foreach (var p in lamp.Lit)
            {
                if (Physics.Linecast(eye, p, Solid, QueryTriggerInteraction.Ignore)) continue;
                lamp.ClearUntil = now + clearHoldSeconds;
                return true;
            }
            return now < lamp.ClearUntil;
        }

        private void LateUpdate()
        {
            var view = View();
            if (view == null) return;
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            Vector3 eye = view.transform.position;
            seen.Clear();
            Hidden = CastingOccluded = 0;
            foreach (var lamp in lamps)
            {
                if (lamp.Light == null) continue;
                Vector3 at = lamp.Light.transform.position;
                lamp.Distance = Vector3.Distance(at, eye);
                lamp.OtherFloor = Mathf.Abs(at.y - 1.6f - eye.y) > 2.6f; // la lámpara cuelga metro y medio por encima de los ojos
                bool visible = lamp.Light.enabled && GeometryUtility.TestPlanesAABB(planes, new Bounds(at, Vector3.one * (lamp.Light.range * 2f)));
                // Detrás de una pared y lejos: no aporta nada a la imagen y ocuparía el sitio de otra que sí se ve.
                lamp.Walled = visible && !IsClear(lamp, eye);
                lamp.Discarded = ChecksWalls && lamp.Walled && lamp.Distance > lamp.Light.range;
                if (lamp.Discarded) { visible = false; Hidden++; }
                if (visible) seen.Add(lamp);
                if (visible && !lamp.Seen) lamp.Light.shadowStrength = 0f; // recién llegada: decide abajo, sin fundido a la vista
                lamp.Seen = visible;
            }
            seen.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            Casting = 0;
            float step = Time.deltaTime / fadeSeconds;
            for (int i = 0; i < lamps.Count; i++)
            {
                var lamp = lamps[i];
                if (lamp.Light == null) continue;
                int rank = lamp.Seen ? seen.IndexOf(lamp) : int.MaxValue;
                bool wanted = rank < Budget;
                var l = lamp.Light;
                float target = wanted ? lamp.Strength : 0f;
                l.shadowStrength = wanted && l.shadowStrength <= 0f && lamp.Distance < l.range ? target : Mathf.MoveTowards(l.shadowStrength, target, step * lamp.Strength);
                // Con efectos bajos o medios, sombras duras: cuestan bastante menos que las blandas.
                var kind = l.shadowStrength <= 0f ? LightShadows.None : EffectsQuality.SoftLampShadows ? lamp.Kind : LightShadows.Hard;
                if (l.shadows != kind) l.shadows = kind;
                if (kind != LightShadows.None && lamp.Seen)
                {
                    Casting++;
                    if (lamp.Walled) CastingOccluded++;
                }
                bool present = !lamp.Discarded && (!lamp.OtherFloor || wanted || lamp.Distance < l.range * 0.8f);
                if (l.gameObject.activeSelf != present) l.gameObject.SetActive(present);
            }
        }

        private Camera View()
        {
            int n = Camera.allCamerasCount <= cameras.Length ? Camera.GetAllCameras(cameras) : 0;
            return n > 0 ? cameras[0] : null;
        }
    }
}

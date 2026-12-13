using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.World
{
    /// <summary>
    /// Reparte las sombras de las lámparas del edificio: solo las calculan las más cercanas que de verdad se están viendo.
    /// Con todas a la vez, al volver la energía se dibujaban las sombras de 40 lámparas en cada fotograma.
    /// Ninguna luz se quita de la vista; las de la otra planta se apagan si están lejos, porque sin sombra atravesarían el suelo.
    /// Solo presentación, en cada equipo.
    /// </summary>
    public sealed class LampShadows : MonoBehaviour
    {
        [Tooltip("Lámparas con sombra a la vez (prototipo).")]
        [SerializeField, Min(1)] private int budget = 7;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.35f;

        private sealed class Lamp
        {
            public Light Light;
            public LightShadows Kind;
            public float Strength, Distance;
            public bool Seen, OtherFloor;
        }

        private readonly List<Lamp> lamps = new(), seen = new();
        private readonly Plane[] planes = new Plane[6];
        private readonly Camera[] cameras = new Camera[8];

        /// <summary>Lámparas que están calculando sombras ahora mismo (pruebas).</summary>
        public int Casting { get; private set; }
        public int Budget => budget;
        public int Known => lamps.Count;

        private void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.shadows != LightShadows.None && l.type == LightType.Spot && l.gameObject.isStatic == false && l.GetComponentInParent<Unity.Netcode.NetworkObject>() == null)
                    lamps.Add(new Lamp { Light = l, Kind = l.shadows, Strength = l.shadowStrength });
        }

        private void LateUpdate()
        {
            var view = View();
            if (view == null) return;
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            Vector3 eye = view.transform.position;
            seen.Clear();
            foreach (var lamp in lamps)
            {
                if (lamp.Light == null) continue;
                Vector3 at = lamp.Light.transform.position;
                lamp.Distance = Vector3.Distance(at, eye);
                lamp.OtherFloor = Mathf.Abs(at.y - 1.6f - eye.y) > 2.6f; // la lámpara cuelga metro y medio por encima de los ojos
                bool visible = lamp.Light.enabled && GeometryUtility.TestPlanesAABB(planes, new Bounds(at, Vector3.one * (lamp.Light.range * 2f)));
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
                bool wanted = rank < budget;
                var l = lamp.Light;
                float target = wanted ? lamp.Strength : 0f;
                l.shadowStrength = wanted && l.shadowStrength <= 0f && lamp.Distance < l.range ? target : Mathf.MoveTowards(l.shadowStrength, target, step * lamp.Strength);
                var kind = l.shadowStrength > 0f ? lamp.Kind : LightShadows.None;
                if (l.shadows != kind) l.shadows = kind;
                if (kind != LightShadows.None && lamp.Seen) Casting++;
                bool present = !lamp.OtherFloor || wanted || lamp.Distance < l.range * 0.8f;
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

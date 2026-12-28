using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// La sonrisa: a oscuras los dientes le brillan en rojo, y con cualquier luz encima son dientes normales.
    /// Cada equipo lo decide con lo que ve (linternas, bengalas y lámparas encendidas); no cambia nada de lo que hace.
    /// </summary>
    public sealed class HoundSmile : MonoBehaviour
    {
        /// <summary>Luz que le llega a la cara para contar como alumbrado: la de una lámpara de sala a unos cuatro metros. Por encima del pico de las luces de emergencia (0,065), que laten: si no, se le encendería y apagaría.</summary>
        private const float Lit = 0.08f;
        private const float LookEvery = 0.1f, OffPerSecond = 8f, OnPerSecond = 1.6f;
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [SerializeField] private CreatureAgent agent;
        [SerializeField] private HoundAnimator animator;

        private readonly List<Light> lamps = new();
        private float nextLook;
        private bool inLight = true;

        private void Start() => FindLamps();

        /// <summary>Las del edificio están desde el principio. Las linternas y las bengalas van aparte: aparecen y desaparecen.</summary>
        public void FindLamps()
        {
            lamps.Clear();
            // También las que LampShadows tiene apagadas ahora por no verse: si no, nunca entrarían en la lista.
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.type is LightType.Point or LightType.Spot && l.GetComponentInParent<IPrey>(true) == null) lamps.Add(l);
        }

        private void Update()
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookEvery;
                inLight = IsInLight(animator.Head.position + animator.Head.forward * 0.1f);
            }
            animator.SmileGlow = Mathf.MoveTowards(animator.SmileGlow, inLight ? 0f : 1f, Time.deltaTime * (inLight ? OffPerSecond : OnPerSecond));
        }

        public bool IsInLight(Vector3 face)
        {
            foreach (var prey in PreyRegistry.All)
            {
                if (!prey.TryGetBeam(out var from, out var way, out float halfAngle)) continue;
                Vector3 to = face - from;
                if (to.magnitude <= agent.Definition.LitDistance && Vector3.Angle(way, to) <= halfAngle && Clear(from, face, prey.Root)) return true;
            }
            foreach (var flare in FlareLightRegistry.All)
                if (flare != null && flare.IsBurning && Vector3.Distance(flare.Position, face) <= flare.LightRadius && Clear(flare.Position, face, flare.IgnoreRoot)) return true;
            return BrightestLamp(face, out _) >= Lit;
        }

        /// <summary>La luz de la lámpara que más le da, sin contar las que tapa una pared.</summary>
        public float BrightestLamp(Vector3 face, out Light brightest)
        {
            float most = 0f;
            brightest = null;
            foreach (var lamp in lamps)
            {
                if (lamp == null || !lamp.isActiveAndEnabled) continue;
                float reaches = Reaches(lamp, face);
                if (reaches <= most || !Clear(lamp.transform.position, face, null)) continue;
                (most, brightest) = (reaches, lamp);
            }
            return most;
        }

        /// <summary>La misma cuenta que hace el motor: cae con el cuadrado de la distancia y se acaba en su alcance.</summary>
        private static float Reaches(Light lamp, Vector3 at)
        {
            Vector3 to = at - lamp.transform.position;
            float square = to.sqrMagnitude, edge = square / (lamp.range * lamp.range);
            if (edge >= 1f || lamp.type == LightType.Spot && Vector3.Angle(lamp.transform.forward, to) > lamp.spotAngle * 0.5f) return 0f;
            return lamp.intensity * lamp.color.maxColorComponent * (1f - edge * edge) * (1f - edge * edge) / Mathf.Max(square, 0.01f);
        }

        private bool Clear(Vector3 from, Vector3 to, Transform owner)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.05f) return true;
            int n = Physics.RaycastNonAlloc(from, way / length, Hits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var t = Hits[i].collider.transform;
                if (Hits[i].collider is CharacterController || t.IsChildOf(transform) || owner != null && t.IsChildOf(owner)) continue;
                return false;
            }
            return true;
        }
    }
}

using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Donde una criatura derriba a alguien queda el rastro: sangre arrastrada y su linterna en el suelo, aún encendida,
    /// que se va apagando. Lo ve todo el mundo; es presentación local a partir del derribo que ya se replica.
    /// </summary>
    public static class CaptureTrail
    {
        private const int MaxTrails = 3;
        private const float TorchSeconds = 120f;
        private static readonly Queue<GameObject> Trails = new();
        private static Material pool, smear, torchBody;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            Trails.Clear();
            pool = smear = torchBody = null;
            PlayerVitals.Changed -= OnChanged;
            PlayerVitals.Changed += OnChanged;
        }

        private static void OnChanged(PlayerVitals vitals, bool downed)
        {
            if (!downed || vitals == null) return;
            Vector3 at = vitals.transform.position;
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var hit, 2.5f, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore)) at = hit.point;
            foreach (var t in Trails) if (t != null && Vector3.Distance(t.transform.position, at) < 1.5f) return;
            FindMaterials(vitals);
            var root = new GameObject("Rastro_Captura");
            root.transform.position = at;
            float yaw = vitals.transform.eulerAngles.y + 180f;
            if (smear != null) Decal(root.transform, smear, new Vector3(0f, 0.012f, -0.9f), yaw, new Vector2(1.1f, 2.6f));
            if (pool != null) Decal(root.transform, pool, new Vector3(0.1f, 0.014f, 0.1f), yaw + 37f, new Vector2(1.3f, 1.2f));
            Torch(root.transform, yaw + Random.Range(-70f, 70f));
            Trails.Enqueue(root);
            while (Trails.Count > MaxTrails)
            {
                var old = Trails.Dequeue();
                if (old != null) Object.Destroy(old);
            }
        }

        /// <summary>Las calcas de sangre del laboratorio y el cuerpo de la linterna de quien cae.</summary>
        private static void FindMaterials(PlayerVitals vitals)
        {
            if (torchBody == null)
            {
                foreach (var t in vitals.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "Torch") continue;
                    var r = t.GetComponentInChildren<MeshRenderer>(true);
                    if (r != null) torchBody = r.sharedMaterial;
                    break;
                }
            }
            if (pool != null && smear != null) return;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (pool == null && m.name == "Image_decal_pool") pool = m;
                    else if (smear == null && m.name == "Image_decal_smear") smear = m;
                    if (pool != null && smear != null) return;
                }
        }

        private static void Decal(Transform root, Material material, Vector3 local, float yaw, Vector2 size)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.name = "Sangre";
            quad.transform.SetParent(root, false);
            quad.transform.localRotation = Quaternion.Euler(90f, yaw, 0f);
            quad.transform.localPosition = Quaternion.Euler(0f, yaw, 0f) * local;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>La linterna tirada de lado, alumbrando a ras de suelo hacia donde se lo llevaron.</summary>
        private static void Torch(Transform root, float yaw)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(body.GetComponent<Collider>());
            body.name = "Linterna_Caida";
            body.transform.SetParent(root, false);
            body.transform.localPosition = new Vector3(0.35f, 0.03f, 0.25f);
            body.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.05f, 0.1f, 0.05f);
            var renderer = body.GetComponent<MeshRenderer>();
            if (torchBody != null) renderer.sharedMaterial = torchBody;
            else renderer.material.color = new Color(0.08f, 0.08f, 0.09f); // copia propia: no toca el material por defecto

            var light = new GameObject("Haz").AddComponent<Light>();
            light.transform.SetParent(body.transform, false);
            light.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            light.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward + Vector3.up * 0.05f);
            light.type = LightType.Spot;
            light.spotAngle = 48f;
            light.innerSpotAngle = 26f;
            light.range = 7f;
            light.intensity = 9f;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.shadows = LightShadows.Hard; // sin sombra atravesaría las paredes
            body.AddComponent<DyingTorch>().Begin(light, TorchSeconds);
        }
    }

    /// <summary>La linterna caída parpadea cada vez más y acaba muriendo. Solo presentación.</summary>
    public sealed class DyingTorch : MonoBehaviour
    {
        private Light beam;
        private float full, born, life, seed;

        public void Begin(Light light, float seconds)
        {
            beam = light;
            full = light.intensity;
            born = Time.time;
            life = seconds;
            seed = Random.value * 50f;
        }

        private void Update()
        {
            if (beam == null) return;
            float age = (Time.time - born) / life;
            if (age >= 1f)
            {
                beam.enabled = false;
                enabled = false;
                return;
            }
            float tired = Mathf.Clamp01((age - 0.35f) / 0.65f); // al principio aguanta; luego titubea cada vez más
            bool drop = Mathf.PerlinNoise(Time.time * (6f + tired * 18f), seed) < 0.1f + tired * 0.45f;
            beam.intensity = full * (1f - tired * 0.6f) * (drop ? 0.08f : 1f) * Dread.TorchFactor(transform.position, seed);
        }
    }
}

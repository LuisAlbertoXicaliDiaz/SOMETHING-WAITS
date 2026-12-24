using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Donde una criatura derriba a alguien queda sangre arrastrada. Lo ve todo el mundo; es presentación local a partir del derribo que ya se replica.
    /// </summary>
    public static class CaptureTrail
    {
        private const int MaxTrails = 3;
        private static readonly Queue<GameObject> Trails = new();
        private static Material pool, smear;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Hook()
        {
            Trails.Clear();
            pool = smear = null;
            PlayerVitals.Changed -= OnChanged;
            PlayerVitals.Changed += OnChanged;
        }

        private static void OnChanged(PlayerVitals vitals, bool downed)
        {
            if (!downed || vitals == null) return;
            Vector3 at = vitals.transform.position;
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out var hit, 2.5f, ~((1 << 1) | (1 << 2)), QueryTriggerInteraction.Ignore)) at = hit.point;
            foreach (var t in Trails) if (t != null && Vector3.Distance(t.transform.position, at) < 1.5f) return;
            FindMaterials();
            var root = new GameObject("Rastro_Captura");
            root.transform.position = at;
            float yaw = vitals.transform.eulerAngles.y + 180f;
            if (smear != null) Decal(root.transform, smear, new Vector3(0f, 0.012f, -0.9f), yaw, new Vector2(1.1f, 2.6f));
            if (pool != null) Decal(root.transform, pool, new Vector3(0.1f, 0.014f, 0.1f), yaw + 37f, new Vector2(1.3f, 1.2f));
            Trails.Enqueue(root);
            while (Trails.Count > MaxTrails)
            {
                var old = Trails.Dequeue();
                if (old != null) Object.Destroy(old);
            }
        }

        /// <summary>Las calcas de sangre del laboratorio.</summary>
        private static void FindMaterials()
        {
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
    }
}

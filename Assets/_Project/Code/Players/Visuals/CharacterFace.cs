using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Ojos del personaje: parpadea, mira a quien tiene delante y, si no hay nadie, pasea la vista. Solo de cerca y solo presentación:
    /// las formas (Parpadeo, MiradaX, MiradaY, Cejas) vienen en el modelo detallado (ArtSource/Characters/Comun/acabado.py).
    /// </summary>
    [DefaultExecutionOrder(120)] // después del esqueleto
    public sealed class CharacterFace : MonoBehaviour
    {
        /// <summary>Giro de los ojos con la forma al 100 %, en grados.</summary>
        private const float FullYaw = 24f, FullPitch = 18f, Near = 9f, Meet = 4.5f;

        private SkinnedMeshRenderer face;
        private CharacterAnimator body;
        private PlayerVitals vitals;
        private int blink = -1, sideways, upward, brows;
        private float nextBlink, blinkAt = -1f, nextGlance, brow;
        private Vector2 look, wanted;

        /// <summary>Cuánto tiene cerrados los párpados (0 a 1).</summary>
        public float Closed { get; private set; }

        private void Awake()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || r.sharedMesh.blendShapeCount == 0) continue;
                face = r;
                blink = Find("Parpadeo"); sideways = Find("MiradaX"); upward = Find("MiradaY"); brows = Find("Cejas");
            }
            body = GetComponentInParent<CharacterAnimator>(true);
            vitals = GetComponentInParent<PlayerVitals>(true);
            nextBlink = Random.Range(0.5f, 4f);
            if (blink < 0) enabled = false;
        }

        private int Find(string shape)
        {
            for (int i = 0; i < face.sharedMesh.blendShapeCount; i++) if (face.sharedMesh.GetBlendShapeName(i).EndsWith(shape, System.StringComparison.Ordinal)) return i;
            return -1;
        }

        private void LateUpdate()
        {
            if (body == null || !face.isVisible) return;
            var cam = SomethingWaits.World.ActiveCameraCache.Get(); // en las cinemáticas, la de cine
            Transform head = body.Bone(CharacterBone.Head);
            if (cam != null && (cam.transform.position - head.position).sqrMagnitude > Near * Near) return;
            float now = Time.time, dt = Time.deltaTime;

            bool dead = vitals != null && vitals.IsDead, hurt = vitals != null && vitals.IsDowned;
            if (now > nextBlink)
            {
                blinkAt = now;
                nextBlink = now + (Random.value < 0.15f ? 0.28f : Random.Range(2.2f, 6.5f));
            }
            float t = (now - blinkAt) / 0.16f;
            float lids = dead ? 0.92f : Mathf.Max(hurt ? 0.45f : 0f, blinkAt >= 0f && t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f);
            Closed = Mathf.MoveTowards(Closed, lids, dt * 16f);

            if (now > nextGlance)
            {
                nextGlance = now + Random.Range(0.7f, 2.8f);
                wanted = Random.value < 0.45f ? Vector2.zero : new Vector2(Random.Range(-15f, 15f), Random.Range(-7f, 5f));
            }
            Vector2 to = dead ? Vector2.zero : Someone(head) ?? wanted;
            look = Vector2.Lerp(look, to, 1f - Mathf.Exp(-28f * dt)); // los ojos saltan, no resbalan
            brow = Mathf.MoveTowards(brow, hurt || body.Doing is IdleGesture.LookBehind or IdleGesture.LookAround ? 0.7f : 0f, dt * 3f);

            Apply(blink, Closed);
            Apply(sideways, -look.x / FullYaw); // la forma mira a la izquierda del personaje
            Apply(upward, look.y / FullPitch);
            Apply(brows, brow);
        }

        /// <summary>El compañero vivo más cercano que tenga casi delante: se le mira a los ojos.</summary>
        private Vector2? Someone(Transform head)
        {
            Vector2? best = null;
            float nearest = Meet;
            foreach (var prey in PreyRegistryBodies())
            {
                Vector3 at = head.InverseTransformPoint(prey);
                float d = at.magnitude;
                if (d < 0.4f || d > nearest || at.z <= 0f) continue;
                float yaw = Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg, pitch = Mathf.Atan2(at.y, at.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(yaw) > 32f || Mathf.Abs(pitch) > 24f) continue;
                nearest = d;
                best = new Vector2(Mathf.Clamp(yaw, -20f, 20f), Mathf.Clamp(pitch, -14f, 14f));
            }
            return best;
        }

        private System.Collections.Generic.IEnumerable<Vector3> PreyRegistryBodies()
        {
            foreach (var other in World.PreyRegistry.All)
                if (other is PlayerVitals v && v != vitals && v != null && !v.IsDead && v.TryGetComponent(out HandRig hands)) yield return hands.Pivot.position;
        }

        private void Apply(int shape, float amount)
        {
            if (shape >= 0) face.SetBlendShapeWeight(shape, amount * 100f);
        }
    }
}

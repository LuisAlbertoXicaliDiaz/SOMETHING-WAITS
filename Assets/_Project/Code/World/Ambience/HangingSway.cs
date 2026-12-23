using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.World
{
    /// <summary>
    /// Balanceo de canales colgadas en la cámara frigorífica (Parte 3):
    /// solo se mueven cuando pasa cerca un jugador o una criatura real, nunca solas.
    /// Solo presentación local.
    /// </summary>
    public sealed class HangingSway : MonoBehaviour
    {
        [SerializeField, Min(0.2f)] private float triggerRadius = 1.45f;
        [SerializeField, Min(1f)] private float maxAngle = 14f;
        [SerializeField, Min(0.5f)] private float frequency = 2.6f;
        [SerializeField, Min(0.2f)] private float damping = 1.6f;

        private static readonly Collider[] Hits = new Collider[12];
        private Quaternion restRotation;
        private Vector3 cachedPos;
        private Vector3 swayAxis = Vector3.forward;
        private float amplitude;
        private float phase;
        private float nextCheck;

        private void Awake()
        {
            restRotation = transform.localRotation;
            cachedPos = transform.position;
        }

        private void Update()
        {
            float now = Time.time;
            if (now >= nextCheck)
            {
                nextCheck = now + 0.14f;
                var cam = ActiveCameraCache.Get();
                if (amplitude <= 0.05f && cam != null && (cachedPos - cam.transform.position).sqrMagnitude > 24f * 24f)
                {
                    nextCheck = now + 0.4f;
                    return;
                }
                Vector3 probe = cachedPos + Vector3.down * 0.9f;
                int n = Physics.OverlapSphereNonAlloc(probe, triggerRadius, Hits, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = Hits[i];
                    if (c == null) continue;
                    bool isActor = c is CharacterController || c.GetComponentInParent<NavMeshAgent>() != null;
                    if (!isActor) continue;
                    Vector3 push = probe - c.transform.position;
                    push.y = 0f;
                    if (push.sqrMagnitude > 0.001f)
                        swayAxis = Vector3.Cross(Vector3.up, push.normalized);
                    amplitude = maxAngle;
                    break;
                }
            }

            if (amplitude <= 0.05f)
            {
                if (amplitude > 0f)
                {
                    amplitude = 0f;
                    transform.localRotation = restRotation;
                }
                return;
            }

            phase += Time.deltaTime * frequency * Mathf.PI * 2f;
            amplitude = Mathf.MoveTowards(amplitude, 0f, Time.deltaTime * damping * maxAngle * 0.35f);
            transform.localRotation = restRotation * Quaternion.AngleAxis(Mathf.Sin(phase) * amplitude, swayAxis);
        }
    }
}

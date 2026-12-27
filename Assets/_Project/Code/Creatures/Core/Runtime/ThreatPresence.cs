using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Informa al jugador local de lo cerca que está el peligro (latido y viñeta). Solo presentación.</summary>
    [RequireComponent(typeof(CreatureAgent))]
    public sealed class ThreatPresence : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float calmDistance = 9f;
        [SerializeField, Min(1f)] private float huntDistance = 18f;

        private CreatureAgent agent;

        private void Awake()
        {
            agent = GetComponent<CreatureAgent>();
            agent.Acted += OnActed;
        }

        private void OnDestroy() => agent.Acted -= OnActed;

        private void OnActed(CreatureAction action)
        {
            if (action == CreatureAction.Smother) Dread.Smother(transform.position, agent.Definition.SmotherRadius, agent.Definition.SmotherSeconds);
        }

        private void Update()
        {
            if (agent.State == CreatureState.Stalk && agent.Definition.HidesWhileStalking) return;
            var nm = NetworkManager.Singleton;
            var body = nm != null ? nm.LocalClient?.PlayerObject : null;
            if (!agent.IsInDuct) Dread.Report(transform.position);
            if (body == null || (body.TryGetComponent(out IVitals vitals) && vitals.IsDead)) return;
            bool hunting = agent.State is CreatureState.Alert or CreatureState.Chase or CreatureState.Attack or CreatureState.Recover or CreatureState.Pounce;
            float reach = hunting ? huntDistance : calmDistance;
            Vector3 apart = body.transform.position - transform.position;
            apart.y *= 2.2f; // en otra planta
            float near = agent.IsInDuct ? 0f : 1f - Mathf.Clamp01(apart.magnitude / reach);
            if (!agent.IsInDuct) ThreatSense.ReportDistance(apart.magnitude);
            ThreatSense.Report(hunting ? Mathf.Clamp01(near * 1.4f) : near * (agent.State is CreatureState.Inspect or CreatureState.Frozen ? 0.95f : 0.6f));
        }
    }
}

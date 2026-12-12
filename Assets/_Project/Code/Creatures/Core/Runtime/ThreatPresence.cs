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

        private void Awake() => agent = GetComponent<CreatureAgent>();

        private void Update()
        {
            var nm = NetworkManager.Singleton;
            var body = nm != null ? nm.LocalClient?.PlayerObject : null;
            if (body == null) return;
            bool hunting = agent.State is CreatureState.Alert or CreatureState.Chase or CreatureState.Attack or CreatureState.Recover;
            float reach = hunting ? huntDistance : calmDistance;
            float near = 1f - Mathf.Clamp01(Vector3.Distance(body.transform.position, transform.position) / reach);
            ThreatSense.Report(hunting ? Mathf.Clamp01(near * 1.4f) : near * 0.6f);
        }
    }
}

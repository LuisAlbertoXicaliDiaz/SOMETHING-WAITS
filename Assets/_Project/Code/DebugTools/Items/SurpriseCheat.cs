using System.Collections.Generic;
using System.Linq;
using SomethingWaits.Missions;
using SomethingWaits.Players;
using SomethingWaits.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace SomethingWaits.DebugTools
{
    /// <summary>
    /// Atajos de prueba de la misión sorpresa (usuario, 2027-01-01). Solo host; las teclas las lee <see cref="AllItemsCheat"/>.
    /// F4 trae sus piezas delante; F8 devuelve la luz y, con cada pulsación, lleva al siguiente sitio donde se hace algo.
    /// </summary>
    public static class SurpriseCheat
    {
        private const float Reach = 2.1f;
        private static SurpriseMission last;
        private static int next;

        /// <summary>Las piezas que falten por coger, delante del jugador y más allá de los objetos. Devuelve cuántas.</summary>
        public static int ServerBringPieces(Transform body)
        {
            var mission = SurpriseMission.Active;
            if (mission == null || !mission.IsServer || !mission.IsActiveMission) return 0;
            var spots = Object.FindObjectsByType<PieceSpot>().Where(s => s.IsSpawned && s.IsAvailable && !mission.Has(s.Piece)).ToArray();
            Vector3 forward = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            Vector3 chest = body.position + Vector3.up;
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, (i - (spots.Length - 1) * 0.5f) * 24f, 0f) * forward;
                float reach = Reach;
                if (Physics.SphereCast(chest, 0.2f, dir, out var wall, Reach, ~0, QueryTriggerInteraction.Ignore) && !wall.collider.transform.IsChildOf(body))
                    reach = Mathf.Max(0.5f, wall.distance - 0.2f);
                Vector3 at = chest + dir * reach;
                if (Physics.Raycast(at, Vector3.down, out var floor, 3f, ~0, QueryTriggerInteraction.Ignore)) at = floor.point;
                else at.y = body.position.y;
                spots[i].ServerBring(at);
            }
            return spots.Length;
        }

        /// <summary>Devuelve la luz y lleva al siguiente sitio. El texto dice qué ha pasado.</summary>
        public static string ServerNext(NetworkObject player)
        {
            if (LabMission.Instance == null) return "Prueba: aquí no hay misión";
            if (!LabMission.Instance.IsPowered) LabMission.Instance.ServerForcePower();
            if (IntroSequence.IsPlaying) return "Prueba: luz devuelta · pulsa F8 otra vez cuando acabe la introducción";
            var mission = SurpriseMission.Active;
            if (mission == null || !mission.IsActiveMission) return "Prueba: luz devuelta · esta partida no tiene misión sorpresa";
            if (mission != last) (last, next) = (mission, 0);
            var places = Places(mission);
            if (places.Count == 0) return "Prueba: luz devuelta";
            var (name, target) = places[next++ % places.Count];
            return MoveTo(player, target) ? $"Prueba: {SurpriseRules.TitleOf(mission.Kind)} · {name}" : $"Prueba: no hay sitio libre junto a {name}";
        }

        private static List<(string, Transform)> Places(SurpriseMission mission)
        {
            var list = new List<(string, Transform)>();
            void Add<T>(string name) where T : Component
            {
                if (Object.FindAnyObjectByType<T>() is { } found) list.Add((name, found.transform));
            }
            switch (mission)
            {
                case TruckRepair:
                    Add<BatteryCharger>("cargador de la batería");
                    Add<TruckMount>("camioneta");
                    break;
                case DistressMission:
                    Add<DistressRadio>("radio");
                    foreach (var b in Object.FindObjectsByType<DistressBreaker>().OrderBy(b => b.Index)) list.Add(($"interruptor {b.Index + 1} de 3", b.transform));
                    break;
                case PressureMission:
                    foreach (var v in Object.FindObjectsByType<PressureHandle>().GroupBy(h => h.Valve).OrderBy(g => g.Key)) list.Add(("válvula de " + PressureMission.RoomOf(v.Key), v.First().transform));
                    Add<PressureCaller>("manómetro y avisadores");
                    break;
                case TransferMission transfer:
                    if (!transfer.IsFree && transfer.Anchor != null) list.Add(("anclaje de la cápsula", transfer.Anchor.transform));
                    else if (transfer.Capsule != null && transfer.State != CapsuleState.Carried) list.Add(("cápsula", transfer.Capsule.transform));
                    if (transfer.Stand != null) list.Add(("base de la cápsula", transfer.Stand));
                    break;
            }
            return list;
        }

        /// <summary>De pie junto a algo, mirándolo: primero por delante (−Z) y, si no cabe, por los lados.</summary>
        private static bool MoveTo(NetworkObject player, Transform target)
        {
            Vector3 front = Vector3.ProjectOnPlane(-target.forward, Vector3.up).normalized;
            if (front.sqrMagnitude < 0.01f) front = Vector3.back;
            foreach (float away in new[] { 1f, 1.4f, 1.9f })
                foreach (float turn in new[] { 0f, 40f, -40f, 90f, -90f, 180f })
                {
                    Vector3 from = target.position + Vector3.up * 0.3f + Quaternion.Euler(0f, turn, 0f) * front * away;
                    if (!Physics.Raycast(from, Vector3.down, out var floor, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!NavMesh.SamplePosition(floor.point, out var hit, 0.4f, NavMesh.AllAreas)) continue;
                    Vector3 to = hit.position + Vector3.up * 0.05f;
                    Vector3 look = Vector3.ProjectOnPlane(target.position - to, Vector3.up);
                    if (look.sqrMagnitude > 0.01f) player.transform.rotation = Quaternion.LookRotation(look);
                    if (player.TryGetComponent(out ServerMovementGuard guard)) guard.ServerAcceptTeleport(to);
                    player.GetComponent<PlayerMotor>().TeleportOwner(to);
                    return true;
                }
            return false;
        }
    }
}

using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Tracker
{
    /// <summary>El Rastreador se echa a la cara con la boca abierta, sacudiendo la cabeza.</summary>
    public sealed class TrackerJumpscare : CreatureJumpscare
    {
        private const float FaceDistance = 0.54f; // del ojo a la base del cráneo: el hocico sobresale

        [SerializeField] private TrackerAnimator animator;

        protected override AudioClip Roar => TrackerSounds.Roar;
        protected override AudioClip Scream => TrackerSounds.Scare;

        private static readonly float[] StalkAt = { 0.56f, 0.76f, 0.95f, 1.04f, 1.24f, 1.43f };
        private static readonly float[] StalkX = { 0f, 0.13f, 0f, 0f, -0.13f, 0f }, StalkRoll = { 0f, -24f, 0f, 0f, 20f, 0f };

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press);
            // La cabeza se planta delante de los ojos; el resto del cuerpo la acompaña.
            Transform hips = animator.Bone(TrackerBone.Hips), head = animator.Bone(TrackerBone.Head), jaw = animator.Bone(TrackerBone.Jaw);
            // Sacude la cabeza como un perro con una presa, se aparta a un lado y vuelve a tirarse a morder, tres veces.
            float slam = Slam(t), sway = Path(t, StalkAt, StalkX);
            float shake = 16f * Mathf.Sin(t * 26f) * Mathf.Clamp01((t - 0.24f) / 0.08f) * (1f - Mathf.Clamp01(Mathf.Abs(slam)));
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-6f - 14f * slam + jitter.y * 160f, shake - 30f * sway + jitter.x * 150f, 7f * Mathf.Sin(t * 21f) + 0.3f * shake + Path(t, StalkAt, StalkRoll));
            Vector3 place = eye.position + eye.forward * (Mathf.Lerp(1.4f, FaceDistance, rush) - 0.04f * press - 0.10f * slam) + eye.right * sway + eye.up * (0.03f - 0.06f * Mathf.Max(0f, slam)) + eye.rotation * jitter;
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(place + turn * (hips.position - head.position), turn * hips.rotation);
            float wide = Mathf.Lerp(10f, 42f, Mathf.Clamp01((t - 0.08f) / 0.12f)) + 14f * Mathf.Max(0f, slam);
            float bite = 36f * Bites(t, 0.60f, 4.5f) * (1f - Mathf.Clamp01(Mathf.Abs(slam)));
            jaw.rotation = head.rotation * Quaternion.Euler(wide - bite + 5f * Mathf.Sin(t * 58f), 0f, 0f);
            Claw(animator.Bone(TrackerBone.LeftUpperArm), animator.Bone(TrackerBone.LeftForearm), animator.Bone(TrackerBone.LeftHand), eye, new Vector3(0.42f, -0.22f, 0.50f), t, 0.42f);
            Claw(animator.Bone(TrackerBone.RightUpperArm), animator.Bone(TrackerBone.RightForearm), animator.Bone(TrackerBone.RightHand), eye, new Vector3(-0.42f, -0.22f, 0.50f), t, 0.90f);
        }
    }
}

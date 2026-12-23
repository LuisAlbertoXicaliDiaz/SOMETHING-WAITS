using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Goat
{
    /// <summary>Los cuernos llegan primero, con la cabeza gacha; la levanta y bala con la boca abierta de más.</summary>
    public sealed class GoatJumpscare : CreatureJumpscare
    {
        [SerializeField] private GoatAnimator animator;

        protected override AudioClip Roar => GoatSounds.Roar;
        protected override AudioClip Scream => GoatSounds.Scream;
        protected override Color Glare => new Color(1.25f, 0.98f, 0.80f);
        protected override Vector3 GlareAt => new(0.05f, -0.24f, -0.06f);

        /// <summary>El hocico es largo: con menos, el cuerpo quedaría cortado a trozos.</summary>
        protected override float Depth => 1.12f;

        private static readonly float[] ButtAt = { 0.30f, 0.46f, 0.54f, 0.76f, 0.94f, 1.02f, 1.22f, 1.42f, 1.50f };
        // Agacha los cuernos justo antes de cada golpe y levanta el morro al darlo.
        private static readonly float[] ButtBow = { 0f, 44f, -16f, 0f, 46f, -18f, 0f, 50f, -22f }, ButtX = { 0f, 0f, 0f, 0.14f, 0f, 0f, -0.14f, 0f, 0f };

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press);
            Transform hips = animator.Bone(GoatBone.Hips), head = animator.Bone(GoatBone.Head);
            float slam = Slam(t), bow = Mathf.Lerp(58f, -10f, Mathf.SmoothStep(0f, 1f, (t - 0.10f) / 0.18f)) + Path(t, ButtAt, ButtBow);
            // Topa tres veces y entre topetazos bala sacudiendo la cabeza de lado a lado.
            float shake = 16f * Mathf.Sin(t * 33f) * Mathf.Clamp01((t - 0.56f) / 0.08f) * (1f - Mathf.Clamp01(Mathf.Abs(slam) * 1.4f)), sway = Path(t, ButtAt, ButtX);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(bow + jitter.x * 130f, 5f + shake - 90f * sway + jitter.z * 130f, 8f + 0.6f * shake + 130f * sway + jitter.y * 130f);
            Quaternion by = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + by * (hips.position - head.position), by * hips.rotation);
            Vector3 face = head.position + head.rotation * new Vector3(0f, -0.02f, 0.21f);
            hips.position += eye.position + eye.forward * (Mathf.Lerp(Mathf.Lerp(1.5f, 0.54f, rush), 0.44f, press) - 0.10f * slam) + eye.right * sway + eye.rotation * jitter - face;
            float bleat = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 13f));
            animator.OpenJaw(Mathf.Clamp01((t - 0.20f) / 0.12f) * bleat * (1f + 0.12f * Mathf.Sin(t * 61f) + 0.3f * Mathf.Max(0f, slam)));
            Claw(animator.Bone(GoatBone.LeftUpperArm), animator.Bone(GoatBone.LeftForearm), animator.Bone(GoatBone.LeftHand), eye, new Vector3(0.40f, -0.14f, 0.55f), t, 0.62f);
            Claw(animator.Bone(GoatBone.RightUpperArm), animator.Bone(GoatBone.RightForearm), animator.Bone(GoatBone.RightHand), eye, new Vector3(-0.40f, -0.06f, 0.55f), t, 0.56f);
        }
    }
}

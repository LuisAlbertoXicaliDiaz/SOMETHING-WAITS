using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Swine
{
    /// <summary>Primero la careta quieta y ladeada, con los dos agujeros mirándote. Luego se abre hasta donde no debería y chilla.</summary>
    public sealed class SwineJumpscare : CreatureJumpscare
    {
        [SerializeField] private SwineAnimator animator;

        protected override AudioClip Roar => SwineSounds.Roar;
        protected override AudioClip Scream => SwineSounds.Scream;
        protected override Color Glare => new Color(1.15f, 0.98f, 0.86f);
        protected override Vector3 GlareAt => new(0.10f, 0.20f, -0.04f);
        protected override float Depth => 1.25f;

        private static readonly float[] At = { 0f, 0.34f, 0.44f, 0.72f, 0.92f, 1.20f, 1.40f, 1.60f };
        private static readonly float[] Tilt = { 24f, 26f, -10f, -18f, 14f, 22f, -12f, 6f }, Bow = { 10f, 12f, -16f, -6f, -20f, -4f, -22f, -14f };

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press);
            Transform hips = animator.Bone(SwineBone.Hips), head = animator.Bone(SwineBone.Head);
            float slam = Slam(t), open = Snap(t, 0.34f, 0.09f), quake = open * 5f * Mathf.Sin(t * 57f);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(Path(t, At, Bow) + jitter.x * 110f, quake + jitter.z * 110f, Path(t, At, Tilt) + jitter.y * 110f);
            Quaternion by = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + by * (hips.position - head.position), by * hips.rotation);
            // Punto medio de la cara: entre los ojos y la jeta.
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.045f, 0.24f);
            hips.position += eye.position + eye.forward * (Mathf.Lerp(Mathf.Lerp(1.4f, 0.52f, rush), 0.42f, press) - 0.09f * slam) + eye.rotation * jitter * (0.4f + 0.6f * open) - face;
            animator.OpenJaw(open * (0.92f + 0.08f * Mathf.Sin(t * 67f) + 0.25f * Mathf.Max(0f, slam)));
            Claw(animator.Bone(SwineBone.LeftUpperArm), animator.Bone(SwineBone.LeftForearm), animator.Bone(SwineBone.LeftHand), eye, new Vector3(0.40f, -0.12f, 0.52f), t, 0.46f);
            Claw(animator.Bone(SwineBone.RightUpperArm), animator.Bone(SwineBone.RightForearm), animator.Bone(SwineBone.RightHand), eye, new Vector3(-0.44f, 0.02f, 0.56f), t, 0.62f);
        }
    }
}

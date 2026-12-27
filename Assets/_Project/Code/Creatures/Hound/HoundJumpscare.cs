using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>La sonrisa quieta y ladeada, con los dos ojos rojos. Luego la boca se abre entera, con las patas encima, y suelta el grito.</summary>
    public sealed class HoundJumpscare : CreatureJumpscare
    {
        [SerializeField] private HoundAnimator animator;

        protected override AudioClip Roar => HoundSounds.Roar;
        protected override AudioClip Scream => HoundSounds.Scream;
        protected override Color Glare => new(1f, 0.62f, 0.52f);
        protected override Vector3 GlareAt => new(0.16f, 0.24f, -0.02f);
        protected override float Depth => 1.3f;

        private static readonly float[] At = { 0f, 0.30f, 0.44f, 0.70f, 0.92f, 1.20f, 1.42f, 1.65f };
        private static readonly float[] Tilt = { 20f, 26f, -8f, -20f, 12f, 24f, -14f, 8f }, Bow = { 4f, 6f, -12f, -2f, -14f, 0f, -16f, -6f };

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            // El gesto de Blender: 0,62 s de sonrisa; aquí casi entra gritando.
            animator.EyesOpen = animator.UpClose = true;
            animator.Hold("Susto", Mathf.Clamp(0.42f + t * 1.05f, 0f, 1.6f));
            Transform hips = animator.Bone("Hips"), head = animator.Head;
            Vector3 jitter = Jitter(t, press);
            float slam = Slam(t), open = Snap(t, 0.30f, 0.10f), quake = open * 4f * Mathf.Sin(t * 57f);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(Path(t, At, Bow) + jitter.x * 110f, quake + jitter.z * 110f, Path(t, At, Tilt) + jitter.y * 110f);
            Quaternion by = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + by * (hips.position - head.position), by * hips.rotation);
            // Punto medio de la cara: entre los ojos y la boca, que al abrirse baja.
            Vector3 face = head.position + head.rotation * new Vector3(0f, Mathf.Lerp(-0.01f, -0.06f, open), 0.16f);
            hips.position += eye.position + eye.forward * (Mathf.Lerp(Mathf.Lerp(1.1f, 0.33f, rush), 0.27f, press) - 0.05f * slam) + eye.rotation * jitter * (0.4f + 0.6f * open) - face;
            Claw(animator.Bone("LeftUpperArm"), animator.Bone("LeftForearm"), animator.Bone("LeftHand"), eye, new Vector3(0.20f, -0.10f, 0.17f), t, 0.42f);
            Claw(animator.Bone("RightUpperArm"), animator.Bone("RightForearm"), animator.Bone("RightHand"), eye, new Vector3(-0.21f, -0.06f, 0.18f), t, 0.58f);
        }
    }
}

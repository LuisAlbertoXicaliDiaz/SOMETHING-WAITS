using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Climber
{
    /// <summary>Cae delante de ti boca abajo, con los ojos a un palmo, y la cara se parte en dos.</summary>
    public sealed class ClimberJumpscare : CreatureJumpscare
    {
        [SerializeField] private ClimberAnimator animator;

        protected override AudioClip Roar => ClimberSounds.Roar;
        protected override AudioClip Scream => ClimberSounds.Scream;
        protected override Color Glare => new Color(0.50f, 0.49f, 0.50f);

        private static readonly float[] CrawlAt = { 0.56f, 0.72f, 0.94f, 1.12f, 1.26f, 1.44f };
        private static readonly float[] CrawlX = { 0f, 0.20f, 0f, 0f, -0.18f, 0f }, CrawlY = { 0f, 0.10f, 0f, 0f, -0.08f, 0f }, CrawlRoll = { 0f, 74f, 0f, 0f, -178f, -360f };

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.8f;
            Transform hips = animator.Bone(ClimberBone.Hips), head = animator.Bone(ClimberBone.Head);
            // Entra del revés y se endereza de un latigazo. Después se mueve a saltos, como una película a la que le faltan fotogramas:
            // se escurre a un lado, vuelve, y antes del último golpe da una vuelta entera sobre el cuello.
            float s = t > 0.56f ? Stutter(t, 20f) : t, slam = Slam(t);
            float roll = Mathf.Lerp(178f, 6f, Mathf.SmoothStep(0f, 1f, (t - 0.16f) / 0.16f)) + 9f * Mathf.Sin(s * 19f) * (1f - press * 0.5f) + Path(s, CrawlAt, CrawlRoll);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-4f - 10f * slam + jitter.y * 140f, jitter.x * 140f - 60f * Path(s, CrawlAt, CrawlX), roll);
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + turn * (hips.position - head.position), turn * hips.rotation);
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.02f, 0.14f);
            float away = Mathf.Lerp(Mathf.Lerp(1.2f, 0.46f, rush), 0.38f, press) - 0.11f * slam;
            hips.position += eye.position + eye.forward * away + eye.right * Path(s, CrawlAt, CrawlX) + eye.up * Path(s, CrawlAt, CrawlY) + eye.rotation * jitter - face;
            float open = Mathf.Clamp01((t - 0.30f) / 0.12f) * (0.90f + 0.12f * Mathf.Sin(t * 61f) + 0.2f * Mathf.Max(0f, slam));
            animator.OpenMouth(open * (1f - 0.6f * Bites(t, 0.62f, 3.6f)) + 0.04f);
            Claw(animator.Bone(ClimberBone.LeftUpperArm), animator.Bone(ClimberBone.LeftForearm), animator.Bone(ClimberBone.LeftHand), eye, new Vector3(0.33f, 0.02f, 0.40f), t, 0.36f);
            Claw(animator.Bone(ClimberBone.RightUpperArm), animator.Bone(ClimberBone.RightForearm), animator.Bone(ClimberBone.RightHand), eye, new Vector3(-0.33f, 0.08f, 0.40f), t, 0.44f);
        }
    }
}

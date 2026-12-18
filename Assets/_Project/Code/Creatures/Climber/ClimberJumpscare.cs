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

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.8f;
            Transform hips = animator.Bone(ClimberBone.Hips), head = animator.Bone(ClimberBone.Head);
            // Entra del revés y se endereza de un latigazo.
            // Después, se mueve a saltos, como una película a la que le faltan fotogramas, y el cuello cruje dos veces.
            float s = t > 0.35f ? Stutter(t, 11f) : t;
            float roll = Mathf.Lerp(178f, 6f, Mathf.SmoothStep(0f, 1f, (t - 0.16f) / 0.16f)) + 9f * Mathf.Sin(s * 19f) * (1f - press * 0.5f)
                + 25f * Twitch(t, 0.58f, 0.10f) - 30f * Twitch(t, 1.02f, 0.10f);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-4f + jitter.y * 140f, jitter.x * 140f, roll);
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + turn * (hips.position - head.position), turn * hips.rotation);
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.02f, 0.14f);
            float away = Mathf.Lerp(Mathf.Lerp(1.2f, 0.42f, rush), 0.30f, press);
            hips.position += eye.position + eye.forward * away + eye.rotation * jitter - face;
            float open = Mathf.Clamp01((t - 0.30f) / 0.12f) * (0.95f + 0.12f * Mathf.Sin(t * 61f));
            animator.OpenMouth(open * (1f - 0.5f * Bites(s, 0.80f, 2.5f)) + 0.04f);
        }
    }
}

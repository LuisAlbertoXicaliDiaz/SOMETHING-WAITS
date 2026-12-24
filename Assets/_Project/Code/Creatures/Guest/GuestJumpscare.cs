using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Guest
{
    /// <summary>El Huésped aparece muy cerca, quieto y ladeado, sonriendo; y entonces se le descuelga la mandíbula.</summary>
    public sealed class GuestJumpscare : CreatureJumpscare
    {
        [SerializeField] private GuestAnimator animator;

        protected override AudioClip Roar => GuestSounds.Roar;
        protected override AudioClip Scream => GuestSounds.Scream;
        protected override Color Glare => new Color(0.92f, 0.95f, 1f);

        private static readonly float[] SlideAt = { 0.56f, 0.62f, 0.92f, 1.00f, 1.10f, 1.40f };
        private static readonly float[] SlideX = { 0f, 0.05f, 0.09f, -0.03f, -0.08f, 0f }, SlideRoll = { 0f, -40f, -52f, 34f, 58f, 176f };

        /// <summary>Mordiscos: 1 con los colmillos cerrados. Mientras embiste no cierra, para que se vea la boca entera.</summary>
        private static float Chew(float t, float slam) => Bites(t, 0.30f, 4.2f) * (1f - Mathf.Clamp01(slam * 1.6f));

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.7f;
            Transform hips = animator.Bone(GuestBone.Hips), head = animator.Bone(GuestBone.Head), jaw = animator.Bone(GuestBone.Jaw);
            // El cuello se le rompe a chasquidos: a un lado, al otro, y sigue girando hasta quedar del revés, sin dejar de mirarte.
            float slam = Slam(t);
            float roll = Mathf.Lerp(8f, 20f, Mathf.SmoothStep(0f, 1f, t / 0.5f)) + Path(t, SlideAt, SlideRoll) + 9f * Twitch(t, 1.28f, 0.10f) + jitter.y * 130f;
            float nod = 14f * Twitch(t, 0.34f, 0.14f) - 10f * slam + 7f * Chew(t, slam);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(4f + nod + jitter.x * 120f, 80f * Path(t, SlideAt, SlideX) + jitter.z * 120f, roll);
            Quaternion turn = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(hips.position, turn * hips.rotation);
            // El centro de la cara queda en el eje de la vista.
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.15f, 0.10f);
            Vector3 place = eye.position + eye.forward * (Mathf.Lerp(Mathf.Lerp(1.4f, 0.38f, rush), 0.32f, press) - 0.09f * slam) + eye.right * Path(t, SlideAt, SlideX) + eye.rotation * jitter;
            hips.position += place - face;
            // La mandíbula se descuelga hasta separar las dos filas de colmillos, muerde al aire y se abre del todo en cada golpe.
            float drop = (Mathf.Lerp(4f, 40f, Mathf.Clamp01((t - 0.10f) / 0.16f)) + 12f * Mathf.Max(0f, slam)) * (1f - 0.94f * Chew(t, slam));
            jaw.rotation = head.rotation * Quaternion.Euler(Mathf.Max(0f, drop) + 4f * Mathf.Sin(t * 70f) + 2f * Mathf.Sin(t * 113f), 4f * Mathf.Sin(t * 9f), 0f);
            Claw(animator.Bone(GuestBone.LeftUpperArm), animator.Bone(GuestBone.LeftForearm), animator.Bone(GuestBone.LeftHand), eye, new Vector3(0.34f, -0.05f, 0.42f), t, 0.40f);
            Claw(animator.Bone(GuestBone.RightUpperArm), animator.Bone(GuestBone.RightForearm), animator.Bone(GuestBone.RightHand), eye, new Vector3(-0.34f, 0.02f, 0.42f), t, 0.66f);
        }
    }
}

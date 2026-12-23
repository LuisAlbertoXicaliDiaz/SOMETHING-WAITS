using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Observer
{
    /// <summary>La cara cerrada, llena de ojos, se abre en dos delante de ti: dentro hay otro ojo.</summary>
    public sealed class ObserverJumpscare : CreatureJumpscare
    {
        [SerializeField] private ObserverAnimator animator;

        protected override AudioClip Roar => ObserverSounds.Roar;
        protected override AudioClip Scream => ObserverSounds.Scream;
        protected override Color Glare => new Color(1f, 0.88f, 0.74f);

        private static readonly float[] LookAt = { 0.56f, 0.74f, 0.96f, 1.04f, 1.24f, 1.44f };
        private static readonly float[] LookX = { 0f, -0.11f, 0f, 0f, 0.11f, 0f }, LookY = { 0f, 0.05f, 0f, 0f, -0.05f, 0f }, LookRoll = { 0f, 48f, 8f, 0f, -62f, 0f };

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.6f;
            Transform hips = animator.Bone(ObserverBone.Hips), head = animator.Bone(ObserverBone.Head);
            // Te rodea ladeando la cabeza con curiosidad y, cada vez que embiste, se abre de par en par para tragarte.
            float slam = Slam(t), tilt = -10f + 10f * Mathf.Sin(t * 5f) + Path(t, LookAt, LookRoll);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(2f - 12f * slam + jitter.y * 90f, 110f * Path(t, LookAt, LookX) + jitter.x * 90f, tilt);
            hips.rotation = facing * Quaternion.Inverse(head.rotation) * hips.rotation;
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.12f, 0.06f);
            float away = Mathf.Lerp(Mathf.Lerp(1.4f, 0.42f, rush), 0.34f, press) - 0.10f * slam;
            hips.position += eye.position + eye.forward * away + eye.right * Path(t, LookAt, LookX) + eye.up * Path(t, LookAt, LookY) + eye.rotation * jitter - face;
            // Se cierra como una trampa al coger impulso y se abre en el golpe. Entre medias aletea.
            float open = Mathf.Clamp01((t - 0.24f) / 0.16f) * (0.80f + 0.20f * Mathf.Clamp01(slam) - 1.15f * Mathf.Max(0f, -slam) - 0.18f * Bites(t, 0.62f, 5f));
            animator.OpenFace(Mathf.Clamp01(open + 0.05f * Mathf.Sin(t * 46f)));
            Claw(animator.Bone(ObserverBone.LeftUpperArm), animator.Bone(ObserverBone.LeftForearm), animator.Bone(ObserverBone.LeftHand), eye, new Vector3(0.36f, -0.16f, 0.45f), t, 0.40f);
            Claw(animator.Bone(ObserverBone.RightUpperArm), animator.Bone(ObserverBone.RightForearm), animator.Bone(ObserverBone.RightHand), eye, new Vector3(-0.36f, -0.16f, 0.45f), t, 0.88f);
        }
    }
}

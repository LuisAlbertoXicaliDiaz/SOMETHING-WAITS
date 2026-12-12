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

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.6f;
            Transform hips = animator.Bone(ObserverBone.Hips), head = animator.Bone(ObserverBone.Head);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(2f + jitter.y * 90f, jitter.x * 90f, -10f + 5f * Mathf.Sin(t * 13f));
            hips.rotation = facing * Quaternion.Inverse(head.rotation) * hips.rotation;
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.12f, 0.06f);
            float away = Mathf.Lerp(Mathf.Lerp(1.5f, 0.46f, rush), 0.34f, press);
            hips.position += eye.position + eye.forward * away + eye.rotation * jitter - face;
            animator.OpenFace(Mathf.Clamp01((t - 0.26f) / 0.20f) * 0.92f + 0.05f * Mathf.Sin(t * 46f));
        }
    }
}

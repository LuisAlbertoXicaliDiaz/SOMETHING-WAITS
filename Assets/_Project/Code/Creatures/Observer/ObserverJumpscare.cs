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
            // Ladea la cabeza despacio, con curiosidad, y de pronto la gira de un tic.
            float tilt = -10f + 14f * Mathf.Sin(t * 5f) + 18f * Twitch(t, 0.50f, 0.12f) - 12f * Twitch(t, 1.20f, 0.12f);
            float glance = 11f * Twitch(t, 0.82f, 0.10f);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(2f + jitter.y * 90f, glance + jitter.x * 90f, tilt);
            hips.rotation = facing * Quaternion.Inverse(head.rotation) * hips.rotation;
            Vector3 face = head.position + head.rotation * new Vector3(0f, 0.12f, 0.06f);
            float away = Mathf.Lerp(Mathf.Lerp(1.4f, 0.36f, rush), 0.25f, press);
            hips.position += eye.position + eye.forward * away + eye.rotation * jitter - face;
            // La cara abierta aletea: se cierra a medias y vuelve a abrirse.
            float open = Mathf.Clamp01((t - 0.26f) / 0.20f) * 0.92f * (1f - 0.35f * Bites(t, 0.75f, 2.2f));
            animator.OpenFace(open + 0.05f * Mathf.Sin(t * 46f));
        }
    }
}

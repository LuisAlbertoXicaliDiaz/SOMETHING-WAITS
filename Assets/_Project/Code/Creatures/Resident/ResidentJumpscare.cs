using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Resident
{
    /// <summary>Asoma por un lado con la mitad de corteza, se vuelve y te brama en la cara.</summary>
    public sealed class ResidentJumpscare : CreatureJumpscare
    {
        [SerializeField] private ResidentAnimator animator;

        protected override AudioClip Roar => ResidentSounds.Roar;
        protected override AudioClip Scream => ResidentSounds.Scream;
        protected override Color Glare => new Color(0.95f, 0.82f, 0.66f);

        /// <summary>Su pecho llega hasta la cámara: la luz va más atrás que en las demás.</summary>
        protected override Vector3 GlareAt => new(0.12f, -0.20f, -0.10f);

        private static readonly float[] SwayAt = { 0.55f, 0.80f, 1.02f, 1.28f, 1.46f };
        private static readonly float[] SwayX = { 0f, -0.10f, 0f, 0.09f, 0f }, SwayRoll = { 0f, 22f, 0f, -26f, 0f };

        protected override void ShowFace(Transform eye, float rush, float press, float t)
        {
            Vector3 jitter = Jitter(t, press) * 0.9f;
            Transform hips = animator.Bone(ResidentBone.Hips), head = animator.Bone(ResidentBone.Head);
            // Llega de perfil, gira de golpe y enseña la cara entera: el ojo a un lado y la grieta al otro.
            float turn = Mathf.Lerp(-75f, FaceTurn, Mathf.SmoothStep(0f, 1f, (t - 0.10f) / 0.18f));
            float slam = Slam(t);
            // Entre embestida y embestida barre de un lado a otro, ladeándose, y brama sacudiendo la cabeza.
            float shake = 8f * Mathf.Sin(t * 31f) * Mathf.Clamp01((t - 0.60f) / 0.10f) * (1f - 0.4f * press);
            float roll = Path(t, SwayAt, SwayRoll);
            Quaternion facing = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(jitter.x * 120f - 9f * slam, turn + shake + jitter.z * 110f, roll + jitter.y * 100f) * Upright;
            Quaternion by = facing * Quaternion.Inverse(head.rotation);
            hips.SetPositionAndRotation(head.position + by * (hips.position - head.position), by * hips.rotation);
            Vector3 face = head.position + head.rotation * FaceCenter;
            Vector3 sway = eye.right * Path(t, SwayAt, SwayX) + eye.up * (0.015f * Mathf.Sin(t * 9f) + 0.03f * Mathf.Max(0f, slam));
            hips.position += eye.position + eye.forward * (Mathf.Lerp(Mathf.Lerp(1.7f, 0.54f, rush), 0.46f, press) - 0.055f * slam) + sway + eye.rotation * jitter - face;
            float open = Mathf.Clamp01((t - 0.26f) / 0.14f) * (0.85f + 0.10f * Mathf.Sin(t * 57f) + 0.25f * Mathf.Max(0f, slam));
            animator.OpenJaw(open * (1f - 0.8f * Bites(t, 0.62f, 3.4f)));
            Claw(animator.Bone(ResidentBone.LeftUpperArm), animator.Bone(ResidentBone.LeftForearm), animator.Bone(ResidentBone.LeftHand), eye, new Vector3(0.36f, -0.12f, 0.50f), t, 0.34f);
            Claw(animator.Bone(ResidentBone.RightUpperArm), animator.Bone(ResidentBone.RightForearm), animator.Bone(ResidentBone.RightHand), eye, new Vector3(-0.58f, -0.30f, 0.66f), t, 0.78f);
        }

        /// <summary>Su cabeza cuelga ladeada y con la barbilla metida: esto la endereza para que se vea la cara entera.</summary>
        private static readonly Quaternion Upright = Quaternion.Euler(-24f, 0f, 30f);
        /// <summary>Centro de la cara, entre el ojo y la grieta, en el espacio de la cabeza.</summary>
        private static readonly Vector3 FaceCenter = new(0f, -0.03f, 0.17f);
        private const float FaceTurn = 0f;
    }
}

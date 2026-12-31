using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Caer por el escopetazo de un compañero y levantarse: «Derribo» e «Incorporarse», animados en Blender (mover.py). El empujón lo pone el movimiento
    /// del jugador; aquí el cuerpo cae hacia donde lo han empujado, espera tendido lo que haga falta y se levanta a tiempo.
    /// </summary>
    public sealed partial class CharacterAnimator
    {
        private readonly MotionPose knockPose = new MotionPose();
        private float knocked;    // cuánto manda la caída en el cuerpo
        private float knockTwist; // hacia dónde cae, respecto a caer de espaldas (grados)
        private bool falling;

        /// <summary>Tirado por un escopetazo, de 0 a 1 (pruebas).</summary>
        public float Knocked => knocked;

        private void Knock(float dt)
        {
            if (vitals == null || !vitals.TryGetKnock(out float elapsed, out float left, out Vector3 push))
            {
                falling = false;
                knocked = Mathf.MoveTowards(knocked, 0f, dt / 0.10f);
                return;
            }
            if (!falling)
            {
                falling = true;
                Vector3 way = transform.InverseTransformDirection(push);
                knockTwist = push.sqrMagnitude > 0.01f ? Vector3.SignedAngle(Vector3.back, new Vector3(way.x, 0f, way.z), Vector3.up) : 0f;
            }
            MotionClip fall = motion["Derribo"], rise = motion["Incorporarse"];
            bool up = left < rise.Seconds;
            (up ? rise : fall).Sample(up ? 1f - left / rise.Seconds : elapsed / fall.Seconds, knockPose);
            // El golpe lo hace girar mientras cae; al levantarse se vuelve hacia donde miraba.
            float twist = knockTwist * Mathf.SmoothStep(0f, 1f, elapsed / 0.38f) * (up ? 1f - Mathf.SmoothStep(0f, 1f, (1f - left / rise.Seconds - 0.30f) / 0.60f) : 1f);
            Quaternion spin = Yawed(twist);
            knockPose.Hips = spin * knockPose.Hips;
            for (int b = 0; b < MotionSet.Bones; b++) knockPose.Turn[b] = spin * knockPose.Turn[b];
            knocked = Mathf.Min(Mathf.MoveTowards(knocked, 1f, dt / 0.05f), Mathf.SmoothStep(0f, 1f, left / 0.14f));
        }

        /// <summary>La linterna no se suelta: va donde vaya el puño, no donde la llevaría de pie.</summary>
        private void TorchInFall()
        {
            Vector3 restDown = (rest[(int)CharacterBone.RightHand] - rest[(int)CharacterBone.RightLowerArm]).normalized;
            Vector3 restSide = Vector3.Cross(Vector3.forward, restDown).normalized, restFront = Vector3.Cross(restDown, restSide).normalized;
            if (restFront.z < 0f) restFront = -restFront;
            Quaternion turn = bones[(int)CharacterBone.RightHand].rotation * Quaternion.LookRotation(restFront, -restDown);
            handRig.CarryInFall(bones[(int)CharacterBone.RightHand].position - turn * Vector3.up * FistReach, turn, knocked);
        }
    }
}

using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Saltar, animado en Blender: «Saltar» parado, «SaltarCorriendo» en marcha y «Aterrizar». La altura la pone el movimiento del jugador,
    /// que ya se replica; aquí se ve cuándo despega y cuándo toca suelo, igual en todos los equipos.
    /// </summary>
    public sealed partial class CharacterAnimator
    {
        private readonly MotionPose airPose = new MotionPose(), airRun = new MotionPose(), landPose = new MotionPose();
        private readonly Quaternion[] landTurn = new Quaternion[(int)CharacterBone.RightHand + 1];
        private Vector3 landHips;
        private int leapsSeen = -1;
        private float leapWait, leapFrom, airClock = -1f, air, airSpeed, airRunning, landClock = -1f, landSoft = 1f;
        private bool rightLeads, feetAloft;
        private readonly Vector3[] aloft = new Vector3[2]; // los pies en el aire, respecto al cuerpo

        /// <summary>Está en el aire por un salto (pruebas).</summary>
        public bool InAir => airClock >= 0f;

        private void ResetLeap()
        {
            landClock = -1f;
            landHips = Vector3.zero;
            for (int b = 0; b < landTurn.Length; b++) landTurn[b] = Quaternion.identity;
        }

        private void Leap(float dt, float speed, bool blocked)
        {
            int leaps = motor.Leaps;
            float y = transform.position.y;
            if (leapsSeen < 0) leapsSeen = leaps; // quien entra tarde no ve los saltos pasados
            if (leaps != leapsSeen)
            {
                leapsSeen = leaps;
                leapWait = 0.4f;
                leapFrom = y;
            }
            if (blocked) { leapWait = 0f; airClock = -1f; }
            if (leapWait > 0f)
            {
                // El aviso puede llegar antes que la subida: a los demás la posición se les suaviza.
                leapWait -= dt;
                leapFrom = Mathf.Min(leapFrom, y);
                if (y > leapFrom + 0.012f)
                {
                    leapWait = 0f;
                    airClock = 0f;
                    airRunning = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.2f, 3.0f, speed));
                    rightLeads = Local(CharacterBone.RightFoot).z > Local(CharacterBone.LeftFoot).z; // sigue por delante la pierna que ya lo estaba
                    landClock = -1f;
                }
            }
            if (airClock >= 0f)
            {
                airClock += dt;
                if ((airClock > 0.16f && OnGround()) || airClock > 5f)
                {
                    airClock = -1f;
                    landClock = 0f;
                    landSoft = 1f - 0.45f * Mathf.InverseLerp(2f, 5f, speed);
                    LandSound();
                }
            }
            air = Mathf.Clamp01(Mathf.SmoothDamp(air, airClock >= 0f ? 1f : 0f, ref airSpeed, airClock >= 0f ? 0.045f : 0.06f, 40f, dt));
            if (airClock < 0f && air < 0.002f) air = 0f;

            // El golpe de caer se suma a lo que esté haciendo: parado, andando o corriendo.
            float follow = 1f - Mathf.Exp(-40f * dt);
            var clip = motion["Aterrizar"];
            if (landClock >= 0f) landClock += dt / clip.Seconds;
            if (landClock > 1f) landClock = -1f;
            clip.Sample(landClock >= 0f ? landClock : 1f, landPose);
            var end = clip.Frames[clip.Frames.Length - 1];
            landHips = Vector3.Lerp(landHips, (landPose.Hips - end.Hips) * landSoft, follow);
            for (int b = 0; b < landTurn.Length; b++)
                landTurn[b] = Quaternion.Slerp(landTurn[b], Quaternion.Slerp(Quaternion.identity, landPose.Turn[b] * Quaternion.Inverse(end.Turn[b]), landSoft), follow);
        }

        /// <summary>Hay suelo bajo los pies.</summary>
        private bool OnGround() => Physics.Raycast(transform.position + Vector3.up * 0.25f, Vector3.down, 0.25f + 0.05f, ~0, QueryTriggerInteraction.Ignore);

        private void AddLeap(MotionPose to, float k)
        {
            if (k <= 0f) return;
            if (air > 0f)
            {
                // Si la caída es más larga que el salto (desde una caja), espera con las piernas buscando el suelo.
                float at = airClock >= 0f ? airClock / motor.Settings.JumpSeconds : 1f;
                motion["Saltar"].Sample(at, airPose);
                motion["SaltarCorriendo"].Sample(at, airRun);
                if (rightLeads) airRun.Mirror();
                // Hacia atrás o de lado no hay zancada: se salta con los pies juntos.
                MotionPose.Mix(airPose, airRun, airRunning * Mathf.Clamp01(goZ * 1.4f), airPose);
                MotionPose.Mix(to, airPose, air * k, to);
            }
            to.Hips += landHips * k;
            for (int b = 0; b < landTurn.Length; b++) to.Turn[b] = Quaternion.Slerp(Quaternion.identity, landTurn[b], k) * to.Turn[b];
        }

        /// <summary>
        /// En el aire los pies van con la pierna y viajan con el cuerpo. Guardan su postura de verdad, inclinación incluida: al despegar se suelta
        /// del suelo sin enderezarse de golpe y al caer se apoyan donde estén.
        /// </summary>
        private void CarryFeet()
        {
            if (feetAloft) for (int i = 0; i < 2; i++) feet[i].At = transform.TransformPoint(aloft[i]);
        }

        private void FeetFollowLegs(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                int foot = i == 0 ? (int)CharacterBone.LeftFoot : (int)CharacterBone.RightFoot;
                Vector3 at = bones[foot].position;
                at.y = Mathf.Max(at.y, transform.position.y + rest[foot].y);
                Quaternion turn = Quaternion.Inverse(transform.rotation) * bones[foot].rotation;
                feet[i] = new Foot
                {
                    At = at, Was = at, Speed = Vector3.ClampMagnitude((at - feet[i].Was) / dt, 8f), Bend = feet[i].Bend * Mathf.Exp(-14f * dt),
                    Yaw = transform.eulerAngles.y + turn.eulerAngles.y, Roll = Flat(turn),
                };
                aloft[i] = transform.InverseTransformPoint(at);
            }
            feetPlaced = feetAloft = true;
            walking = false;
        }

        private void LandSound()
        {
            if (feetAudio == null) return;
            // Dos pies casi a la vez, más pesados que un paso.
            feetAudio.pitch = 0.84f + 0.08f * Mathf.PerlinNoise(Time.time * 3f, 7f);
            bool leaves = LeafLitter.Covers(transform.position);
            for (int i = 0; i < 2; i++)
                feetAudio.PlayOneShot(leaves ? Recorded("bosque_paso_", 6, ProceduralSounds.Footstep(0)) : ProceduralSounds.Footstep(stepCount * 5 + i * 3), leaves ? 0.75f : 0.5f);
            stepCount++;
            if (MetalCrawlway.Covers(transform.position)) feetAudio.PlayOneShot(ProceduralSounds.DuctStep, 0.8f);
            if (ScentBreaker.Covers(transform.position)) feetAudio.PlayOneShot(Recorded("pisada_agua_", 4, ProceduralSounds.Splash), 0.9f);
        }
    }
}

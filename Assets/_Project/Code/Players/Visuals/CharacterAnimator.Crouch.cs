using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Agacharse y levantarse, animados en Blender («Agacharse» y «Levantarse»). La animación manda en cuánto ha bajado ya el cuerpo
    /// y aporta lo que una mezcla de dos posturas no tiene: el pecho que se echa encima, los brazos que equilibran y el peso que se asienta.
    /// Vale igual parado que andando, porque se suma a lo que esté haciendo.
    /// </summary>
    public sealed partial class CharacterAnimator
    {
        private readonly MotionPose dipPose = new MotionPose(), dipPlain = new MotionPose();
        private readonly Quaternion[] dipTurn = new Quaternion[(int)CharacterBone.RightHand + 1];
        private Vector3 dipHips;
        private MotionClip dip;
        private float dipTime = 1f, stoop; // parte de la animación; 0 de pie, 1 agachado

        private void ResetDip()
        {
            dip = null;
            dipHips = Vector3.zero;
            for (int b = 0; b < dipTurn.Length; b++) dipTurn[b] = Quaternion.identity;
        }

        /// <summary>Parte del recorrido de la cadera que lleva hecha la animación en ese momento.</summary>
        private float Travelled(MotionClip clip, float at)
        {
            clip.Sample(at, dipPose);
            return Mathf.InverseLerp(clip.Frames[0].Hips.y, clip.Frames[clip.Frames.Length - 1].Hips.y, dipPose.Hips.y);
        }

        private void Stoop(float dt)
        {
            bool low = motor.IsCrouching;
            var clip = motion[low ? "Agacharse" : "Levantarse"];
            if (dip == null) { dipTime = 1f; stoop = low ? 1f : 0f; } // aparece ya en su postura
            else if (dip != clip)
            {
                // Cambia de idea a medias: la otra animación sigue desde la altura a la que está.
                float done = low ? stoop : 1f - stoop;
                for (dipTime = 0f; dipTime < 1f && Travelled(clip, dipTime) < done; ) dipTime += 1f / 64f;
            }
            dip = clip;
            dipTime = Mathf.Min(1f, dipTime + dt / clip.Seconds);
            float part = dipTime >= 1f ? 1f : Travelled(clip, dipTime);
            // Un pelo de retraso: al arrepentirse a medias, el cuerpo frena antes de cambiar de sentido.
            stoop = Mathf.Lerp(stoop, low ? part : 1f - part, 1f - Mathf.Exp(-32f * dt));
            if (dipTime >= 1f && Mathf.Abs(stoop - (low ? 1f : 0f)) < 0.002f) stoop = low ? 1f : 0f;

            // Lo que la animación hace de más respecto a pasar en línea recta de una postura a la otra.
            clip.Sample(dipTime, dipPose);
            MotionPose.Mix(clip.Frames[0], clip.Frames[clip.Frames.Length - 1], part, dipPlain);
            float follow = 1f - Mathf.Exp(-32f * dt);
            dipHips = Vector3.Lerp(dipHips, dipPose.Hips - dipPlain.Hips, follow);
            for (int b = 0; b < dipTurn.Length; b++) dipTurn[b] = Quaternion.Slerp(dipTurn[b], dipPose.Turn[b] * Quaternion.Inverse(dipPlain.Turn[b]), follow);
        }

        private void AddDip(MotionPose to, float k)
        {
            if (k <= 0f) return;
            to.Hips += dipHips * k;
            for (int b = 0; b < dipTurn.Length; b++) to.Turn[b] = Quaternion.Slerp(Quaternion.identity, dipTurn[b], k) * to.Turn[b];
        }
    }
}

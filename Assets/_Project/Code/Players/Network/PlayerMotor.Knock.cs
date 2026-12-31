using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Lo que un escopetazo hace al que lo recibe (sale despedido y ve el techo) y al que lo da (el retroceso le levanta la vista).</summary>
    public sealed partial class PlayerMotor
    {
        /// <summary>Lo que frena al resbalar por el suelo (m/s²): a 4 m/s, algo más de metro y medio.</summary>
        private const float KnockBrake = 5f;
        private bool knockedNow;
        private float knockTilt, knockTiltSpeed;

        private Quaternion View
        {
            get
            {
                float move = AccessibilityPreferences.MotionScale;
                held ??= GetComponent<IHeldItem>();
                float recoil = held != null ? held.Recoil * 5.5f * move : 0f;
                float up = Mathf.Lerp(pitch, Mathf.Min(pitch, -34f), knockTilt * move); // boca arriba, por poco que mirase al suelo
                return Quaternion.Euler(Mathf.Max(up - recoil, -89f), 0f, strideRoll + 13f * knockTilt * move + recoil * 0.25f);
            }
        }

        private void UpdateKnock(float dt)
        {
            bool now = vitals != null && vitals.TryGetKnock(out _, out _, out _);
            if (now && !knockedNow && IsOwner && inside == null)
            {
                vitals.TryGetKnock(out _, out _, out Vector3 push);
                horizontalVelocity = push;
                verticalVelocity = 1.7f;
                crouchToggle.Clear();
                var ring = SoundFiles.Get("escopeta_pitido");
                if (ring != null)
                {
                    if (breathAudio == null)
                    {
                        breathAudio = gameObject.AddComponent<AudioSource>();
                        breathAudio.playOnAwake = false;
                        breathAudio.spatialBlend = 0f;
                    }
                    breathAudio.PlayOneShot(ring, 0.30f);
                }
            }
            knockedNow = now;
            float target = now && vitals.TryGetKnock(out float fell, out float left, out _) && left > 0.95f && fell > 0.06f ? 1f : 0f;
            knockTilt = Mathf.SmoothDamp(knockTilt, target, ref knockTiltSpeed, target > 0f ? 0.13f : 0.24f, 30f, Mathf.Max(dt, 1e-4f));
            if (knockTilt < 0.001f && target <= 0f) knockTilt = 0f;
        }
    }
}

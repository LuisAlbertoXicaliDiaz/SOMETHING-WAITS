using System;
using Unity.Netcode;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Gestos en reposo. Solo se ven: no hacen ruido, no ocupan las manos del juego y se cortan al moverse.</summary>
    public enum IdleGesture
    {
        None, LookAround, LookBehind, WipeForehead, RubNeck, CheckWrist, FixStrap, HandOnHip, TapTorch, RollShoulders, TouchEar, FixGlasses, CatchBreath,
    }

    /// <summary>Cuándo hace cada personaje un gesto en reposo, y cuál. El movimiento está animado en Blender.</summary>
    public sealed partial class CharacterAnimator
    {
        /// <summary>Lo propio de cada uno que decide el juego. Cómo se planta, anda y mueve los brazos va en sus animaciones (WHO, en mover.py).</summary>
        private sealed class Manner
        {
            public Vector3 Torch;            // el mismo valor que en mover.py
            public IdleGesture[] Habits;
        }

        private static readonly Manner[] Manners =
        {
            new Manner { Torch = new Vector3(0.21f, -0.44f, 0.37f),
                Habits = new[] { IdleGesture.LookAround, IdleGesture.WipeForehead, IdleGesture.HandOnHip, IdleGesture.TapTorch, IdleGesture.CheckWrist, IdleGesture.RollShoulders } },
            new Manner { Torch = new Vector3(0.17f, -0.41f, 0.35f),
                Habits = new[] { IdleGesture.LookAround, IdleGesture.CheckWrist, IdleGesture.RubNeck, IdleGesture.LookBehind, IdleGesture.FixStrap, IdleGesture.HandOnHip } },
            new Manner { Torch = new Vector3(0.18f, -0.38f, 0.33f),
                Habits = new[] { IdleGesture.LookAround, IdleGesture.RubNeck, IdleGesture.CheckWrist, IdleGesture.TapTorch, IdleGesture.LookBehind, IdleGesture.WipeForehead } },
            new Manner { Torch = new Vector3(0.23f, -0.45f, 0.40f),
                Habits = new[] { IdleGesture.LookAround, IdleGesture.LookBehind, IdleGesture.FixStrap, IdleGesture.RollShoulders, IdleGesture.WipeForehead, IdleGesture.HandOnHip } },
            new Manner { Torch = new Vector3(0.18f, -0.42f, 0.34f),
                Habits = new[] { IdleGesture.TouchEar, IdleGesture.LookAround, IdleGesture.FixGlasses, IdleGesture.TouchEar, IdleGesture.CheckWrist, IdleGesture.LookBehind } },
            new Manner { Torch = new Vector3(0.24f, -0.46f, 0.36f),
                Habits = new[] { IdleGesture.LookAround, IdleGesture.RollShoulders, IdleGesture.FixStrap, IdleGesture.HandOnHip, IdleGesture.WipeForehead, IdleGesture.TapTorch } },
            new Manner { Torch = new Vector3(0.22f, -0.45f, 0.38f),
                Habits = new[] { IdleGesture.LookAround, IdleGesture.LookBehind, IdleGesture.HandOnHip, IdleGesture.RubNeck, IdleGesture.WipeForehead, IdleGesture.CheckWrist } },
        };

        private Manner manner = Manners[0];
        private const float GestureEvery = 9f;

        private IdleGesture doing;
        private float doingTime;
        private MotionClip doingClip;
        private int doingSlot = int.MinValue;

        /// <summary>Gesto en reposo que se está haciendo.</summary>
        public IdleGesture Doing => doing;
        /// <summary>Pruebas: este gesto en vez del que toque (None: ninguno; null: lo normal).</summary>
        public IdleGesture? GestureForTests { get; set; }
        /// <summary>Hacia dónde gira la cabeza respecto al cuerpo (grados): los ojos se adelantan a ella.</summary>
        public float HeadYaw { get; private set; }

        /// <summary>Quién es, para su postura (orden de PlayerLook).</summary>
        public void SetManner(int look)
        {
            manner = Manners[Mathf.Clamp(look, 0, Manners.Length - 1)];
            if (handRig != null) handRig.SetCarry(manner.Torch);
        }

        private static bool UsesHand(IdleGesture g) => g is not (IdleGesture.None or IdleGesture.LookAround or IdleGesture.LookBehind or IdleGesture.RollShoulders);

        /// <summary>
        /// Elige gesto por turnos de unos segundos con el reloj de la partida y el número de jugador: en todos los equipos sale el mismo
        /// sin mandar nada por la red. Al moverse, usar algo o caer se corta enseguida.
        /// </summary>
        private void UpdateGesture(float dt, bool busy)
        {
            bool free = !busy && move < 0.05f && crouch < 0.05f && down <= 0f && Mathf.Abs(turnRate) < 70f && !flashlight.IsRecharging && gestureTime < 0f;
            if (free && doing == IdleGesture.None)
            {
                var net = NetworkManager.Singleton;
                ulong id = vitals != null && vitals.IsSpawned ? vitals.OwnerClientId : 0;
                double clock = (net != null && net.IsListening ? net.ServerTime.Time : Time.timeAsDouble) / GestureEvery + id * 0.37;
                int slot = (int)Math.Floor(clock);
                uint h = Hash((uint)slot * 73856093u ^ (uint)id * 19349663u);
                if (GestureForTests.HasValue) Begin(GestureForTests.Value);
                else if (effort > 0.75f) Begin(IdleGesture.CatchBreath);
                else if (slot != doingSlot && clock - slot > (h >> 8 & 255) / 255f * 0.45f)
                {
                    doingSlot = slot;
                    if ((h & 3) != 0) Begin(manner.Habits[(h >> 16) % (uint)manner.Habits.Length]);
                }
            }
            if (doing == IdleGesture.None) return;
            bool goes = free && !(UsesHand(doing) && handRig.ItemGrip != null) && !(doing == IdleGesture.TapTorch && armed < 0.9f);
            doingTime += dt;
            // Al cortarlo, el brazo vuelve con un fundido (ChooseOverlay).
            if (!goes || doingTime >= doingClip.Seconds) doing = IdleGesture.None;
        }

        private void Begin(IdleGesture g)
        {
            doing = g;
            doingClip = g == IdleGesture.None ? null : motion[g.ToString()];
            doingTime = 0f;
        }

        private static uint Hash(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu;
            return x ^ (x >> 16);
        }

        private Quaternion Turn(CharacterBone bone) => Quaternion.Inverse(transform.rotation) * bones[(int)bone].rotation;
    }
}

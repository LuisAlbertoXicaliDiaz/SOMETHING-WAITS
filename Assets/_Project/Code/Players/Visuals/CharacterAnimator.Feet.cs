using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>
    /// Pies: en marcha siguen el paso animado y, mientras pisan, quedan clavados en su sitio del suelo. Parado, no se mueven
    /// hasta que el cuerpo se aparta o gira demasiado: entonces dan un paso, primero uno y luego el otro.
    /// </summary>
    public sealed partial class CharacterAnimator
    {
        private sealed class Foot
        {
            public Vector3 At;               // tobillo en el mundo
            public float Yaw;                // hacia dónde mira en el mundo
            public Quaternion Roll = Quaternion.identity;  // inclinación, sin la guiñada
            public Vector3 Off;              // en marcha: separación (mundo) entre el pie clavado y el paso animado
            public float OffYaw;
            public Quaternion OffRoll = Quaternion.identity;
            public float OffHeight, Lift;
            public float OffHeightSpeed, Start, StartSpeed; // al echar a andar: cuánto le queda al pie de su postura de parado
            public Vector3 Was, Speed, Path; // para no frenarlo en seco si echa a andar a mitad de un paso
            public bool Fresh;
            public Quaternion StartRoll = Quaternion.identity;
            public Vector3 OffSpeed;
            public bool Down, Loose;         // pisando; o recolocándose en el aire porque el cuerpo cambió de rumbo
            public Vector3 Ball;             // punto clavado (mundo)
            public float BallYaw;
            public float Step = -1f, Takes;  // parado: paso en curso
            public Vector3 From;
            public float FromYaw, Bend;
        }

        private readonly Foot[] feet = { new Foot(), new Foot() };
        private bool walking, feetPlaced;
        private Vector3 hipDrift;

        /// <summary>Cuánto se dobla la puntera de cada pie (0 izquierdo, 1 derecho), en grados.</summary>
        public float ToeBend(int side) => feet[side].Bend;
        /// <summary>El pie está apoyado y quieto (pruebas).</summary>
        public bool FootDown(int side) => walking ? feet[side].Down : feet[side].Step < 0f;
        /// <summary>Parte del paso en que va (0..1; en 0 pisa el pie izquierdo).</summary>
        public float Phase => phase;
        /// <summary>Balanceo del brazo derecho al andar, de -1 (atrás) a 1.</summary>
        public float ArmSwing => Mathf.Cos(phase * Mathf.PI * 2f) * move;

        /// <summary>Cuánto sube o baja ahora el cuerpo con el paso (m): lo que se lleva en la mano lo acompaña un poco.</summary>
        public float Bounce { get; private set; }

        private static Quaternion Yawed(float degrees) => Quaternion.Euler(0f, degrees, 0f);

        /// <summary>De un tobillo a la bola del pie: es lo último que se separa del suelo.</summary>
        private Vector3 BallOffset(int side) => new Vector3(0f, -rest[side == 0 ? (int)CharacterBone.LeftFoot : (int)CharacterBone.RightFoot].y, 0.13f);

        /// <summary>Lleva cada pie a su sitio. <paramref name="ideal"/> y <paramref name="turn"/> van en el espacio del jugador.</summary>
        private void PlaceFeet(float dt, bool moving, Vector3[] ideal, Quaternion[] turn, bool[] contact, Vector3[] stand, Quaternion[] standTurn)
        {
            float body = transform.eulerAngles.y;
            if (!feetPlaced)
            {
                for (int i = 0; i < 2; i++) { feet[i] = new Foot { At = transform.TransformPoint(stand[i]), Yaw = body + standTurn[i].eulerAngles.y, Roll = Flat(standTurn[i]) }; feet[i].Was = feet[i].At; }
                feetPlaced = true;
                walking = false;
            }
            bool starts = moving && !walking, stops = !moving && walking;
            walking = moving;
            for (int i = 0; i < 2; i++)
            {
                var f = feet[i];
                if (moving)
                {
                    float yaw = body + turn[i].eulerAngles.y;
                    Quaternion roll = Flat(turn[i]);
                    Vector3 at = transform.TransformPoint(ideal[i]);
                    if (starts)
                    {
                        Vector3 gap = f.At - at;
                        f.OffHeight = gap.y; gap.y = 0f;
                        f.Off = gap; f.OffYaw = Mathf.DeltaAngle(yaw, f.Yaw); f.StartRoll = f.Roll * Quaternion.Inverse(roll);
                        f.Start = 1f; f.StartSpeed = 0f;
                        f.OffSpeed = Vector3.ClampMagnitude(new Vector3(f.Speed.x, 0f, f.Speed.z), 4f);
                        f.OffHeightSpeed = Mathf.Clamp(f.Speed.y, -2f, 2f);
                        f.Fresh = true;
                        f.Step = -1f; f.Down = f.Loose = false;
                    }
                    else if (f.Fresh)
                    {
                        // El paso animado ya iba lanzado: la separación empieza a la velocidad que le lleva, y el pie se le une sin tirón.
                        Vector3 path = (at - f.Path) / dt;
                        f.OffSpeed = Vector3.ClampMagnitude(f.OffSpeed - new Vector3(path.x, 0f, path.z), 4f);
                        f.OffHeightSpeed = Mathf.Clamp(f.OffHeightSpeed - path.y, -2f, 2f);
                        f.Fresh = false;
                    }
                    f.Path = at;
                    // Arranca despacio: agachado, el pie de atrás sale con el talón en alto y soltarlo de golpe tiraba de la rodilla.
                    f.Start = Mathf.SmoothDamp(f.Start, 0f, ref f.StartSpeed, 0.075f, 30f, dt);
                    f.OffHeight = Mathf.SmoothDamp(f.OffHeight, 0f, ref f.OffHeightSpeed, 0.075f, 30f, dt);
                    f.OffRoll = Quaternion.Slerp(Quaternion.identity, f.StartRoll, f.Start);
                    roll = f.OffRoll * roll;
                    Vector3 ball = at + Yawed(yaw) * (roll * BallOffset(i));
                    bool down = contact[i] && ball.y - transform.position.y < 0.028f;
                    if (!contact[i]) f.Loose = false;
                    if (down && !f.Loose)
                    {
                        if (!f.Down) { f.Ball = at + Yawed(yaw + f.OffYaw) * (roll * BallOffset(i)) + f.Off; f.BallYaw = yaw + f.OffYaw; }
                        f.OffYaw = Mathf.Clamp(Mathf.DeltaAngle(yaw, f.BallYaw), -38f, 38f);
                        Vector3 off = f.Ball - (at + Yawed(yaw + f.OffYaw) * (roll * BallOffset(i)));
                        off.y = 0f;
                        f.OffSpeed = f.Down ? Vector3.ClampMagnitude((off - f.Off) / dt, 6f) : Vector3.zero;
                        f.Off = off;
                        // Clavado tiraría de la pierna: se levanta y da un paso corto hasta su sitio, no resbala.
                        if (off.magnitude > 0.20f) { f.Loose = true; down = false; }
                    }
                    else
                    {
                        float fade = Mathf.Exp(-9f * dt);
                        // Sale con la velocidad que llevaba (ninguna, si pisaba): despegar no da un tirón.
                        f.Off = Vector3.SmoothDamp(f.Off, Vector3.zero, ref f.OffSpeed, 0.085f, 30f, dt);
                        f.OffYaw *= fade;
                        down = false;
                    }
                    f.Down = down;
                    f.Lift = Mathf.Lerp(f.Lift, f.Loose ? Mathf.Min(0.07f, f.Off.magnitude * 0.4f) : 0f, 1f - Mathf.Exp(-24f * dt));
                    f.At = at + f.Off + Vector3.up * (f.OffHeight + f.Lift);
                    f.Yaw = yaw + f.OffYaw;
                    f.Roll = roll;
                }
                else
                {
                    Vector3 home = transform.TransformPoint(stand[i]);
                    float homeYaw = body + standTurn[i].eulerAngles.y, wrong = Mathf.Abs(Mathf.DeltaAngle(f.Yaw, homeYaw));
                    var other = feet[1 - i];
                    Vector3 gap = home - f.At; gap.y = 0f;
                    bool air = stops && f.At.y - home.y > 0.045f;
                    if (stops) f.Step = -1f;
                    // Pisa por turnos: el otro no sale hasta que este casi ha llegado.
                    if (f.Step < 0f && (air || ((gap.magnitude > 0.075f || wrong > 24f) && (other.Step < 0f || other.Step > 0.78f) && (i == 0 || !Wants(0, stand, standTurn)))))
                    {
                        f.Step = 0f;
                        f.From = f.At; f.FromYaw = f.Yaw;
                        f.Takes = Mathf.Lerp(0.36f, 0.24f, Mathf.Max(Mathf.Abs(turnRate) / 220f, gap.magnitude / 0.7f));
                    }
                    if (f.Step >= 0f)
                    {
                        f.Step = Mathf.Min(1f, f.Step + dt / f.Takes);
                        float k = Reach(f.Step), left = (1f - f.Step) * f.Takes;
                        // Se adelanta a donde estará el cuerpo al terminar el paso.
                        Vector3 aim = home + Yawed(0f) * transform.TransformDirection(new Vector3(velocity.x, 0f, velocity.z)) * (left * 0.5f);
                        float up = f.At.y;
                        f.At = Vector3.Lerp(f.From, aim, k);
                        float lift = Mathf.Sin(k * Mathf.PI) * Mathf.Min(0.035f + gap.magnitude * 0.25f + (f.From - aim).magnitude * 0.10f, 0.11f);
                        f.At.y = Mathf.Lerp(f.From.y, home.y, k) + lift;
                        f.Yaw = Mathf.LerpAngle(f.FromYaw, homeYaw + Mathf.Clamp(turnRate * left * 0.5f, -30f, 30f), k);
                        f.Roll = Quaternion.Slerp(f.Roll, Flat(standTurn[i]) * Quaternion.Euler(lift * 160f * (1f - k), 0f, 0f), 1f - Mathf.Exp(-16f * dt));
                        if (f.Step >= 1f) f.Step = -1f;
                    }
                    else
                    {
                        // El talón baja sin que la bola del pie se mueva del sitio.
                        Vector3 before = Yawed(f.Yaw) * (f.Roll * BallOffset(i));
                        f.At.y = Mathf.Lerp(home.y, f.At.y, Mathf.Exp(-14f * dt));
                        f.Roll = Quaternion.Slerp(f.Roll, Flat(standTurn[i]), 1f - Mathf.Exp(-14f * dt));
                        Vector3 slip = before - Yawed(f.Yaw) * (f.Roll * BallOffset(i));
                        f.At += new Vector3(slip.x, 0f, slip.z);
                    }
                    f.Down = false;
                    f.Off = Vector3.zero; f.OffYaw = 0f; f.OffRoll = Quaternion.identity; f.OffHeight = 0f;
                }
                f.Speed = Vector3.ClampMagnitude((f.At - f.Was) / dt, 8f);
                f.Was = f.At;
                float pitch = Mathf.DeltaAngle(0f, f.Roll.eulerAngles.x);
                f.Bend = Mathf.Lerp(f.Bend, FootDown(i) ? Mathf.Clamp(pitch, 0f, 48f) : Mathf.Clamp(pitch, 0f, 48f) * 0.25f, 1f - Mathf.Exp(-22f * dt));
            }
            // Mientras los pies se colocan, la cadera se queda entre ellos.
            Vector3 drift = Vector3.zero;
            if (!moving)
            {
                for (int i = 0; i < 2; i++) drift += transform.InverseTransformPoint(feet[i].At) - stand[i];
                drift = Vector3.ClampMagnitude(new Vector3(drift.x, 0f, drift.z) * 0.32f, 0.16f);
            }
            hipDrift = Vector3.Lerp(hipDrift, drift, 1f - Mathf.Exp(-11f * dt));
        }

        /// <summary>El pie izquierdo tiene más motivo para moverse que el derecho: va primero.</summary>
        private bool Wants(int i, Vector3[] stand, Quaternion[] standTurn)
        {
            float Need(int n)
            {
                Vector3 gap = transform.TransformPoint(stand[n]) - feet[n].At; gap.y = 0f;
                return feet[n].Step >= 0f ? 0f : gap.magnitude + Mathf.Abs(Mathf.DeltaAngle(feet[n].Yaw, transform.eulerAngles.y + standTurn[n].eulerAngles.y)) * 0.003f;
            }
            return Need(i) > Need(1 - i) && Need(i) > 0.075f;
        }

        /// <summary>Un giro sin su guiñada.</summary>
        private static Quaternion Flat(Quaternion q) => Quaternion.Inverse(Yawed(q.eulerAngles.y)) * q;

        /// <summary>Movimiento humano de un punto a otro: arranca y frena sin tirones.</summary>
        private static float Reach(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (10f + t * (6f * t - 15f));
        }
    }
}

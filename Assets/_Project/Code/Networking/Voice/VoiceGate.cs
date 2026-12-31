using System;

namespace SomethingWaits.Net
{
    /// <summary>
    /// Deja pasar a quien habla junto a su micrófono y calla lo de alrededor: gente en la misma habitación, tele, teclado (usuario, 2026-12-30).
    /// Aprende lo fuerte que habla esa persona y corta lo que llega bastante por debajo; de paso iguala a quien suena flojo.
    /// Epic solo da una copia de lo que envía, así que se aplica al recibir, a cada voz por separado. Lógica pura.
    /// </summary>
    public sealed class VoiceGate
    {
        /// <summary>Decibelios por debajo de su voz que aún pasan. Infinito: pasa todo.</summary>
        public static volatile float Depth = 9f;

        private const int Ahead = 3; // tramos de 10 ms de retraso: así no se come el principio de las palabras
        private const float Start = -22f, Quietest = -42f, Loudest = -8f, Wanted = -14f, MostLift = 14f, MostCut = -10f;
        private const float Rise = 0.4f, FallTalking = 0.012f, FallSilent = 0.0015f, Hold = 25f, Slack = 4f; // por tramo

        private float voice = Start, gain, sum, lift = 1f;
        private float[] frame = Array.Empty<float>();
        private int filled, size, above, hold;
        private long at;
        private bool open;

        public bool IsOpen => open;

        public void Reset()
        {
            (voice, gain, sum, lift, filled, above, hold, at, open) = (Start, 0f, 0f, 1f, 0, 0, 0, 0, false);
            Array.Clear(frame, 0, frame.Length);
        }

        /// <summary>Una muestra entra y sale otra, <see cref="Ahead"/> tramos más tarde.</summary>
        public float Next(float value, int rate)
        {
            if (size != rate / 100)
            {
                size = rate / 100;
                frame = new float[size * Ahead];
                Reset();
            }
            int slot = (int)(at++ % frame.Length);
            float old = frame[slot];
            frame[slot] = value;
            sum += value * value;
            if (++filled == size) Judge();
            float target = open ? lift : 0f, step = target > gain ? 1f / (size * 1.5f) : 1f / (size * 9f);
            gain = target > gain ? Math.Min(target, gain + step * Math.Max(1f, lift)) : Math.Max(target, gain - step * Math.Max(1f, lift));
            return old * gain;
        }

        private void Judge()
        {
            float level = 10f * (float)Math.Log10(sum / size + 1e-9f), depth = Depth;
            sum = 0f;
            filled = 0;
            above = level > voice - depth && level > Quietest - 10f ? above + 1 : 0;
            if (above >= 2) (open, hold) = (true, (int)Hold);
            else if (level < voice - depth - Slack && --hold <= 0) open = false;
            // Un portazo dura poco y apenas la mueve; quien cambia de voz la arrastra en un momento.
            if (level > voice) voice = Math.Min(Loudest, voice + Math.Min(Rise, level - voice));
            else voice = Math.Max(Quietest, voice - (open ? FallTalking : FallSilent));
            lift = (float)Math.Pow(10.0, Math.Max(MostCut, Math.Min(MostLift, Wanted - voice)) / 20.0);
        }
    }
}

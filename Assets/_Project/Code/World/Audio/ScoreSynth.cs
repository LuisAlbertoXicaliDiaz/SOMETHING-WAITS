using System;

namespace SomethingWaits.World
{
    /// <summary>
    /// Partitura original generada por código. C# puro, para poder calcularla en segundo plano.
    /// Todas las frecuencias dan ciclos enteros en la duración del bucle: no se nota el corte. Estéreo entrelazado.
    /// </summary>
    public static class ScoreSynth
    {
        public const int Rate = 22050;
        public const float DroneSeconds = 24f, StringsSeconds = 16f, PulseSeconds = 7.2f;
        private const double Tau = Math.PI * 2.0;

        private static double Whole(double hz, double seconds) => Math.Round(hz * seconds) / seconds;

        /// <summary>Fondo grave: quintas huecas con un semitono que late contra ellas.</summary>
        public static float[] Drone()
        {
            var hz = new[] { 41.2, 43.65, 61.7, 82.6, 87.3, 123.5, 130.8 };
            var gain = new[] { 0.50, 0.24, 0.26, 0.15, 0.09, 0.055, 0.035 };
            return Render(DroneSeconds, 0.62f, (t, side) =>
            {
                double v = 0;
                for (int k = 0; k < hz.Length; k++)
                {
                    double swell = 0.55 + 0.45 * Math.Sin(Tau * (1 + k % 3) * t / DroneSeconds + k * 1.7 + side * 0.9);
                    double f = Whole(hz[k] + side * (k % 2 == 0 ? 0.04 : -0.04), DroneSeconds);
                    double p = Tau * f * t;
                    v += gain[k] * swell * (Math.Sin(p) + 0.28 * Math.Sin(2 * p + k) + 0.10 * Math.Sin(3 * p));
                }
                return v;
            });
        }

        /// <summary>Cuerdas lejanas en racimo, con arco tembloroso. Entran cuando algo está cerca.</summary>
        public static float[] Strings()
        {
            var hz = new[] { 164.8, 174.6, 233.1, 246.9, 329.6, 349.2 };
            return Render(StringsSeconds, 0.5f, (t, side) =>
            {
                double v = 0;
                for (int k = 0; k < hz.Length; k++)
                {
                    double slide = 0.9 * Math.Sin(Tau * t * (1 + k % 2) / StringsSeconds + k * 2.1);
                    double p = Tau * Whole(hz[k], StringsSeconds) * t + slide * 5.0 + side * 0.6 * k;
                    double bow = 0.5 + 0.5 * Math.Sin(Tau * (2 + k % 3) * t / StringsSeconds + k * 1.3);
                    double tremble = 0.78 + 0.22 * Math.Sin(Tau * Whole(5.2 + k * 0.4, StringsSeconds) * t);
                    v += bow * tremble * (Math.Sin(p) + 0.34 * Math.Sin(2 * p) + 0.16 * Math.Sin(3 * p) + 0.07 * Math.Sin(4 * p)) / (1.0 + k * 0.35);
                }
                return v;
            });
        }

        /// <summary>Pulso sordo e irregular para la persecución: se siente más que se oye.</summary>
        public static float[] Pulse()
        {
            var at = new[] { 0.0, 0.26, 0.9, 1.8, 2.06, 2.7, 3.6, 3.86, 4.5, 5.4, 5.66, 6.1, 6.5 };
            return Render(PulseSeconds, 0.75f, (t, side) =>
            {
                double v = 0;
                for (int k = 0; k < at.Length; k++)
                {
                    double u = t - at[k];
                    if (u < 0 || u > 0.7) continue;
                    double strong = k % 3 == 0 ? 1.0 : 0.55;
                    v += strong * Math.Sin(Tau * (46 * u + 9 * (1 - Math.Exp(-u * 22)) / 22 * 4)) * Math.Min(1, u * 120) * Math.Exp(-u * 8.5);
                }
                return v;
            });
        }

        /// <summary>Nota suelta, como un piano viejo y desafinado al fondo de un pasillo.</summary>
        public static float[] Note(double hz, float seconds = 5.5f) => Render(seconds, 0.5f, (t, side) =>
        {
            double v = 0;
            for (int h = 1; h <= 6; h++)
            {
                double f = hz * h * Math.Sqrt(1 + 0.0007 * h * h) * (1 + side * 0.0011);
                if (f > 2400) break;
                v += Math.Sin(Tau * f * t + h) * Math.Exp(-t * (0.75 + h * 0.55)) / (h * h * 0.6 + 0.4);
            }
            return v * Math.Min(1, t * 60) * Math.Min(1, (seconds - t) * 2);
        });

        /// <summary>Oleada que crece al revés: algo acaba de fijarse en alguien.</summary>
        public static float[] Swell()
        {
            const float s = 3.2f;
            return Render(s, 0.6f, (t, side) =>
            {
                double u = t / s, rise = Math.Pow(Math.Min(1, u / 0.72), 3) * Math.Pow(Math.Max(0, 1 - Math.Max(0, u - 0.72) / 0.28), 1.6);
                double p = Tau * (58 * t + 5 * u * t) + side * 0.4;
                return rise * (Math.Sin(p) + 0.5 * Math.Sin(p * 1.059) + 0.35 * Math.Sin(p * 2.12) + 0.18 * Math.Sin(p * 3.01));
            });
        }

        private static float[] Render(float seconds, float peak, Func<double, double, double> sample)
        {
            int n = (int)Math.Round(seconds * Rate);
            var data = new float[n * 2];
            double top = 1e-6;
            for (int i = 0; i < n; i++)
                for (int c = 0; c < 2; c++)
                {
                    double v = sample(i / (double)Rate, c == 0 ? -1.0 : 1.0);
                    data[i * 2 + c] = (float)v;
                    top = Math.Max(top, Math.Abs(v));
                }
            for (int i = 0; i < data.Length; i++) data[i] = (float)(data[i] / top * peak);
            return data;
        }
    }
}

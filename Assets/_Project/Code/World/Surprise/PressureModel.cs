using System;

namespace SomethingWaits.World
{
    /// <summary>Lo que dice la luz que hay junto a una válvula.</summary>
    public enum ValveSignal : byte { None = 0, More = 1, Less = 2, Hold = 3 }

    public enum PressureEvent : byte { None, Stable, Burst }

    /// <summary>
    /// Presión en Criogenia. C# puro. Tres válvulas de cinco posiciones que empujan la aguja 4, 7 u 11 puntos cada una; cuál es cuál
    /// no se dice: se descubre mirando. La presión buscada sale de una combinación real, así que siempre tiene solución.
    /// </summary>
    public sealed class PressureModel
    {
        public const int Valves = 3, MaxPosition = 4, FullScale = 90;
        private static readonly int[] Pushes = { 4, 7, 11 };

        private readonly int[] push = new int[Valves], position = new int[Valves];
        private float held, red;

        public int Target { get; private set; }
        public bool IsStable { get; private set; }
        public int PushOf(int valve) => push[valve];
        public int PositionOf(int valve) => position[valve];

        public int Pressure
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Valves; i++) sum += push[i] * position[i];
                return sum;
            }
        }

        public void Deal(int seed)
        {
            var rng = new Random(seed ^ 0x2B71);
            Array.Copy(Pushes, push, Valves);
            for (int i = Valves - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (push[i], push[j]) = (push[j], push[i]);
            }
            Target = 0;
            for (int i = 0; i < Valves; i++) Target += push[i] * rng.Next(1, 4);
            Array.Clear(position, 0, Valves);
            held = red = 0f;
            IsStable = false;
        }

        /// <summary>Abre (+1) o cierra (−1) una posición. Falso si ya no da más de sí o si ya está hecho.</summary>
        public bool Turn(int valve, int step)
        {
            if (IsStable || valve < 0 || valve >= Valves) return false;
            int to = position[valve] + Math.Sign(step);
            if (to < 0 || to > MaxPosition || to == position[valve]) return false;
            position[valve] = to;
            return true;
        }

        public bool InGreen(float tolerance) => Math.Abs(Pressure - Target) <= tolerance;
        public bool InRed(float redFrom) => Pressure >= Target + redFrom;

        /// <summary>Ocho segundos seguidos en lo verde: hecho. Demasiado rato seguido en lo rojo: revienta y las tres vuelven a cero.</summary>
        public PressureEvent Tick(float dt, float tolerance, float holdSeconds, float redFrom, float redSeconds)
        {
            if (IsStable) return PressureEvent.None;
            held = InGreen(tolerance) ? held + dt : 0f;
            red = InRed(redFrom) ? red + dt : 0f;
            if (held >= holdSeconds)
            {
                IsStable = true;
                return PressureEvent.Stable;
            }
            if (red < redSeconds) return PressureEvent.None;
            Array.Clear(position, 0, Valves);
            red = 0f;
            return PressureEvent.Burst;
        }

        /// <summary>Lo que pide cada válvula para llegar a lo verde moviendo lo menos posible. Es lo que encienden solos los avisadores con un único jugador en pie.</summary>
        public ValveSignal Ask(int valve, float tolerance)
        {
            int best = int.MaxValue, to = position[valve];
            for (int a = 0; a <= MaxPosition; a++)
                for (int b = 0; b <= MaxPosition; b++)
                    for (int c = 0; c <= MaxPosition; c++)
                    {
                        int off = Math.Abs(a * push[0] + b * push[1] + c * push[2] - Target);
                        if (off > tolerance) continue;
                        // Primero, menos vueltas; a igualdad, la más centrada.
                        int cost = (Math.Abs(a - position[0]) + Math.Abs(b - position[1]) + Math.Abs(c - position[2])) * 100 + off;
                        if (cost >= best) continue;
                        best = cost;
                        to = valve == 0 ? a : valve == 1 ? b : c;
                    }
            return to > position[valve] ? ValveSignal.More : to < position[valve] ? ValveSignal.Less : ValveSignal.Hold;
        }

        /// <summary>Con cada pulsación: más, menos, quieta y otra vez más.</summary>
        public static ValveSignal Next(ValveSignal now) => now switch
        {
            ValveSignal.More => ValveSignal.Less,
            ValveSignal.Less => ValveSignal.Hold,
            _ => ValveSignal.More,
        };

        /// <summary>Solo pruebas y atajo del anfitrión.</summary>
        public void ForceStable()
        {
            for (int i = 0; i < Valves; i++) position[i] = 0;
            for (int guard = 0; guard < Valves * MaxPosition && !InGreen(0f); guard++)
                for (int i = 0; i < Valves; i++)
                {
                    var ask = Ask(i, 0f);
                    if (ask == ValveSignal.More) position[i]++;
                }
            IsStable = true;
        }

        public static string Describe(int missingWheels, int unmounted, bool inGreen)
        {
            const string what = "Estabiliza la presión · ";
            if (missingWheels > 0) return what + (missingWheels == 1 ? "Falta encontrar un volante." : "Faltan los dos volantes.");
            if (unmounted > 0) return what + (unmounted == 1 ? "Falta colocar un volante en su válvula." : "Falta colocar los volantes en sus válvulas.");
            return what + (inGreen ? "En lo verde: que nadie toque nada." : "Lleva la aguja a lo verde con las tres válvulas.");
        }
    }
}

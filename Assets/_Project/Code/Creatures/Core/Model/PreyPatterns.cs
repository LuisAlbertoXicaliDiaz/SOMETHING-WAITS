using System;
using System.Collections.Generic;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>Qué hace una criatura al perder a su presa.</summary>
    public enum HuntTactic
    {
        /// <summary>Lo que haría sin haber aprendido nada.</summary>
        Habit = 0,
        /// <summary>Se adelanta a la sala a la que suelen huir desde ahí.</summary>
        CutOff = 1,
        /// <summary>Registra los escondites que ya les ha visto usar.</summary>
        Hideouts = 2,
        /// <summary>Espera callada donde más pasan.</summary>
        Ambush = 3,
    }

    [Serializable]
    public struct PatternSettings
    {
        public bool Enabled;
        [Tooltip("Cuánto pesa al rondar la zona por la que más pasan (en los puntos con que se elige la siguiente sala).")]
        [Min(0f)] public float RoamWeight;
        [Tooltip("Segundos en los que se olvida la mitad de lo aprendido sobre las salas.")]
        [Min(10f)] public float ForgetHalfLife;
        [Tooltip("Veces que debe ver la misma huida antes de adelantarse.")]
        [Min(1f)] public float RoutesToPredict;
        [Tooltip("Veces que deben usar un escondite para que sospeche de él sin otra pista.")]
        [Min(1f)] public float HidesToSuspect;
        [Tooltip("Segundos que tiene una táctica para dar resultado.")]
        [Min(1f)] public float TacticSeconds;
        [Tooltip("Segundos que espera callada en una emboscada.")]
        public Vector2 AmbushSeconds;
        [Tooltip("Metros que corrige la puntería hacia el lado por el que suelen esquivar.")]
        [Min(0f)] public float DodgeLead;

        public static PatternSettings Default => new()
        {
            Enabled = true,
            RoamWeight = 45f,
            ForgetHalfLife = 240f,
            RoutesToPredict = 2f,
            HidesToSuspect = 1.5f,
            TacticSeconds = 22f,
            AmbushSeconds = new Vector2(9f, 16f),
            DodgeLead = 0.6f,
        };
    }

    /// <summary>
    /// Aprendizaje en línea sobre cómo juega esta gente, en esta partida (D-10: nace vacío). C# puro y determinista con semilla.
    /// Aprende por dónde pasan, de qué sala a qué sala huyen (cadena de Markov), dónde se esconden, hacia qué lado esquivan y
    /// qué táctica le está funcionando (bandido con muestreo de Thompson). Solo con <see cref="Percepts"/>: nada que no haya
    /// visto, oído u olido. Sin experiencia no cambia nada, y quien cambia de costumbres vuelve a engañarla.
    /// </summary>
    public sealed class PreyPatterns
    {
        private const float RoomReach = 9f, StepSeconds = 14f, LostNearHideout = 4f;
        private const int Tactics = 4;
        // Aprender de la linterna: destellos distintos, no segundos de luz. Constantes: PatternSettings ya está guardado en cada criatura.
        private const float LitSeconds = 0.5f, DarkBetween = 4f, TorchesToLearn = 2.5f;

        private readonly PatternSettings settings;
        private readonly IReadOnlyList<Vector3> rooms, hideouts;
        private readonly System.Random random;
        private readonly float[] heat, hides;
        private readonly bool[] marked;
        private readonly float[,] routes;
        private readonly float[] wins = new float[Tactics], losses = new float[Tactics];

        private float clock, roomSince, unseenFor, tacticUntil, dodges, dodgeSide, torches, litFor, darkFor;
        private int lastRoom = -1, escapes;
        private bool wasSeen, awaiting, hidden, torchCounted;
        private Vector3 lastSeen;
        private ulong lastPrey;

        public PreyPatterns(PatternSettings settings, CreatureHabitat habitat, int seed)
        {
            this.settings = settings;
            rooms = habitat.Rounds;
            hideouts = habitat.Hideouts;
            random = new System.Random(seed ^ 0x5EED);
            heat = new float[rooms.Count];
            hides = new float[hideouts.Count];
            marked = new bool[hideouts.Count];
            routes = new float[rooms.Count, rooms.Count];
        }

        public PatternSettings Settings => settings;
        /// <summary>Veces que la han perdido. Hasta la primera no tiene de qué aprender.</summary>
        public int Escapes => escapes;
        public HuntTactic Current { get; private set; }

        /// <summary>Borra todo lo aprendido en esta partida (D-10).</summary>
        public void Reset()
        {
            Array.Clear(heat, 0, heat.Length);
            Array.Clear(hides, 0, hides.Length);
            Array.Clear(marked, 0, marked.Length);
            torches = litFor = darkFor = 0f;
            torchCounted = false;
            AmbushAt = default;
            Array.Clear(routes, 0, routes.Length);
            Array.Clear(wins, 0, wins.Length);
            Array.Clear(losses, 0, losses.Length);
            clock = 0f;
            roomSince = 0f;
            unseenFor = 0f;
            tacticUntil = 0f;
            dodges = 0f;
            dodgeSide = 0f;
            lastRoom = -1;
            escapes = 0;
            wasSeen = false;
            awaiting = false;
            hidden = false;
            lastSeen = default;
            lastPrey = 0;
            Current = HuntTactic.Habit;
        }
        /// <summary>Parte de las veces que esa táctica le ha dado resultado (0,5 = aún no lo sabe).</summary>
        public float SuccessOf(HuntTactic tactic) => (wins[(int)tactic] + 1f) / (wins[(int)tactic] + losses[(int)tactic] + 2f);
        /// <summary>-1 a 1: lado por el que suelen esquivar, visto desde la criatura (1 = su derecha). 0 sin un patrón claro.</summary>
        public float DodgeSide => settings.Enabled && dodges >= 2f ? Mathf.Clamp(dodgeSide / dodges, -1f, 1f) : 0f;

        // ---------------- Observar ----------------

        public void Observe(float dt, in Percepts p)
        {
            if (!settings.Enabled || dt <= 0f) return;
            clock += dt;
            float keep = Mathf.Pow(0.5f, dt / settings.ForgetHalfLife);
            for (int i = 0; i < heat.Length; i++) heat[i] *= keep;
            for (int i = 0; i < hides.Length; i++) hides[i] *= keep;
            torches *= keep;
            NoteLight(dt, p.InLight);

            if (p.SeesPrey)
            {
                if (p.PreyId != lastPrey) lastRoom = -1; // otra persona: no es la misma huida
                lastPrey = p.PreyId;
                int room = RoomAt(p.PreyPosition);
                if (room >= 0)
                {
                    heat[room] += dt;
                    if (room != lastRoom)
                    {
                        if (lastRoom >= 0 && clock - roomSince <= StepSeconds) routes[lastRoom, room] += 1f;
                        lastRoom = room;
                    }
                    roomSince = clock;
                }
                int inside = HideoutAt(p.PreyPosition, 0.9f);
                if (inside >= 0 && p.SmellsHidden && !hidden) NoteHidden(p.PreyPosition, 1f);
                hidden = inside >= 0 && p.SmellsHidden;
                lastSeen = p.PreyPosition;
                wasSeen = true;
                unseenFor = 0f;
                if (awaiting && p.Certain) Resolve(true);
            }
            else
            {
                unseenFor += dt;
                // Desapareció junto a un escondite y no ha vuelto a salir: no lo sabe, pero se lo apunta.
                if (wasSeen && unseenFor >= 5f)
                {
                    wasSeen = false;
                    int near = HideoutAt(lastSeen, LostNearHideout);
                    if (near >= 0) hides[near] += 0.5f;
                }
                if (p.Heard) Warm(p.NoisePosition, 0.6f);
            }
            if (awaiting && clock >= tacticUntil) Resolve(false);
        }

        /// <summary>Cada vez que la alumbran cuenta una, dure lo que dure: aprende de la costumbre, no de un descuido.</summary>
        private void NoteLight(float dt, bool lit)
        {
            if (!lit)
            {
                darkFor += dt;
                if (darkFor < DarkBetween) return;
                litFor = 0f;
                torchCounted = false;
                return;
            }
            darkFor = 0f;
            litFor += dt;
            if (torchCounted || litFor < LitSeconds) return;
            torchCounted = true;
            torches += 1f;
        }

        private void Warm(Vector3 at, float weight)
        {
            int room = RoomAt(at);
            if (room >= 0) heat[room] += weight;
        }

        /// <summary>Ha dado con alguien dentro de este escondite.</summary>
        public void NoteHidden(Vector3 at, float weight = 1f)
        {
            int i = HideoutAt(at, 2.2f);
            if (i >= 0) hides[i] += weight;
            if (awaiting) Resolve(true);
        }

        /// <summary>Lo abrió y no había nadie: sospecha menos de él.</summary>
        public void NoteEmpty(Vector3 at)
        {
            int i = HideoutAt(at, 1f);
            if (i >= 0) hides[i] *= 0.5f;
        }

        /// <summary>Falló el golpe. <paramref name="side"/>: metros que se apartó, positivo hacia la derecha de la criatura.</summary>
        public void NoteDodge(float side)
        {
            if (!settings.Enabled || Mathf.Abs(side) < 0.4f) return;
            dodges = dodges * 0.8f + 1f;
            dodgeSide = dodgeSide * 0.8f + Mathf.Sign(side);
        }

        // ---------------- Usar lo aprendido ----------------

        /// <summary>La han alumbrado las veces bastantes como para saber que la reciben con la linterna.</summary>
        public bool KnowsTheTorch => settings.Enabled && torches >= TorchesToLearn;

        /// <summary>Va a esperar, o espera ya, donde más pasan (<see cref="AmbushAt"/>).</summary>
        public bool IsLyingInWait => awaiting && Current == HuntTactic.Ambush;
        public Vector3 AmbushAt { get; private set; }

        /// <summary>El escondite que conoce y aún no ha arañado, el que más usan de los que tiene cerca.</summary>
        public bool TryUnmarkedHideout(Vector3 around, float radius, out Vector3 spot)
        {
            spot = default;
            float best = settings.HidesToSuspect;
            bool found = false;
            for (int i = 0; settings.Enabled && i < hideouts.Count; i++)
            {
                if (marked[i] || hides[i] < best || Mathf.Abs(hideouts[i].y - around.y) > 1.5f || Vector3.Distance(hideouts[i], around) > radius) continue;
                best = hides[i];
                spot = hideouts[i];
                found = true;
            }
            return found;
        }

        public void NoteMarked(Vector3 spot)
        {
            int i = HideoutAt(spot, 0.5f);
            if (i >= 0) marked[i] = true;
        }

        /// <summary>¿Lo ha arañado ya? Desde entonces están avisados.</summary>
        public bool IsMarked(Vector3 spot)
        {
            int i = HideoutAt(spot, 0.5f);
            return i >= 0 && marked[i];
        }

        /// <summary>0–1: cuánto pasan por aquí comparado con el sitio por el que más pasan. 0 si no ha notado a nadie.</summary>
        public float Interest(Vector3 at)
        {
            int room = RoomAt(at);
            return room < 0 ? 0f : heat[room] / Mathf.Max(6f, Hottest());
        }

        /// <summary>Puntos que suma esta sala al elegir por dónde rondar.</summary>
        public float RoamBonus(Vector3 at) => settings.Enabled ? settings.RoamWeight * Interest(at) : 0f;

        /// <summary>La sala a la que suelen ir desde aquí, si ya lo ha visto bastantes veces y no es una moneda al aire.</summary>
        public bool TryPredict(Vector3 from, out Vector3 room)
        {
            room = default;
            int at = RoomAt(from);
            if (!settings.Enabled || at < 0) return false;
            float total = 0f, best = 0f;
            int pick = -1;
            for (int i = 0; i < rooms.Count; i++)
            {
                total += routes[at, i];
                if (routes[at, i] <= best) continue;
                best = routes[at, i];
                pick = i;
            }
            if (pick < 0 || best < settings.RoutesToPredict || best < total * 0.5f) return false;
            // Un paso más si también es claro: entre puntos de la misma sala hay poca distancia y llegaría tarde.
            int next = -1;
            float second = 0f;
            for (int i = 0; i < rooms.Count; i++)
                if (i != at && routes[pick, i] > second) { second = routes[pick, i]; next = i; }
            if (next >= 0 && second >= settings.RoutesToPredict && (rooms[pick] - from).magnitude < 7f) pick = next;
            room = rooms[pick];
            return true;
        }

        /// <summary>El escondite que más les ha visto usar cerca de aquí.</summary>
        public bool TryFavouriteHideout(Vector3 around, float radius, out Vector3 spot)
        {
            spot = default;
            float best = settings.HidesToSuspect;
            bool found = false;
            for (int i = 0; settings.Enabled && i < hideouts.Count; i++)
            {
                if (hides[i] < best || Mathf.Abs(hideouts[i].y - around.y) > 1.5f || Vector3.Distance(hideouts[i], around) > radius) continue;
                best = hides[i];
                spot = hideouts[i];
                found = true;
            }
            return found;
        }

        /// <summary>¿Les ha visto usar este escondite lo bastante como para abrirlo sin otra pista?</summary>
        public bool Suspects(Vector3 spot)
        {
            int i = HideoutAt(spot, 0.5f);
            return settings.Enabled && i >= 0 && hides[i] >= settings.HidesToSuspect;
        }

        /// <summary>
        /// Acaba de perder a su presa: elige qué hacer según lo que le ha funcionado con esta gente.
        /// Devuelve <see cref="HuntTactic.Habit"/> mientras no haya aprendido nada que valga aquí.
        /// </summary>
        public HuntTactic Choose(Vector3 lost, float radius, out Vector3 where)
        {
            where = lost;
            Current = HuntTactic.Habit;
            if (!settings.Enabled) return Current;
            if (awaiting) Resolve(false);
            escapes++;
            float best = Sample(HuntTactic.Habit);
            if (TryPredict(lost, out var room)) Consider(HuntTactic.CutOff, room, ref where);
            if (TryFavouriteHideout(lost, radius, out var spot)) Consider(HuntTactic.Hideouts, spot, ref where);
            if (escapes >= 2 && TryHotRoom(lost, out var hot)) Consider(HuntTactic.Ambush, hot, ref where);
            if (Current == HuntTactic.Ambush) AmbushAt = where;
            awaiting = true;
            tacticUntil = clock + settings.TacticSeconds;
            return Current;

            void Consider(HuntTactic tactic, Vector3 at, ref Vector3 target)
            {
                float score = Sample(tactic);
                if (score <= best) return;
                best = score;
                Current = tactic;
                target = at;
            }
        }

        public float AmbushSeconds() => Mathf.Lerp(settings.AmbushSeconds.x, settings.AmbushSeconds.y, (float)random.NextDouble());

        /// <summary>Por dónde más pasan, sin cruzar el edificio ni quedarse donde la acaban de perder.</summary>
        private bool TryHotRoom(Vector3 near, out Vector3 room)
        {
            room = default;
            float best = 3f;
            bool found = false;
            for (int i = 0; i < rooms.Count; i++)
            {
                float away = Vector3.Distance(rooms[i], near);
                if (away is < 5f or > 24f || Mathf.Abs(rooms[i].y - near.y) > 1.5f || heat[i] <= best) continue;
                best = heat[i];
                room = rooms[i];
                found = true;
            }
            return found;
        }

        private void Resolve(bool worked)
        {
            awaiting = false;
            // Lo reciente pesa más: si cambian de costumbres, en dos o tres intentos cambia ella.
            for (int i = 0; i < Tactics; i++) { wins[i] *= 0.9f; losses[i] *= 0.9f; }
            if (worked) wins[(int)Current] += 1f;
            else losses[(int)Current] += 1f;
        }

        /// <summary>Muestra de una Beta(aciertos+1, fallos+1): prueba lo que no conoce y repite lo que funciona.</summary>
        private float Sample(HuntTactic tactic)
        {
            float a = Gamma(wins[(int)tactic] + 1f), b = Gamma(losses[(int)tactic] + 1f);
            return a / Mathf.Max(1e-6f, a + b);
        }

        /// <summary>Marsaglia–Tsang, válido para forma ≥ 1.</summary>
        private float Gamma(float shape) => Gamma(shape, random.NextDouble);

        /// <summary>Sobrecarga determinista para pruebas: evita Log(0) incluso si el generador devuelve valores extremos.</summary>
        public static float Gamma(float shape, Func<double> nextDouble)
        {
            float d = Mathf.Max(1f / 3f, shape - 1f / 3f), c = 1f / Mathf.Sqrt(9f * d);
            for (int guard = 0; guard < 1024; guard++)
            {
                double u1 = Math.Max(1e-12, 1.0 - Math.Clamp(nextDouble(), 0.0, 1.0 - 1e-12));
                double u2 = nextDouble();
                float x = (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
                float v = 1f + c * x;
                if (v <= 0f) continue;
                v = v * v * v;
                double u3 = Math.Max(1e-12, 1.0 - Math.Clamp(nextDouble(), 0.0, 1.0 - 1e-12));
                if (Math.Log(u3) < 0.5 * x * x + d - d * v + d * Math.Log(v)) return d * v;
            }
            return d;
        }

        private float Hottest()
        {
            float best = 0f;
            foreach (float h in heat) best = Mathf.Max(best, h);
            return best;
        }

        private int RoomAt(Vector3 at) => Nearest(rooms, at, RoomReach);
        private int HideoutAt(Vector3 at, float reach) => Nearest(hideouts, at, reach);

        private static int Nearest(IReadOnlyList<Vector3> from, Vector3 at, float reach)
        {
            int best = -1;
            for (int i = 0; i < from.Count; i++)
            {
                Vector3 to = from[i] - at;
                if (Mathf.Abs(to.y) > 1.5f) continue;
                to.y = 0f;
                if (to.magnitude >= reach) continue;
                reach = to.magnitude;
                best = i;
            }
            return best;
        }
    }
}

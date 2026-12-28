using System.Collections.Generic;
using SomethingWaits.Creatures.Core;
using UnityEngine;

namespace SomethingWaits.Creatures.Hound
{
    /// <summary>
    /// Dogdi: espera quieto en un rincón oscuro con los ojos abiertos. Quien pasa cerca oye un ladrido y, un instante después, lo tiene encima.
    /// Persigue unos segundos y vuelve a lo oscuro, a otro rincón. Alumbrarlo de cerca lo enfurece; de lejos, busca un rincón más próximo. Guarda la celda de su cuidador y dentro no muerde nunca.
    /// Diseño: Docs/design/DOGDI.md.
    /// </summary>
    public sealed class HoundBrain : CreatureBrain
    {
        private const float SightGap = 0.25f, DoorPatience = 1f, TooClose = 2.5f, VisitGap = 2f, StepAsideSeconds = 12f, ShutInSeconds = 15f, WakeSeconds = 0.25f;

        private readonly HoundDefinition d;
        private readonly IHoundHome home;
        private readonly System.Random random;
        private readonly int difficulty;
        private readonly Dictionary<ulong, (float seconds, float at)> eyesOn = new();
        private readonly HashSet<int> shut = new();
        private readonly List<int> options = new();

        private float clock, litFor, chaseLeft, leapLeft, doorFor, howlLeft, nearCellAt = -100f, cellSignAt = -100f, noGuardUntil = -1f, retryAt = -1f;
        private bool started, warned, sparingVisit, looted, defied;
        private Vector3 preyAt;

        /// <summary>Rincón en el que está o al que va. -1 si no puede llegar a ninguno.</summary>
        public int Den { get; private set; }
        public float RestLeft { get; private set; }
        /// <summary>Plantado delante de la celda porque hay alguien dentro.</summary>
        public bool IsGuarding { get; private set; }
        public bool EyesOpen => State is not (CreatureState.Retreat or CreatureState.Recover);
        /// <summary>La última persona atacada: no va dos veces seguidas a por ella si hay otra cerca.</summary>
        public override ulong? SparedPrey => FixedPrey == null ? spared : null;
        public override ulong? FixedPrey => State is CreatureState.Alert or CreatureState.Pounce or CreatureState.Chase or CreatureState.Attack ? TargetId : null;
        private ulong? spared;

        public HoundBrain(HoundDefinition definition, IHoundHome home, int difficulty, int seed)
        {
            d = definition;
            this.home = home;
            this.difficulty = difficulty;
            random = new System.Random(seed);
            Acceleration = 30f;
            Braking = 30f;
            Enter(CreatureState.Stalk, "espera en su rincón");
        }

        protected override void Think(float dt, in Percepts p)
        {
            clock += dt;
            RestLeft = Mathf.Max(0f, RestLeft - dt);
            if (!started)
            {
                started = true;
                Den = Nearest(p.Self, false);
                Goal = p.Self;
            }
            litFor = p.InLight ? litFor + dt : 0f;
            doorFor = p.DoorInWay ? doorFor + dt : 0f;
            NoticeCell(p);
            CountEyes(dt, p);

            switch (State)
            {
                case CreatureState.Stalk: Stalk(dt, p); break;
                case CreatureState.Alert: Bark(p); break;
                case CreatureState.Pounce: Leap(dt, p); break;
                case CreatureState.Chase: Chase(dt, p); break;
                case CreatureState.Attack: Bite(p); break;
                case CreatureState.Retreat: Hide(p); break;
                default:
                    if (SecondsInState >= WakeSeconds) MoveDen(p, "se espabila y se esconde");
                    break;
            }
        }

        // ---------------- Acecho ----------------

        private void Stalk(float dt, in Percepts p)
        {
            Speed = 0f;
            Rush = null;
            if (howlLeft > 0f)
            {
                howlLeft -= dt;
                if (howlLeft <= 0f) MoveDen(p, "ya no tiene qué guardar");
                return;
            }
            if (home.CellLooted && !looted)
            {
                looted = true;
                IsGuarding = false;
                RestLeft = Rest;
                howlLeft = d.HowlSeconds;
                Facing = home.CellDoor;
                Goal = p.Self;
                Do(CreatureAction.Howl);
                return;
            }
            if (p.InLight && !StandsTheLight(p))
            {
                if (IsGuarding) noGuardUntil = clock + StepAsideSeconds;
                bool hunting = !IsGuarding && Wants(p) && CanAttack(p);
                RestLeft = Mathf.Max(RestLeft, d.RelocateRestSeconds);
                MoveDen(p, hunting ? "lo alumbran de lejos: se acerca por lo oscuro" : "lo alumbran", hunting);
                return;
            }
            if (p.SeesPrey && !p.PreyInHideout) Facing = p.PreyPosition;

            if (!looted && clock >= noGuardUntil && clock - cellSignAt <= d.GuardSeconds)
            {
                if (!IsGuarding)
                {
                    IsGuarding = true;
                    Warn();
                }
            }
            else if (IsGuarding)
            {
                MoveDen(p, "ya no hay nadie en la celda");
                return;
            }

            if (Wants(p) && Dangerous(p))
            {
                TargetId = p.PreyId;
                preyAt = p.PreyPosition;
                spared = p.PreyId;
                IsGuarding = false;
                Goal = p.Self;
                Do(CreatureAction.Screech);
                Enter(CreatureState.Alert, "ladra: va a saltar");
                return;
            }

            if (IsGuarding)
            {
                Goal = home.GuardPost;
                bool there = p.Arrived && SecondsInState > 0f && Flat(p.Self, home.GuardPost) < 1f;
                if (doorFor >= DoorPatience) { noGuardUntil = clock + StepAsideSeconds; MoveDen(p, "no puede llegar a la celda"); return; }
                Speed = there ? 0f : d.GuardSpeed;
                if (there && !(p.SeesPrey && !p.PreyInHideout)) Facing = home.CellDoor;
                else if (!there) Facing = null;
                return;
            }

            Goal = p.Self;
            if (p.SeesPrey && !p.PreyInHideout && RestLeft > 0f && p.PreyDistance < TooClose) MoveDen(p, "se le echan encima");
            else if (Den >= 0 && !home.IsDark(Den)) MoveDen(p, "han encendido su lámpara");
            else if (Den < 0 && clock >= retryAt) MoveDen(p, "vuelve a probar");
            else if (p.Heard && !p.SeesPrey && SecondsInState >= d.RelocateSeconds && home.Territory.Contains(p.NoisePosition + Vector3.up))
            {
                int closer = Nearest(p.NoisePosition, true);
                if (closer >= 0 && closer != Den) GoTo(closer, "se acerca a un ruido");
            }
        }

        /// <summary>A esta persona la puede atacar: está fuera de la celda y dentro del Bioterio, y no está leyendo ni escondida.</summary>
        private bool Wants(in Percepts p) => p.SeesPrey && !p.PreyInHideout && !p.PreyReading && !InCell(p.PreyPosition) && home.Territory.Contains(p.PreyPosition + Vector3.up);

        /// <summary>Nada se lo impide: ha descansado, no la está perdonando y no hay una puerta en medio.</summary>
        private bool CanAttack(in Percepts p) => RestLeft <= 0f && !sparingVisit && !p.PreyBehindDoor && !(p.PreyId == spared && p.OtherPreyNear);

        /// <summary>
        /// Con ganas de atacar, la luz no lo echa: gruñe una vez, se planta y sigue contando para saltar. Si no ve quién la lleva, se vuelve a mirar.
        /// </summary>
        private bool StandsTheLight(in Percepts p)
        {
            if (IsGuarding || RestLeft > 0f || sparingVisit) return false;
            if (!p.SeesPrey)
            {
                Facing = p.LightFrom;
                return litFor < d.LightPatience;
            }
            if (!Wants(p) || !CanAttack(p) || p.PreyDistance > d.StandGroundDistance) return false;
            if (!defied)
            {
                defied = true;
                Do(CreatureAction.Growl);
            }
            return true;
        }

        private bool Dangerous(in Percepts p) => CanAttack(p) && p.PreyDistance <= (p.InLight ? d.StandGroundDistance : d.LeapFrom.y)
            && eyesOn.TryGetValue(p.PreyId, out var e) && e.seconds >= d.EyesBeforeLeap;

        /// <summary>Cuánto lleva cada uno con sus ojos a la vista, seguido. Con dos delante, la vista salta de uno a otro: ese hueco no corta la cuenta.</summary>
        private void CountEyes(float dt, in Percepts p)
        {
            if (State != CreatureState.Stalk || howlLeft > 0f || !p.SeesPrey) return;
            if (!Wants(p)) { eyesOn.Remove(p.PreyId); return; }
            bool going = eyesOn.TryGetValue(p.PreyId, out var e) && clock - e.at <= SightGap;
            eyesOn[p.PreyId] = (going ? e.seconds + dt : dt, clock);
        }

        private void NoticeCell(in Percepts p)
        {
            if (looted) { sparingVisit = false; return; }
            bool seen = p.SeesPrey && !p.PreyInHideout;
            if (seen && InCell(p.PreyPosition) || p.Heard && (InCell(p.NoisePosition) || Flat(p.NoisePosition, home.CellDoor) < 2f)) cellSignAt = clock;
            if (seen && Flat(p.PreyPosition, home.CellDoor) < d.WarnDistance)
            {
                nearCellAt = clock;
                if (State == CreatureState.Stalk && p.Certain) Warn();
            }
            else if (clock - nearCellAt > VisitGap) sparingVisit = false;
        }

        /// <summary>La primera vez solo avisa, y esa visita la perdona entera.</summary>
        private void Warn()
        {
            if (warned) return;
            warned = sparingVisit = true;
            nearCellAt = clock;
            Do(CreatureAction.Growl);
        }

        // ---------------- Ataque ----------------

        private void Bark(in Percepts p)
        {
            Speed = 0f;
            litFor = 0f; // ladrando, la luz no lo para: cuenta desde que salta
            if (Lost(p)) return;
            if (Aims(p)) Facing = preyAt = p.PreyPosition;
            if (SecondsInState < d.BarkLead) return;
            chaseLeft = d.Chase(difficulty);
            if (!Aims(p) || p.LaneBlocked || p.PreyDistance < d.LeapFrom.x || p.PreyDistance > d.LeapFrom.y + 1f)
            {
                RunAfter("sale corriendo");
                return;
            }
            Vector3 line = p.PreyPosition - p.Self;
            line.y = 0f;
            Rush = line.normalized;
            Facing = null;
            Speed = d.LeapSpeed;
            leapLeft = (line.magnitude + 0.6f) / d.LeapSpeed;
            Do(CreatureAction.Leap);
            Enter(CreatureState.Pounce, "salta");
        }

        private void Leap(float dt, in Percepts p)
        {
            leapLeft -= dt;
            if (Aims(p)) preyAt = p.PreyPosition;
            if (Lost(p)) return;
            if (Aims(p) && p.PreyDistance <= d.AttackDistance)
            {
                Do(CreatureAction.Strike);
                return;
            }
            if (leapLeft > 0f && !p.Blocked) return;
            RunAfter("ha fallado el salto");
        }

        private void RunAfter(string reason)
        {
            Rush = null;
            Enter(CreatureState.Chase, reason);
            Speed = d.ChaseSpeed;
        }

        private void Chase(float dt, in Percepts p)
        {
            chaseLeft -= dt;
            if (Lost(p)) return;
            if (chaseLeft <= 0f) { Rested(p, "se cansa de correr"); return; }
            if (doorFor >= DoorPatience) { Rested(p, "le han cerrado la puerta"); return; }
            Speed = d.ChaseSpeed;
            Facing = null;
            if (Aims(p))
            {
                Goal = preyAt = p.PreyPosition;
                if (p.PreyDistance > d.AttackDistance || p.LaneBlocked) return;
                Do(CreatureAction.WindUp);
                Enter(CreatureState.Attack, "la tiene al lado");
                return;
            }
            Goal = preyAt;
            if (p.Arrived && Flat(p.Self, preyAt) < 1.2f) Rested(p, "la ha perdido");
        }

        private void Bite(in Percepts p)
        {
            if (Lost(p)) return;
            if (PrepareStrike(p, d, d.WindUpSeconds)) Do(CreatureAction.Strike);
        }

        /// <summary>Lo que corta cualquier ataque: un rato de luz en la cara, la celda, una nota o el final de su territorio.</summary>
        private bool Lost(in Percepts p)
        {
            if (litFor >= d.DriveOff(difficulty))
            {
                RestLeft = Rest * d.DrivenOffRestFactor;
                MoveDen(p, "luz en la cara");
                return true;
            }
            if (!p.SeesPrey || p.PreyId != TargetId || Wants(p)) return false;
            Rested(p, InCell(p.PreyPosition) ? "se ha metido en la celda" : "la deja");
            return true;
        }

        private bool Aims(in Percepts p) => p.SeesPrey && p.PreyId == TargetId && !p.PreyInHideout;

        protected override void HandleStrikeResolved(bool hit)
        {
            if (hit) Rested(new Percepts { Self = preyAt }, "la ha derribado y se va");
            else RunAfter("ha fallado");
        }

        public override void OnStunned()
        {
            if (State is CreatureState.Alert or CreatureState.Pounce or CreatureState.Chase or CreatureState.Attack) RestLeft = Rest;
            IsGuarding = false;
            howlLeft = 0f;
            base.OnStunned();
        }

        // ---------------- Volver a lo oscuro ----------------

        /// <summary>Solo pruebas: como si acabara de atacar.</summary>
        public void RestForTests(float seconds) => RestLeft = seconds;

        private float Rest => d.Rest(difficulty) * (looted ? d.LootedRestFactor : 1f);

        private void Rested(in Percepts p, string reason)
        {
            RestLeft = Rest;
            MoveDen(p, reason);
        }

        private void Hide(in Percepts p)
        {
            if (doorFor >= DoorPatience || p.Arrived && Flat(p.Self, home.Dens[Den]) > 1.5f && SecondsInState > 0.3f)
            {
                shut.Add(Den);
                MoveDen(p, "ese rincón está cerrado");
                return;
            }
            if (!home.IsDark(Den)) { MoveDen(p, "ese rincón tiene luz"); return; }
            Speed = d.RetreatSpeed;
            if (!p.Arrived || SecondsInState <= 0f || Flat(p.Self, home.Dens[Den]) > 1.5f) return;
            shut.Clear();
            Settle(p, "en su rincón");
        }

        private void Settle(in Percepts p, string reason)
        {
            Speed = 0f;
            Goal = p.Self;
            eyesOn.Clear();
            defied = false;
            Enter(CreatureState.Stalk, reason);
        }

        /// <summary>Otro rincón, distinto del que deja, a oscuras y no pegado a quien tenga delante. Si va de caza, el que más cerca le quede.</summary>
        private void MoveDen(in Percepts p, string reason, bool closeIn = false)
        {
            IsGuarding = false;
            Rush = null;
            doorFor = 0f;
            bool wary = p.SeesPrey && !p.PreyInHideout;
            for (int pass = wary ? 0 : 1; pass < 2; pass++)
            {
                options.Clear();
                for (int i = 0; i < home.Dens.Count; i++)
                    if (i != Den && !shut.Contains(i) && home.IsDark(i) && (pass == 1 || Flat(home.Dens[i], p.PreyPosition) > d.LeapFrom.y)) options.Add(i);
                if (options.Count == 0) continue;
                int pick = options[random.Next(options.Count)];
                if (closeIn)
                    foreach (int i in options) if (Flat(home.Dens[i], p.PreyPosition) < Flat(home.Dens[pick], p.PreyPosition)) pick = i;
                GoTo(pick, reason);
                return;
            }
            shut.Clear();
            Den = -1;
            retryAt = clock + ShutInSeconds;
            Settle(p, "no puede ir a ningún rincón");
        }

        private void GoTo(int den, string reason)
        {
            Den = den;
            Goal = home.Dens[den];
            Facing = null;
            Speed = d.RetreatSpeed;
            litFor = 0f;
            Enter(CreatureState.Retreat, reason);
            Speed = d.RetreatSpeed; // Enter la borra al salir de un mordisco
        }

        private int Nearest(Vector3 to, bool dark)
        {
            int best = -1;
            for (int i = 0; i < home.Dens.Count; i++)
                if ((!dark || home.IsDark(i)) && (best < 0 || Flat(home.Dens[i], to) < Flat(home.Dens[best], to))) best = i;
            return best;
        }

        private bool InCell(Vector3 at) => home.Cell.Contains(at + Vector3.up);

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}

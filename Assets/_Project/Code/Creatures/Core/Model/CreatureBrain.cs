using System.Collections.Generic;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Creatures.Core
{
    /// <summary>
    /// Decisiones de una criatura. C# puro y determinista con semilla: recibe percepciones y devuelve a dónde ir,
    /// a qué velocidad y qué hacer. No conoce escenas, red ni jugadores.
    /// </summary>
    public abstract class CreatureBrain
    {
        private CreatureAction pending;
        private (float acceleration, float braking)? beforeLunge;

        public CreatureState State { get; private set; }
        /// <summary>Por qué está en este estado (depuración).</summary>
        public string Reason { get; private set; } = "inicio";
        public float SecondsInState { get; private set; }
        public Vector3 Goal { get; protected set; }
        public float Speed { get; protected set; }
        /// <summary>Hacia dónde mirar cuando está parada (null = hacia donde avanza).</summary>
        public Vector3? Facing { get; protected set; }
        /// <summary>Presa a la que dirige el golpe.</summary>
        public ulong TargetId { get; protected set; }
        /// <summary>Presa escondida a la que ha descubierto al registrar su escondite.</summary>
        public ulong? Unmasked { get; protected set; }
        /// <summary>Rejilla por la que saldrá al viajar por los conductos.</summary>
        public Vector3 DuctExit { get; protected set; }
        /// <summary>m/s² al cambiar de velocidad.</summary>
        public float Acceleration { get; protected set; } = 16f;
        /// <summary>m/s² al pararse. Muy alto = se queda clavada en el sitio.</summary>
        public float Braking { get; protected set; } = 14f;
        /// <summary>Con las luces ahogadas solo se la distingue de muy cerca o alumbrándola.</summary>
        public virtual bool IsVeiled => false;

        /// <summary>A quién prefiere no atacar si ve a otra persona. Por defecto, a nadie.</summary>
        public virtual ulong? SparedPrey => null;

        /// <summary>A quién va a por ella ahora: mientras la vea, sus sentidos no la cambian por otra más cercana. Por defecto, manda la más llamativa.</summary>
        public virtual ulong? FixedPrey => null;

        /// <summary>Modo Pesadilla: empieza con todo lo que aprendería durante la partida. Por defecto no cambia nada.</summary>
        public virtual void StartAtFullStrength() { }

        /// <summary>Lo que la dificultad dice sobre los escondites. Sin asignar, Normal.</summary>
        protected MatchDifficultySettings.Level Difficulty { get; private set; } = MatchDifficultySettings.DefaultNormal;
        public void SetDifficulty(MatchDifficultySettings.Level level) => Difficulty = level;

        /// <summary>
        /// La única tirada al terminar de revisar un escondite con alguien dentro. Si ya les ha visto usarlo, algo más.
        /// Verlos entrar o ver su luz no pasa por aquí: eso es seguro.
        /// </summary>
        protected bool RollHideout(Vector3 spot, float chance, System.Random random) =>
            random.NextDouble() < chance + (Patterns.Suspects(spot) ? Difficulty.HideoutRepeatBonus : 0f) + (Patterns.IsMarked(spot) ? MarkedBonus : 0f);
        /// <summary>Carrera en línea recta, sin rodear nada (null = anda por donde puede). La velocidad es <see cref="Speed"/>.</summary>
        public Vector3? Rush { get; protected set; }
        /// <summary>Zona que ocupa: centro y radio (w). Radio 0 = no tiene.</summary>
        public Vector4 Lair { get; protected set; }

        /// <summary>Marca del rastro a partir de la cual buscar la siguiente.</summary>
        public double TrailCursor { get; protected set; } = double.NegativeInfinity;
        public ulong? TrailScent { get; protected set; }

        /// <summary>Segundos que se alarga el aviso: lo que tarda la red en enseñárselo a la presa y en traer su respuesta. Lo fija el host.</summary>
        public float LatencyGrace { get; set; }

        /// <summary>Memoria de adaptación local de esta partida (D-10: nace vacía con cada cerebro).</summary>
        public CreatureAdaptationMemory Adaptation { get; private set; }

        /// <summary>Costumbres que va aprendiendo de esta gente (D-10: nace vacío con cada cerebro).</summary>
        public PreyPatterns Patterns { get; private set; }

        // Te mira y se va (solo en el host, con lo que percibe: verla mirando no le da información nueva).
        private const float WatchNear = 8f, WatchFar = 18f, WatchBreak = 5f, LeaveSeconds = 9f;
        private float watchChance, watchLeaveSpeed, lifeClock, nextWatchRoll, watchUntil = -1f, leaveUntil = -1f;
        private ulong watched;
        private uint watchRng = 1u;
        private Vector3 leaveTo;
        private IReadOnlyList<Vector3> rounds;

        /// <summary>Plantada mirando a alguien de lejos, sin atacar.</summary>
        public bool IsWatching => lifeClock < watchUntil;
        /// <summary>Se marcha tras haber mirado.</summary>
        public bool IsLeaving => !IsWatching && lifeClock < leaveUntil;

        // Sirena de comida del Bioterio (usuario, 2026-12-24): acude desde donde esté y se queda comiendo.
        private const float MealNear = 4.5f;
        private float mealUntil = -1f, eatSeconds, mealSpeed;
        private Vector3 mealAt, mealFacing;
        private bool hungry;

        /// <summary>Va al comedero o está comiendo: manda esto, no su forma de cazar.</summary>
        public bool IsCalledToEat => hungry;

        /// <summary>El host la llama a comer. No deja a medias un golpe ni a quien tiene delante.</summary>
        public bool CallToEat(Vector3 at, Vector3 facing, float speed, float seconds, float giveUp, in Percepts p)
        {
            if (hungry || State is CreatureState.Attack or CreatureState.Pounce or CreatureState.Duct) return false;
            if (p.SeesPrey && p.PreyDistance < MealNear) return false;
            OnStunned(); // suelta lo que estuviera haciendo
            Enter(CreatureState.Investigate, "acude a la sirena de comida");
            hungry = true;
            mealAt = at;
            mealFacing = facing;
            mealSpeed = speed;
            eatSeconds = seconds;
            mealUntil = lifeClock + giveUp;
            return true;
        }

        /// <summary>Devuelve true mientras manda la comida. Acercarse mucho, o alumbrarla mientras come, la saca de ahí.</summary>
        private bool Eat(in Percepts p)
        {
            if (!hungry) return false;
            bool eating = State == CreatureState.Feed;
            if (lifeClock >= mealUntil) return Leave(eating ? "ha terminado de comer" : "tarda demasiado en llegar");
            if (p.SeesPrey && p.PreyDistance < MealNear || eating && p.InLight) return Leave("la molestan");
            Rush = null;
            if (eating || p.Observed) // a la que se queda quieta cuando la miran, la sirena no le quita la costumbre
            {
                Speed = 0f;
                Goal = p.Self;
                Facing = eating ? mealFacing : null;
                return true;
            }
            Vector3 left = mealAt - p.Self;
            if (Mathf.Abs(left.y) < 1.5f && new Vector2(left.x, left.z).magnitude < 1.1f)
            {
                Enter(CreatureState.Feed, "come del comedero");
                mealUntil = lifeClock + eatSeconds;
                return true;
            }
            if (p.Arrived && SecondsInState > 1f && (Goal - mealAt).sqrMagnitude < 0.01f) return Leave("no llega al comedero");
            Goal = mealAt;
            Speed = mealSpeed;
            Facing = null;
            return true;
        }

        private bool Leave(string reason)
        {
            OnStunned();
            Reason = reason;
            return false;
        }

        // Araña los escondites que conoce (GDD: una adaptación que el jugador no nota no existe).
        /// <summary>Lo que sube dar con alguien en un escondite ya arañado. Solo después del aviso.</summary>
        public const float MarkedBonus = 0.15f;
        public const float ScratchSeconds = 2.2f;
        private const float MarkReach = 22f, MarkEvery = 40f, MarkGiveUp = 25f;
        private float nextMark = 20f, markUntil, scratchUntil = -1f, roamPace;
        private bool marking;
        private Vector3 markAt, goalBefore;

        /// <summary>Registra escondites y tiene con qué arañarlos.</summary>
        protected virtual bool MarksHideouts => false;
        /// <summary>Está delante de un escondite, arañándolo.</summary>
        public bool IsScratching => marking && scratchUntil >= 0f;
        /// <summary>El escondite que va a arañar, o araña.</summary>
        public Vector3 MarkAt => markAt;
        /// <summary>Camina hacia una emboscada dejando huellas: pisa el suelo y se le ve el rastro.</summary>
        public bool LeavesPrints => MarksHideouts && Patterns != null && Patterns.IsLyingInWait && State is not (CreatureState.Chase or CreatureState.Attack or CreatureState.Pounce);
        /// <summary>El host le dice hacia dónde está el mueble.</summary>
        public void FaceHideout(Vector3 at) { if (IsScratching) Facing = at; }

        /// <summary>
        /// Rondando, sin haber notado a nadie, se acerca a un escondite que ya les ha visto usar y lo araña una vez. No lo abre ni
        /// mira si hay alguien: es el aviso. Cualquier cosa que note la devuelve a lo suyo. Devuelve true mientras manda esto.
        /// </summary>
        private bool Mark(in Percepts p)
        {
            if (!MarksHideouts || Patterns == null) return false;
            bool calm = State == CreatureState.Roam && !p.SeesPrey && !p.Heard && !p.InLight && !p.Observed && !p.SmellsBlood;
            if (!marking)
            {
                if (!calm || roamPace <= 0f || SecondsInState < 1f || lifeClock < nextMark) return false;
                if (!Patterns.TryUnmarkedHideout(p.Self, MarkReach, out markAt)) return false;
                marking = true;
                nextMark = lifeClock + MarkEvery;
                markUntil = lifeClock + MarkGiveUp;
                scratchUntil = -1f;
                goalBefore = Goal;
                Goal = markAt;
                Speed = roamPace;
                Facing = null;
                Reason = "va a arañar un escondite que conoce";
                return true;
            }
            if (!calm || lifeClock >= markUntil) return StopMarking();
            if (IsScratching) return lifeClock < scratchUntil || StopMarking();
            Vector3 left = markAt - p.Self;
            if (Mathf.Abs(left.y) < 1.5f && new Vector2(left.x, left.z).magnitude < 1.1f)
            {
                scratchUntil = lifeClock + ScratchSeconds;
                markUntil = scratchUntil + 1f;
                Speed = 0f;
                Goal = p.Self;
                Patterns.NoteMarked(markAt);
                Do(CreatureAction.Scratch);
                return true;
            }
            if (p.Arrived && lifeClock > markUntil - MarkGiveUp + 1f) return StopMarking(); // no hay camino
            return true;
        }

        private bool StopMarking()
        {
            marking = false;
            scratchUntil = -1f;
            Facing = null;
            if (State != CreatureState.Roam) return false;
            Goal = goalBefore;
            Speed = roamPace;
            Reason = "sigue su ronda";
            return false;
        }

        private bool striking, hasPendingDodge;
        private float pendingDodge;
        private Vector3 strikeLine, strikeAt;
        private ulong? unmaskedBefore;

        protected void InitAdaptation(CreatureDefinition definition, CreatureHabitat habitat, int seed = 0)
        {
            Patterns = new PreyPatterns(definition != null ? definition.Patterns : PatternSettings.Default, habitat, seed);
            var settings = definition != null ? definition.Adaptation : AdaptationSettings.Default;
            Adaptation = new CreatureAdaptationMemory(settings, habitat);
            if (definition == null) return;
            watchChance = definition.WatchChance;
            watchLeaveSpeed = definition.WatchLeaveSpeed;
            nextWatchRoll = definition.WatchAfterSeconds;
            watchRng = (uint)seed * 2654435761u + 0x9E3779B9u;
            rounds = habitat?.Rounds;
        }

        /// <summary>Reinicia la memoria aprendida durante la partida.</summary>
        public void ResetAdaptation()
        {
            Adaptation?.Reset();
            Patterns?.Reset();
            striking = false;
            hasPendingDodge = false;
            unmaskedBefore = null;
            marking = false;
            scratchUntil = -1f;
            nextMark = lifeClock + 20f;
        }

        /// <summary>El host avisa de que un dardo la ha aturdido: sale de cualquier golpe o embestida a un estado seguro.</summary>
        public virtual void OnStunned()
        {
            striking = false;
            hasPendingDodge = false;
            Rush = null;
            Facing = null;
            Speed = 0f;
            Unmasked = null;
            watchUntil = leaveUntil = -1f;
            marking = false;
            scratchUntil = -1f;
            hungry = false;
            TakeAction();
            // Desde cualquier estado: Recover es quien decide hacia dónde tirar y con qué velocidad al despertar.
            Enter(CreatureState.Recover, "aturdida por un dardo");
        }

        /// <summary>
        /// Preparando el golpe: avanza y corrige al principio, y se para en seco antes de soltarlo.
        /// Devuelve true cuando toca golpear.
        /// </summary>
        protected bool PrepareStrike(in Percepts p, CreatureDefinition d, float seconds)
        {
            beforeLunge ??= (Acceleration, Braking);
            Acceleration = Mathf.Max(Acceleration, 60f);
            Braking = Mathf.Max(Braking, 60f);
            bool tracking = p.SeesPrey && p.PreyId == TargetId && SecondsInState < seconds * d.LungeFraction;
            if (tracking) Facing = Goal = p.PreyPosition;
            Speed = tracking && p.PreyDistance > d.AttackDistance * 0.85f ? d.LungeSpeed : 0f;
            return SecondsInState >= seconds + LatencyGrace;
        }

        public void Tick(float dt, in Percepts percepts)
        {
            SecondsInState += dt;
            lifeClock += dt;
            Adaptation?.Observe(dt, percepts);
            Patterns?.Observe(dt, percepts);
            if (Eat(percepts) || Watch(percepts) || Mark(percepts)) return;
            Think(dt, percepts);
            if (State == CreatureState.Roam && Speed > 0f) roamPace = Speed;
            LearnFrom(percepts);
        }

        /// <summary>
        /// A veces, rondando, ve a alguien de lejos, se queda quieta mirándolo unos segundos y se marcha.
        /// Si se le acercan mucho o la alumbran, deja de mirar y vuelve a ser ella. Devuelve true mientras manda esto.
        /// </summary>
        private bool Watch(in Percepts p)
        {
            if (IsWatching)
            {
                if (p.SeesPrey && p.PreyId == watched && p.PreyDistance > WatchBreak && !p.InLight)
                {
                    Speed = 0f;
                    Rush = null;
                    Goal = p.Self;
                    Facing = p.PreyPosition;
                    return true;
                }
                watchUntil = leaveUntil = -1f; // demasiado cerca o la alumbran: se acabó la contemplación
                Facing = null;
                return false;
            }
            if (IsLeaving)
            {
                bool provoked = p.SeesPrey && (p.PreyDistance <= WatchBreak || p.InLight);
                Vector3 flat = leaveTo - p.Self;
                flat.y = 0f;
                if (!provoked && flat.magnitude > 1.2f)
                {
                    Goal = leaveTo;
                    Speed = watchLeaveSpeed;
                    Facing = null;
                    Rush = null;
                    return true;
                }
                leaveUntil = -1f;
                return false;
            }
            if (watchChance <= 0f || lifeClock < nextWatchRoll) return false;
            if (State is not (CreatureState.Roam or CreatureState.Investigate or CreatureState.Search or CreatureState.Listen)) return false;
            if (!p.SeesPrey || p.PreyDistance < WatchNear || p.PreyDistance > WatchFar || p.InLight || !LetsGo(p)) return false;
            nextWatchRoll = lifeClock + 60f; // una tirada por minuto como mucho
            if (Next01() > watchChance) return false;
            watched = p.PreyId;
            watchUntil = lifeClock + 2.5f + Next01() * 1.5f;
            leaveUntil = watchUntil + LeaveSeconds;
            ChooseWayOut(p);
            Speed = 0f;
            Goal = p.Self;
            Facing = p.PreyPosition;
            return true;
        }

        /// <summary>¿Puede conformarse con mirar a esta presa y marcharse?</summary>
        protected virtual bool LetsGo(in Percepts p) => true;

        /// <summary>Se va al punto de ronda más alejado de quien miraba.</summary>
        private void ChooseWayOut(in Percepts p)
        {
            leaveTo = p.Self;
            float best = -1f;
            if (rounds != null)
                foreach (var r in rounds)
                {
                    float score = Vector3.Distance(r, p.PreyPosition) - Vector3.Distance(r, p.Self) * 0.3f;
                    if (score > best) { best = score; leaveTo = r; }
                }
        }

        private float Next01()
        {
            watchRng ^= watchRng << 13;
            watchRng ^= watchRng >> 17;
            watchRng ^= watchRng << 5;
            return (watchRng & 0xFFFFFF) / 16777216f;
        }

        /// <summary>De sus propios ataques: a quién ha sacado de un escondite y hacia qué lado se le han apartado.</summary>
        private void LearnFrom(in Percepts p)
        {
            if (Patterns == null) return;
            if (Unmasked.HasValue && Unmasked != unmaskedBefore) Patterns.NoteHidden(p.Self);
            unmaskedBefore = Unmasked;
            bool now = State is CreatureState.Attack or CreatureState.Pounce;
            if (now && !striking && p.SeesPrey)
            {
                striking = true;
                hasPendingDodge = false;
                strikeAt = p.PreyPosition;
                strikeLine = p.PreyPosition - p.Self;
                strikeLine.y = 0f;
                strikeLine.Normalize();
            }
            else if (!now && striking)
            {
                striking = false;
                bool canRecord = p.SeesPrey && State == CreatureState.Recover;
                float lateral = canRecord ? Vector3.Dot(p.PreyPosition - strikeAt, Right(strikeLine)) : 0f;
                if (pending == CreatureAction.Strike)
                {
                    // Esperar a OnStrikeResolved: solo es esquiva si el golpe falló.
                    hasPendingDodge = canRecord;
                    pendingDodge = lateral;
                }
                else if (canRecord)
                {
                    Patterns.NoteDodge(lateral);
                }
            }
        }

        private static Vector3 Right(Vector3 line) => new Vector3(line.z, 0f, -line.x);

        /// <summary>Corrige un salto o una embestida hacia el lado por el que suelen esquivar. Cambiar de lado la engaña.</summary>
        protected Vector3 LeadDodge(Vector3 self, Vector3 target)
        {
            if (Patterns == null) return target;
            Vector3 line = target - self;
            line.y = 0f;
            return target + Right(line.normalized) * (Patterns.DodgeSide * Patterns.Settings.DodgeLead);
        }

        protected abstract void Think(float dt, in Percepts p);

        /// <summary>El host informa de si el golpe alcanzó.</summary>
        public void OnStrikeResolved(bool hit)
        {
            if (hasPendingDodge)
            {
                hasPendingDodge = false;
                if (!hit) Patterns?.NoteDodge(pendingDodge);
            }
            HandleStrikeResolved(hit);
        }

        protected abstract void HandleStrikeResolved(bool hit);

        protected void Enter(CreatureState state, string reason)
        {
            State = state;
            if (beforeLunge.HasValue && state != CreatureState.Attack)
            {
                (Acceleration, Braking) = beforeLunge.Value;
                beforeLunge = null;
                Speed = 0f;
            }
            Reason = reason;
            SecondsInState = 0f;
        }

        protected void Do(CreatureAction action) => pending = action;

        public CreatureAction TakeAction()
        {
            var a = pending;
            pending = CreatureAction.None;
            return a;
        }
    }
}
